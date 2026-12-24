using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC8: danh mục chương, lịch thi và điểm khảo sát chất lượng theo chương.</summary>
public class KsclService(AppDbContext db, QuyenLopService quyenLop, DanhSachLopService danhSachLop)
{
    /// <summary>Từ lần thi thứ 4 chỉ những em chưa đạt lần nào mới phải thi.</summary>
    private const int SoLanCaLopThi = 3;

    // ----- Danh mục chương -----

    public Task<List<ChuongDto>> LayChuong(int? monHocId, short? khoi) =>
        db.Chuong.AsNoTracking()
            .Where(x => (monHocId == null || x.MonHocId == monHocId) && (khoi == null || x.Khoi == khoi))
            .OrderBy(x => x.MonHocId).ThenBy(x => x.Khoi).ThenBy(x => x.ThuTu)
            .Select(x => new ChuongDto(x.Id, x.MonHocId, x.Khoi, x.ThuTu, x.TenChuong)).ToListAsync();

    public async Task<ChuongDto> LuuChuong(int? id, ChuongNhapDto dto)
    {
        var chuong = id == null ? new Chuong() : await db.Chuong.FindAsync(id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy chương.");
        if (!await db.MonHoc.AnyAsync(x => x.Id == dto.MonHocId))
            throw new LoiNghiepVu("Môn học không tồn tại.", "monHocId");
        if (await db.Chuong.AnyAsync(x => x.Id != chuong.Id && x.MonHocId == dto.MonHocId && x.Khoi == dto.Khoi && x.ThuTu == dto.ThuTu))
            throw LoiNghiepVu.XungDot($"Môn này ở khối {dto.Khoi} đã có chương {dto.ThuTu}.", "thuTu");
        if (id != null && (chuong.MonHocId != dto.MonHocId || chuong.Khoi != dto.Khoi)
            && await db.BaiKscl.AnyAsync(x => x.ChuongId == id))
            throw LoiNghiepVu.XungDot("Chương đã có bài khảo sát nên không đổi môn, khối được.");

        chuong.MonHocId = dto.MonHocId;
        chuong.Khoi = dto.Khoi;
        chuong.ThuTu = dto.ThuTu;
        chuong.TenChuong = dto.TenChuong.Trim();
        if (id == null) db.Chuong.Add(chuong);
        await db.SaveChangesAsync();
        return new ChuongDto(chuong.Id, chuong.MonHocId, chuong.Khoi, chuong.ThuTu, chuong.TenChuong);
    }

    // ----- Lịch thi -----

    /// <summary>Các chương của môn, các lần đã thi và số em đạt trong số học sinh đang học.</summary>
    public async Task<List<KsclChuongDto>> LayTheoLop(int lopHocId)
    {
        var lop = await quyenLop.LayLopDuocXem(lopHocId);
        var chuong = await db.Chuong.AsNoTracking().Where(x => x.MonHocId == lop.MonHocId && x.Khoi == lop.Khoi)
            .OrderBy(x => x.ThuTu).ToListAsync();
        var baiThi = await db.BaiKscl.AsNoTracking().Where(x => x.LopHocId == lopHocId)
            .Include(x => x.Diem).OrderBy(x => x.LanThi).ToListAsync();

        var homNay = NgayGio.HomNay();
        var ngayDau = baiThi.Select(x => x.NgayThi).Append(homNay).Min();
        var ngayCuoi = baiThi.Select(x => x.NgayThi).Append(homNay).Max();
        var hocSinh = await danhSachLop.Lay(lopHocId, ngayDau, ngayCuoi);
        var lanDat = await LayLanDat(chuong.Select(x => x.Id).ToList(), hocSinh.Select(x => x.HocSinh.Id).ToList());

        return chuong.Select(c =>
        {
            var datChuong = lanDat[c.Id].ToList();
            var dangHoc = hocSinh.Where(x => x.CoHoc(homNay)).ToList();
            var soDat = dangHoc.Count(h => datChuong.Any(d => d.HocSinhId == h.HocSinh.Id));
            return new KsclChuongDto(c.Id, c.ThuTu, c.TenChuong,
                baiThi.Where(b => b.ChuongId == c.Id).Select(b => new LanThiDto(b.Id, b.LanThi, b.NgayThi, b.DiemQua,
                    hocSinh.Count(h => PhaiThi(b, h, datChuong)), b.Diem.Count)).ToList(),
                soDat, dangHoc.Count - soDat);
        }).ToList();
    }

    /// <summary>Xếp lịch cho lần thi tiếp theo của một chương. Điểm qua lấy theo lớp tại lúc này.</summary>
    public async Task<int> ThemLanThi(int lopHocId, LanThiNhapDto dto)
    {
        var lop = await quyenLop.LayLopDeXepLich(lopHocId, dto.NgayThi);
        if (!await db.Chuong.AnyAsync(x => x.Id == dto.ChuongId && x.MonHocId == lop.MonHocId && x.Khoi == lop.Khoi))
            throw new LoiNghiepVu("Chương này không thuộc môn và khối của lớp.", "chuongId");
        if (dto.NgayThi < lop.NgayKhaiGiang)
            throw new LoiNghiepVu("Ngày thi phải từ ngày khai giảng trở đi.", "ngayThi");

        var lanTruoc = await db.BaiKscl.Where(x => x.LopHocId == lopHocId && x.ChuongId == dto.ChuongId)
            .OrderByDescending(x => x.LanThi).FirstOrDefaultAsync();
        if (lanTruoc != null && dto.NgayThi <= lanTruoc.NgayThi)
            throw new LoiNghiepVu($"Lần {lanTruoc.LanThi} thi ngày {lanTruoc.NgayThi:dd/MM/yyyy}, lần này phải sau ngày đó.", "ngayThi");

        var bai = new BaiKscl
        {
            LopHocId = lopHocId,
            ChuongId = dto.ChuongId,
            LanThi = (short)((lanTruoc?.LanThi ?? 0) + 1),
            NgayThi = dto.NgayThi,
            DiemQua = lop.DiemQuaKscl
        };
        db.BaiKscl.Add(bai);
        await db.SaveChangesAsync();
        return bai.Id;
    }

    /// <summary>Xóa một lần thi xếp nhầm, chỉ khi chưa nhập điểm và là lần cuối của chương.</summary>
    public async Task XoaLanThi(int id)
    {
        var bai = await LayBai(id);
        await quyenLop.LayLopDeXepLich(bai.LopHocId, bai.NgayThi);
        if (bai.Diem.Count > 0)
            throw LoiNghiepVu.XungDot("Lần thi này đã có điểm nên không xóa được.");
        if (await db.BaiKscl.AnyAsync(x => x.LopHocId == bai.LopHocId && x.ChuongId == bai.ChuongId && x.LanThi > bai.LanThi))
            throw LoiNghiepVu.XungDot("Hãy xóa lần thi sau trước.");
        db.BaiKscl.Remove(bai);
        await db.SaveChangesAsync();
    }

    // ----- Điểm khảo sát -----

    public async Task<BangKsclDto> LayDiem(int id)
    {
        var bai = await LayBai(id);
        await quyenLop.LayLopDuocXem(bai.LopHocId, bai.NgayThi);
        var hocSinhTrongLop = await danhSachLop.Lay(bai.LopHocId, bai.NgayThi, bai.NgayThi);
        var lanDat = (await LayLanDat([bai.ChuongId],
            hocSinhTrongLop.Select(x => x.HocSinh.Id).Concat(bai.Diem.Select(x => x.HocSinhId)).ToList()))[bai.ChuongId].ToList();

        var daCo = bai.Diem.ToDictionary(x => x.HocSinhId);
        var phaiThi = hocSinhTrongLop.Where(x => PhaiThi(bai, x, lanDat)).Select(x => x.HocSinh).ToList();
        var hocSinh = phaiThi.Concat(bai.Diem.Where(x => phaiThi.All(h => h.Id != x.HocSinhId)).Select(x => x.HocSinh))
            .Select(h =>
            {
                var dong = daCo.GetValueOrDefault(h.Id);
                return new DiemKsclDto(h.Id, h.MaHs, h.HoTen, dong?.Diem, dong != null && dong.Diem == null,
                    dong?.Diem == null ? null : dong.Diem >= bai.DiemQua, lanDat.Any(d => d.HocSinhId == h.Id));
            }).ToList();
        var duocSua = bai.NgayThi <= NgayGio.HomNay() && await quyenLop.LaNguoiPhuTrach(bai.LopHocId, bai.NgayThi);
        return new BangKsclDto(bai.Id, bai.LopHocId, bai.LopHoc.TenLop, bai.ChuongId, bai.Chuong.TenChuong, bai.LanThi,
            bai.NgayThi, bai.DiemQua, duocSua, hocSinh);
    }

    public async Task LuuDiem(int id, List<DiemKsclNhapDto> danhSach)
    {
        var bai = await LayBai(id);
        if (!await quyenLop.LaNguoiPhuTrach(bai.LopHocId, bai.NgayThi))
            throw LoiNghiepVu.KhongCoQuyen("Bạn không phụ trách lớp này.");
        if (bai.NgayThi > NgayGio.HomNay())
            throw new LoiNghiepVu("Chưa đến ngày thi.");

        var phaiThi = (await LayDiem(id)).HocSinh.Select(x => x.HocSinhId).ToHashSet();
        foreach (var dto in danhSach)
        {
            if (!phaiThi.Contains(dto.HocSinhId))
                throw new LoiNghiepVu("Có học sinh không thuộc danh sách thi lần này.");
            if (dto.Vang == (dto.Diem != null))
                throw new LoiNghiepVu("Mỗi học sinh cần nhập điểm hoặc chọn Vắng.", "diem");

            var dong = bai.Diem.FirstOrDefault(x => x.HocSinhId == dto.HocSinhId);
            if (dong == null)
            {
                dong = new DiemKscl { HocSinhId = dto.HocSinhId };
                bai.Diem.Add(dong);
            }
            dong.Diem = dto.Diem;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Số em phải thi mà chưa nhập điểm, cũng chưa ghi vắng. Dùng khi rà soát.</summary>
    public async Task<int> DemEmChuaNhap(BaiKscl bai)
    {
        var hocSinh = await danhSachLop.Lay(bai.LopHocId, bai.NgayThi, bai.NgayThi);
        var lanDat = (await LayLanDat([bai.ChuongId], hocSinh.Select(x => x.HocSinh.Id).ToList()))[bai.ChuongId].ToList();
        var daNhap = await db.DiemKscl.Where(x => x.BaiKsclId == bai.Id).Select(x => x.HocSinhId).ToListAsync();
        return hocSinh.Count(x => PhaiThi(bai, x, lanDat) && !daNhap.Contains(x.HocSinh.Id));
    }

    private async Task<BaiKscl> LayBai(int id) =>
        await db.BaiKscl.Include(x => x.LopHoc).Include(x => x.Chuong)
            .Include(x => x.Diem.OrderBy(d => d.HocSinh.MaHs)).ThenInclude(x => x.HocSinh)
            .FirstOrDefaultAsync(x => x.Id == id)
        ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lần thi này.");

    private record LanDat(int ChuongId, int HocSinhId, DateOnly NgayThi);

    /// <summary>Các lần đạt của học sinh theo từng chương, kể cả khi còn học lớp khác.</summary>
    private async Task<ILookup<int, LanDat>> LayLanDat(List<int> chuongIds, List<int> hocSinhIds) =>
        (await db.DiemKscl.AsNoTracking()
            .Where(x => chuongIds.Contains(x.BaiKscl.ChuongId) && hocSinhIds.Contains(x.HocSinhId) && x.Diem >= x.BaiKscl.DiemQua)
            .Select(x => new LanDat(x.BaiKscl.ChuongId, x.HocSinhId, x.BaiKscl.NgayThi)).ToListAsync())
        .ToLookup(x => x.ChuongId);

    private static bool PhaiThi(BaiKscl bai, HocSinhCuaLop hocSinh, List<LanDat> lanDat) =>
        hocSinh.CoHoc(bai.NgayThi) && (bai.LanThi <= SoLanCaLopThi
            || !lanDat.Any(d => d.HocSinhId == hocSinh.HocSinh.Id && d.NgayThi < bai.NgayThi));
}
