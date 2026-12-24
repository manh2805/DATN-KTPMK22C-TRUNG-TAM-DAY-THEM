using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC16: đặt mức lương, tính bảng lương tháng, điều chỉnh và chốt kỳ lương.</summary>
public class LuongService(AppDbContext db, NguoiDungHienTai nguoiDung, ChamCongService chamCongService)
{
    // ----- Mức lương -----

    /// <summary>Mỗi người ở mỗi lớp trong tháng có một dòng, cả người được phân công mà chưa có buổi nào.</summary>
    public async Task<List<MucLuongDto>> LayMucLuong(int coSoId, short thang, short nam)
    {
        chamCongService.KiemTraXem(coSoId);
        var ky = await chamCongService.CapNhatCong(coSoId, thang, nam);
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        var cong = await LayCongDuocTinh(ky);
        var mucLuong = await LayMucDaDat(coSoId);
        var theoLop = mucLuong.ToLookup(x => (x.NhanSuId, x.LopHocId, x.Loai));

        var phanCong = await db.PhanCong.AsNoTracking().Where(x => x.LopHoc.CoSoId == coSoId && x.TuNgay <= cuoi
            && (x.DenNgay == null || x.DenNgay >= dau)).ToListAsync();
        var canCo = phanCong.Select(x => (x.NhanSuId, x.LopHocId, Loai: ChamCongService.SangLoaiCong(x.NhiemVu)))
            .Union(cong.Select(x => (x.NhanSuId, x.BuoiHoc.LopHocId, x.Loai))).ToList();
        var ten = await LayTen(canCo.Select(x => x.NhanSuId), canCo.Select(x => x.LopHocId));

        return canCo.Select(k =>
        {
            var cacBuoi = cong.Where(x => (x.NhanSuId, x.BuoiHoc.LopHocId, x.Loai) == k).ToList();
            var dangDung = theoLop[k].Where(x => x.ApDungTu <= cuoi).MaxBy(x => x.ApDungTu);
            var lop = ten.Lop[k.LopHocId];
            return new MucLuongDto(k.NhanSuId, ten.NhanSu[k.NhanSuId], k.LopHocId, lop.TenLop, lop.MonHoc.TenMon, k.Loai, cacBuoi.Count,
                dangDung?.DonGia, dangDung?.ApDungTu, cacBuoi.Count(x => TinhLuong.DonGia(theoLop[k], x.Ngay) == null));
        }).OrderBy(x => x.HoTen).ThenBy(x => x.NhanSuId).ThenBy(x => x.TenLop).ThenBy(x => x.TenMon).ThenBy(x => x.Loai).ToList();
    }

    /// <summary>Quản lý cơ sở đặt mức lương cho nhiều người trong một lần. Trùng ngày áp dụng thì sửa mức cũ.</summary>
    public async Task LuuMucLuong(List<MucLuongNhapDto> danhSach)
    {
        if (danhSach.Count != danhSach.Select(x => (x.NhanSuId, x.LopHocId, x.Loai, x.ApDungTu)).Distinct().Count())
            throw new LoiNghiepVu("Danh sách có dòng bị lặp.");
        var lopIds = danhSach.Select(x => x.LopHocId).Distinct().ToList();
        var coSoCuaLop = await db.LopHoc.Where(x => lopIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.CoSoId);

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        foreach (var dto in danhSach)
        {
            if (!coSoCuaLop.TryGetValue(dto.LopHocId, out var coSoId))
                throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");
            nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo);
            if (dto.DonGia != Math.Truncate(dto.DonGia))
                throw new LoiNghiepVu("Mức lương phải là số nguyên đồng.", "donGia");
            if (dto.ApDungTu.Year < 2020)
                throw new LoiNghiepVu("Chưa chọn ngày áp dụng.", "apDungTu");
            if (!await db.PhanCong.AnyAsync(x => x.LopHocId == dto.LopHocId && x.NhanSuId == dto.NhanSuId)
                && !await db.ChamCong.AnyAsync(x => x.BuoiHoc.LopHocId == dto.LopHocId && x.NhanSuId == dto.NhanSuId))
                throw new LoiNghiepVu("Người này không làm việc ở lớp đã chọn.", "nhanSuId");

            var muc = await db.MucLuong.FirstOrDefaultAsync(x => x.NhanSuId == dto.NhanSuId && x.LopHocId == dto.LopHocId
                && x.Loai == dto.Loai && x.ApDungTu == dto.ApDungTu);
            if (muc == null)
            {
                muc = new MucLuong { NhanSuId = dto.NhanSuId, LopHocId = dto.LopHocId, Loai = dto.Loai, ApDungTu = dto.ApDungTu };
                db.MucLuong.Add(muc);
            }
            muc.DonGia = dto.DonGia;
            muc.NguoiDatId = nguoiDung.Id;
        }

        // Kỳ đã chốt giữ nguyên đơn giá cũ, nên mức mới phải áp dụng sau kỳ đó.
        foreach (var coSo in danhSach.GroupBy(x => coSoCuaLop[x.LopHocId]))
        {
            var tuNgay = coSo.Min(x => x.ApDungTu);
            var daChot = await db.KyLuong.Where(x => x.CoSoId == coSo.Key && x.TrangThai == TrangThaiKyLuong.DaChot
                && (x.Nam > tuNgay.Year || (x.Nam == tuNgay.Year && x.Thang >= tuNgay.Month)))
                .OrderByDescending(x => x.Nam).ThenByDescending(x => x.Thang).FirstOrDefaultAsync();
            if (daChot != null)
                throw new LoiNghiepVu($"Lương tháng {daChot.Thang}/{daChot.Nam} đã chốt, hãy chọn ngày áp dụng sau tháng đó.", "apDungTu");
        }
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    // ----- Bảng lương -----

    /// <summary>Kỳ chưa chốt thì tính theo công mới nhất. Kỳ đã chốt thì hiện đúng số lúc chốt.</summary>
    public async Task<BangLuongThangDto> LayBangLuong(int coSoId, short thang, short nam)
    {
        chamCongService.KiemTraXem(coSoId);
        return await LayBangLuong(await chamCongService.CapNhatCong(coSoId, thang, nam));
    }

    private async Task<BangLuongThangDto> LayBangLuong(KyLuong ky)
    {
        var bangLuong = await db.BangLuong.AsNoTracking().Include(x => x.ChiTiet).Where(x => x.KyLuongId == ky.Id).ToListAsync();
        var dong = ky.TrangThai == TrangThaiKyLuong.DaChot
            ? bangLuong.SelectMany(x => x.ChiTiet.Select(c => new DongLuong(x.NhanSuId, c.LopHocId, c.Loai, c.SoBuoi, c.DonGia))).ToList()
            : TinhLuong.GopCong(await LayCongDuocTinh(ky), await LayMucDaDat(ky.CoSoId));

        var nhanSuIds = dong.Select(x => x.NhanSuId).Union(bangLuong.Where(x => x.DieuChinh != 0).Select(x => x.NhanSuId)).ToList();
        var ten = await LayTen(nhanSuIds, dong.Select(x => x.LopHocId));
        var theoNguoi = dong.ToLookup(x => x.NhanSuId);
        var nhanSu = nhanSuIds.Select(id =>
        {
            var chiTiet = theoNguoi[id].Select(x => new ChiTietLuongDto(x.LopHocId, ten.Lop[x.LopHocId].TenLop, ten.Lop[x.LopHocId].MonHoc.TenMon,
                x.Loai, x.SoBuoi, x.DonGia, x.SoBuoi * (x.DonGia ?? 0)))
                .OrderBy(x => x.TenLop).ThenBy(x => x.TenMon).ThenBy(x => x.Loai).ThenBy(x => x.DonGia).ToList();
            var luu = bangLuong.FirstOrDefault(x => x.NhanSuId == id);
            var tienCong = chiTiet.Sum(x => x.ThanhTien);
            var dieuChinh = luu?.DieuChinh ?? 0;
            return new BangLuongDto(id, ten.NhanSu[id], chiTiet.Sum(x => x.SoBuoi), chiTiet, tienCong, dieuChinh, luu?.LyDoDieuChinh,
                tienCong + dieuChinh, chiTiet.Any(x => x.DonGia == null));
        }).OrderBy(x => x.HoTen).ThenBy(x => x.NhanSuId).ToList();
        return new BangLuongThangDto(await chamCongService.SangKyDto(ky), nhanSu, nhanSu.Sum(x => x.TongTien));
    }

    /// <summary>Kế toán cộng thêm hoặc trừ lương của một người, ví dụ thưởng, phạt, tạm ứng.</summary>
    public async Task DieuChinh(DieuChinhLuongDto dto)
    {
        nguoiDung.KiemTraQuyen(dto.CoSoId, MaVaiTro.KeToan);
        if (dto.SoTien != Math.Truncate(dto.SoTien))
            throw new LoiNghiepVu("Số tiền phải là số nguyên đồng.", "soTien");
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var ky = await chamCongService.KhoaKy(dto.CoSoId, dto.Thang, dto.Nam);
        if (ky.TrangThai == TrangThaiKyLuong.DaChot)
            throw LoiNghiepVu.XungDot($"Lương tháng {dto.Thang}/{dto.Nam} đã chốt nên không sửa được nữa.");
        if (!await db.NhanSuVaiTro.AnyAsync(x => x.NhanSuId == dto.NhanSuId && x.CoSoId == dto.CoSoId)
            && !await chamCongService.CongCuaKy(ky).AnyAsync(x => x.NhanSuId == dto.NhanSuId))
            throw new LoiNghiepVu("Người này không làm việc ở cơ sở.", "nhanSuId");

        var bang = await LayBangCuaNguoi(ky, dto.NhanSuId);
        bang.DieuChinh = dto.SoTien;
        bang.LyDoDieuChinh = dto.SoTien == 0 ? null : dto.LyDo.Trim();
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    private async Task<BangLuong> LayBangCuaNguoi(KyLuong ky, int nhanSuId)
    {
        var bang = await db.BangLuong.FirstOrDefaultAsync(x => x.KyLuongId == ky.Id && x.NhanSuId == nhanSuId);
        if (bang == null)
        {
            bang = new BangLuong { KyLuongId = ky.Id, NhanSuId = nhanSuId };
            db.BangLuong.Add(bang);
        }
        return bang;
    }

    // ----- Chốt kỳ lương -----

    /// <summary>Kế toán chốt lương khi quản lý cơ sở đã duyệt công và mọi buổi đều có mức lương.</summary>
    public async Task Chot(int coSoId, short thang, short nam)
    {
        nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.KeToan);
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var ky = await chamCongService.KhoaKy(coSoId, thang, nam);
        await Chot(ky, nguoiDung.Id, DateTime.UtcNow);
        await giaoDich.CommitAsync();
    }

    /// <summary>Kiểm tra rồi lưu lại số buổi, đơn giá của từng người. Dữ liệu mẫu cũng dùng hàm này.</summary>
    public async Task Chot(KyLuong ky, int nguoiChotId, DateTime ngayChot)
    {
        if (ky.TrangThai != TrangThaiKyLuong.DaDuyetCong)
            throw LoiNghiepVu.XungDot(ky.TrangThai == TrangThaiKyLuong.DaChot
                ? "Lương tháng này đã chốt rồi." : "Quản lý cơ sở chưa duyệt công của tháng này.");

        var bang = await LayBangLuong(ky);
        var thieuMuc = bang.NhanSu.Where(x => x.ThieuMucLuong).Select(x => x.HoTen).ToList();
        if (thieuMuc.Count > 0)
            throw new LoiNghiepVu($"Còn {thieuMuc.Count} người chưa có mức lương: {string.Join(", ", thieuMuc.Take(5))}" +
                (thieuMuc.Count > 5 ? "..." : "."));
        var amTien = bang.NhanSu.FirstOrDefault(x => x.TongTien < 0);
        if (amTien != null)
            throw new LoiNghiepVu($"Lương của {amTien.HoTen} đang âm, hãy xem lại khoản điều chỉnh.");

        foreach (var nguoi in bang.NhanSu)
        {
            var dong = await LayBangCuaNguoi(ky, nguoi.NhanSuId);
            dong.ChiTiet.AddRange(nguoi.ChiTiet.Select(x => new ChiTietLuong
            {
                LopHocId = x.LopHocId, Loai = x.Loai, SoBuoi = x.SoBuoi, DonGia = x.DonGia!.Value
            }));
        }
        ky.TrangThai = TrangThaiKyLuong.DaChot;
        ky.NguoiChotId = nguoiChotId;
        ky.NgayChot = ngayChot;
        ky.LyDoMoLai = null;
        await db.SaveChangesAsync();
    }

    /// <summary>Quản lý trung tâm mở lại kỳ đã chốt để kế toán sửa. Khoản điều chỉnh vẫn giữ.</summary>
    public async Task MoLai(MoLaiKyLuongDto dto)
    {
        if (!nguoiDung.LaQuanLyTrungTam) throw LoiNghiepVu.KhongCoQuyen();
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var ky = await chamCongService.KhoaKy(dto.CoSoId, dto.Thang, dto.Nam);
        if (ky.TrangThai != TrangThaiKyLuong.DaChot)
            throw new LoiNghiepVu("Kỳ lương này chưa chốt nên không cần mở lại.");
        await db.ChiTietLuong.Where(x => x.BangLuong.KyLuongId == ky.Id).ExecuteDeleteAsync();
        ky.TrangThai = TrangThaiKyLuong.DaDuyetCong;
        ky.NguoiChotId = null;
        ky.NgayChot = null;
        ky.LyDoMoLai = dto.LyDo.Trim();
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    // ----- Tổng hợp -----

    /// <summary>Lương của từng người cộng từ mọi cơ sở, dành cho quản lý trung tâm.</summary>
    public async Task<TongHopLuongDto> LayTongHop(short thang, short nam)
    {
        var cacBang = new List<BangLuongThangDto>();
        foreach (var coSoId in await db.CoSo.OrderBy(x => x.MaCoSo).Select(x => x.Id).ToListAsync())
            cacBang.Add(await LayBangLuong(coSoId, thang, nam));

        var nhanSu = cacBang.SelectMany(b => b.NhanSu.Select(x => new { b.Ky, Luong = x }))
            .GroupBy(x => new { x.Luong.NhanSuId, x.Luong.HoTen })
            .Select(x => new LuongNhanSuDto(x.Key.NhanSuId, x.Key.HoTen,
                x.Select(c => new LuongTheoCoSoDto(c.Ky.CoSoId, c.Ky.TenCoSo, c.Luong.SoBuoi, c.Luong.TongTien)).ToList(),
                x.Sum(c => c.Luong.SoBuoi), x.Sum(c => c.Luong.TongTien), x.Any(c => c.Luong.ThieuMucLuong)))
            .OrderBy(x => x.HoTen).ThenBy(x => x.NhanSuId).ToList();
        return new TongHopLuongDto(cacBang.Select(x => x.Ky).ToList(), nhanSu, nhanSu.Sum(x => x.TongTien));
    }

    /// <summary>Công của người đang đăng nhập ở mọi cơ sở. Tiền lương chỉ hiện khi kế toán đã chốt.</summary>
    public async Task<List<CongCuaToiDto>> LayCuaToi(short thang, short nam)
    {
        var nhanSuId = nguoiDung.Id;
        var coSoIds = await db.PhanCong.Where(x => x.NhanSuId == nhanSuId).Select(x => x.LopHoc.CoSoId)
            .Union(db.ChamCong.Where(x => x.NhanSuId == nhanSuId).Select(x => x.BuoiHoc.LopHoc.CoSoId))
            .Union(db.DiemDanh.Where(x => x.NguoiDayBuId == nhanSuId).Select(x => x.BuoiHoc.LopHoc.CoSoId)).ToListAsync();

        var ketQua = new List<CongCuaToiDto>();
        foreach (var coSoId in coSoIds.Order())
        {
            var ky = await chamCongService.CapNhatCong(coSoId, thang, nam);
            var cong = await chamCongService.LayCuaToi(ky);
            var luong = ky.TrangThai == TrangThaiKyLuong.DaChot
                ? (await LayBangLuong(ky)).NhanSu.FirstOrDefault(x => x.NhanSuId == nhanSuId) : null;
            if (cong.Count > 0 || luong != null)
                ketQua.Add(new CongCuaToiDto(await chamCongService.SangKyDto(ky), cong, luong));
        }
        return ketQua;
    }

    // ----- Dùng chung -----

    private Task<List<ChamCong>> LayCongDuocTinh(KyLuong ky) =>
        chamCongService.CongCuaKy(ky).AsNoTracking().Include(x => x.BuoiHoc).Where(x => x.DuocTinh).ToListAsync();

    private Task<List<MucLuong>> LayMucDaDat(int coSoId) =>
        db.MucLuong.AsNoTracking().Where(x => x.LopHoc.CoSoId == coSoId).ToListAsync();

    private async Task<(Dictionary<int, string> NhanSu, Dictionary<int, LopHoc> Lop)> LayTen(IEnumerable<int> nhanSuIds, IEnumerable<int> lopIds)
    {
        var cacNhanSu = nhanSuIds.Distinct().ToList();
        var cacLop = lopIds.Distinct().ToList();
        return (await db.NhanSu.Where(x => cacNhanSu.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.HoTen),
            await db.LopHoc.AsNoTracking().Include(x => x.MonHoc).Where(x => cacLop.Contains(x.Id)).ToDictionaryAsync(x => x.Id));
    }
}
