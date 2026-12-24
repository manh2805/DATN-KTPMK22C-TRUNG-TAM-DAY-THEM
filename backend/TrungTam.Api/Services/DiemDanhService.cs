using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC6: điểm danh. UC7: nhập điểm kiểm tra, lỗi, ý thức của buổi học.</summary>
public class DiemDanhService(AppDbContext db, QuyenLopService quyenLop, DanhSachLopService danhSachLop)
{
    // ----- UC6: điểm danh -----

    public async Task<BangDiemDanhDto> LayDiemDanh(int buoiHocId)
    {
        var buoi = await LayBuoi(buoiHocId);
        var hocSinh = await LayHocSinhCuaBuoi(buoi);
        var daCo = await db.DiemDanh.AsNoTracking().Where(x => x.BuoiHocId == buoiHocId)
            .Include(x => x.HocSinh).ThenInclude(x => x.PhuHuynh).ThenInclude(x => x.PhuHuynh)
            .Include(x => x.NguoiDayBu).ToDictionaryAsync(x => x.HocSinhId);

        // Em đã điểm danh rồi mà sau đó chuyển lớp lùi ngày thì vẫn hiện để không mất dữ liệu.
        var tatCa = hocSinh.Concat(daCo.Values.Where(x => hocSinh.All(h => h.Id != x.HocSinhId)).Select(x => x.HocSinh));
        var ketQua = tatCa.Select(h =>
        {
            var dong = daCo.GetValueOrDefault(h.Id);
            return new DiemDanhDto(h.Id, h.MaHs, h.HoTen, dong?.TrangThai, dong?.LyDoNghi, dong?.NgayHocBu,
                dong?.NguoiDayBuId, dong?.NguoiDayBu?.HoTen, LienHe(h));
        }).ToList();
        return new BangDiemDanhDto(await SangDto(buoiHocId), await DuocSua(buoi), ketQua);
    }

    public static List<LienHeDto> LienHe(HocSinh hocSinh) =>
        hocSinh.PhuHuynh.Select(p => new LienHeDto(p.PhuHuynh.HoTen, p.PhuHuynh.SoDienThoai, p.QuanHe)).ToList();

    /// <summary>Lưu điểm danh của cả lớp trong một lần. Thiếu em nào thì báo lại, không lưu dở dang.</summary>
    public async Task LuuDiemDanh(int buoiHocId, List<DiemDanhNhapDto> danhSach)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var buoi = await LayBuoiDeNhap(buoiHocId);
        if (danhSach.Count != danhSach.Select(x => x.HocSinhId).Distinct().Count())
            throw new LoiNghiepVu("Danh sách có học sinh bị lặp.");

        var hocSinh = await LayHocSinhCuaBuoi(buoi);
        if (hocSinh.Count == 0)
            throw new LoiNghiepVu("Lớp chưa có học sinh vào ngày này.");
        var chuaDanhDau = hocSinh.Where(h => danhSach.All(x => x.HocSinhId != h.Id)).Select(h => h.HoTen).ToList();
        if (chuaDanhDau.Count > 0)
            throw new LoiNghiepVu($"Còn {chuaDanhDau.Count} học sinh chưa điểm danh: {string.Join(", ", chuaDanhDau.Take(5))}" +
                (chuaDanhDau.Count > 5 ? "..." : "."));

        var daCo = await db.DiemDanh.Where(x => x.BuoiHocId == buoiHocId)
            .Include(x => x.KetQua).Include(x => x.Loi).ToListAsync();
        var nguoiDay = (await LayGiaoVien(buoi.LopHoc.CoSoId)).Select(x => x.Id).ToHashSet();
        foreach (var dto in danhSach)
        {
            var dong = daCo.FirstOrDefault(x => x.HocSinhId == dto.HocSinhId);
            if (dong == null)
            {
                if (hocSinh.All(h => h.Id != dto.HocSinhId))
                    throw new LoiNghiepVu("Có học sinh không học lớp này vào ngày của buổi học.");
                dong = new DiemDanh { BuoiHocId = buoiHocId, HocSinhId = dto.HocSinhId };
                db.DiemDanh.Add(dong);
            }
            GanDiemDanh(dong, dto, buoi, nguoiDay);
        }
        buoi.TrangThai = TrangThaiBuoi.DaHoc;
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    private void GanDiemDanh(DiemDanh dong, DiemDanhNhapDto dto, BuoiHoc buoi, HashSet<int> nguoiDay)
    {
        dong.TrangThai = dto.TrangThai;
        dong.LyDoNghi = dto.TrangThai == TrangThaiDiemDanh.CoMat || string.IsNullOrWhiteSpace(dto.LyDoNghi)
            ? null : dto.LyDoNghi.Trim();
        dong.NgayHocBu = null;
        dong.NguoiDayBuId = null;

        if (dto.TrangThai == TrangThaiDiemDanh.HocBu)
        {
            if (dto.NgayHocBu == null)
                throw new LoiNghiepVu("Học sinh học bù phải có ngày học bù.", "ngayHocBu");
            if (dto.NgayHocBu > NgayGio.HomNay())
                throw new LoiNghiepVu("Chỉ ghi học bù khi học sinh đã học bù xong.", "ngayHocBu");
            if (dto.NguoiDayBuId == null || !nguoiDay.Contains(dto.NguoiDayBuId.Value))
                throw new LoiNghiepVu("Hãy chọn người dạy bù là giáo viên của cơ sở.", "nguoiDayBuId");
            dong.NgayHocBu = dto.NgayHocBu;
            dong.NguoiDayBuId = dto.NguoiDayBuId;
        }
        else if (dto.TrangThai == TrangThaiDiemDanh.Nghi)
        {
            // Đổi từ có mặt sang nghỉ thì điểm và lỗi đã nhập không còn đúng.
            if (dong.KetQua != null) db.KetQuaBuoiHoc.Remove(dong.KetQua);
            db.LoiBuoiHoc.RemoveRange(dong.Loi.ToList());
        }
    }

    /// <summary>Giáo viên đang hoạt động của cơ sở, dùng cho ô chọn người dạy bù.</summary>
    public async Task<List<NhanSuDto>> LayNguoiDayBu(int lopHocId)
    {
        var lop = await quyenLop.LayLopDuocXem(lopHocId);
        return await LayGiaoVien(lop.CoSoId);
    }

    private Task<List<NhanSuDto>> LayGiaoVien(int coSoId) =>
        db.NhanSu.AsNoTracking()
            .Where(x => x.TrangThai == TrangThaiTaiKhoan.HoatDong
                && x.VaiTro.Any(v => v.CoSoId == coSoId && v.VaiTro.MaVaiTro == MaVaiTro.GiaoVien))
            .OrderBy(x => x.HoTen).Select(x => new NhanSuDto(x.Id, x.HoTen)).ToListAsync();

    // ----- UC7: kết quả buổi học -----

    public async Task<BangKetQuaDto> LayKetQua(int buoiHocId)
    {
        var buoi = await LayBuoi(buoiHocId);
        var dong = await db.DiemDanh.AsNoTracking()
            .Where(x => x.BuoiHocId == buoiHocId && x.TrangThai != TrangThaiDiemDanh.Nghi)
            .Include(x => x.HocSinh).Include(x => x.KetQua).Include(x => x.Loi).ThenInclude(x => x.LoaiLoi)
            .AsSplitQuery().OrderBy(x => x.HocSinh.MaHs).ToListAsync();

        // Điểm và lỗi của cả tháng, để tính điểm trung bình và đếm số buổi có lỗi đặc biệt.
        var dau = NgayGio.DauThang(buoi.Ngay.Year, buoi.Ngay.Month);
        var cuoi = dau.AddMonths(1).AddDays(-1);
        var caThang = (await db.DiemDanh.AsNoTracking()
            .Where(x => x.BuoiHoc.LopHocId == buoi.LopHocId && x.BuoiHoc.Ngay >= dau && x.BuoiHoc.Ngay <= cuoi)
            .Select(x => new { x.HocSinhId, Diem = x.KetQua!.DiemKiemTra, CoLoiDacBiet = x.Loi.Any(l => l.LoaiLoi.LaLoiDacBiet) })
            .ToListAsync()).ToLookup(x => x.HocSinhId);

        var hocSinh = dong.Select(x =>
        {
            var coLoiDacBiet = x.Loi.Any(l => l.LoaiLoi.LaLoiDacBiet);
            return new KetQuaDto(x.HocSinhId, x.HocSinh.MaHs, x.HocSinh.HoTen, x.TrangThai, x.KetQua?.DiemKiemTra,
                x.KetQua?.KhongKiemTra ?? false, x.KetQua?.YThuc, x.KetQua?.GioVe, x.KetQua?.NguoiTraoDoi, x.KetQua?.GhiChu,
                x.Loi.Select(l => l.LoaiLoiId).Order().ToList(),
                x.KetQua?.DiemKiemTra < buoi.LopHoc.DiemChuan,
                coLoiDacBiet,
                coLoiDacBiet && caThang[x.HocSinhId].Count(t => t.CoLoiDacBiet) >= 2,
                TinhDiem.TrungBinh(caThang[x.HocSinhId].Select(t => t.Diem)));
        }).ToList();
        return new BangKetQuaDto(await SangDto(buoiHocId), await DuocSua(buoi), buoi.LopHoc.DiemChuan, hocSinh);
    }

    public async Task LuuKetQua(int buoiHocId, List<KetQuaNhapDto> danhSach)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var buoi = await LayBuoiDeNhap(buoiHocId);
        if (buoi.TrangThai != TrangThaiBuoi.DaHoc)
            throw new LoiNghiepVu("Buổi học chưa điểm danh. Hãy điểm danh trước.");

        var daCo = await db.DiemDanh.Where(x => x.BuoiHocId == buoiHocId)
            .Include(x => x.KetQua).Include(x => x.Loi).ToListAsync();
        var loaiLoi = await db.LoaiLoi.ToDictionaryAsync(x => x.MaLoi, x => x.Id);
        foreach (var dto in danhSach)
        {
            var dong = daCo.FirstOrDefault(x => x.HocSinhId == dto.HocSinhId && x.TrangThai != TrangThaiDiemDanh.Nghi)
                ?? throw new LoiNghiepVu("Có học sinh nghỉ hoặc chưa điểm danh nên không nhập kết quả được.");
            if (dto.KhongKiemTra && dto.DiemKiemTra != null)
                throw new LoiNghiepVu("Đã chọn Không kiểm tra thì không nhập điểm.", "diemKiemTra");

            var ketQua = dong.KetQua ??= new KetQuaBuoiHoc();
            ketQua.DiemKiemTra = dto.DiemKiemTra;
            ketQua.KhongKiemTra = dto.KhongKiemTra;
            ketQua.YThuc = dto.YThuc;
            ketQua.GioVe = dto.GioVe;
            ketQua.NguoiTraoDoi = CatKhoangTrang(dto.NguoiTraoDoi);
            ketQua.GhiChu = CatKhoangTrang(dto.GhiChu);
            GanLoi(dong, dto, buoi.LopHoc.Khoi, loaiLoi);
        }
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Lỗi điểm quá thấp do hệ thống tự ghi theo điểm, các lỗi khác lấy theo người nhập chọn.</summary>
    private void GanLoi(DiemDanh dong, KetQuaNhapDto dto, short khoi, Dictionary<string, int> loaiLoi)
    {
        if (dto.LoaiLoiIds.Any(id => !loaiLoi.ContainsValue(id)))
            throw new LoiNghiepVu("Có lỗi không nằm trong danh mục.", "loaiLoiIds");

        var canCo = dto.LoaiLoiIds.ToHashSet();
        canCo.Remove(loaiLoi[MaLoi.KiemTraDuoi3]);
        canCo.Remove(loaiLoi[MaLoi.KiemTraDuoi6]);
        var maLoiDiem = TinhDiem.LoiDiemThap(khoi, dto.DiemKiemTra);
        if (maLoiDiem != null) canCo.Add(loaiLoi[maLoiDiem]);

        db.LoiBuoiHoc.RemoveRange(dong.Loi.Where(x => !canCo.Contains(x.LoaiLoiId)).ToList());
        dong.Loi.AddRange(canCo.Where(id => dong.Loi.All(x => x.LoaiLoiId != id)).Select(id => new LoiBuoiHoc { LoaiLoiId = id }));
    }

    // ----- Dùng chung -----

    private async Task<BuoiHoc> LayBuoi(int id)
    {
        var buoi = await db.BuoiHoc.AsNoTracking().Include(x => x.LopHoc).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy buổi học.");
        await quyenLop.LayLopDuocXem(buoi.LopHocId, buoi.Ngay);
        return buoi;
    }

    /// <summary>Lấy buổi học để nhập liệu: đúng người phụ trách, đã đến ngày học, chưa chốt sổ tháng.</summary>
    private async Task<BuoiHoc> LayBuoiDeNhap(int id)
    {
        var buoi = await db.BuoiHoc.Include(x => x.LopHoc).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy buổi học.");
        await quyenLop.KhoaLopDeNhap(buoi.LopHocId, buoi.Ngay);
        if (buoi.TrangThai == TrangThaiBuoi.DaHuy)
            throw new LoiNghiepVu("Buổi học đã hủy.");
        if (buoi.Ngay > NgayGio.HomNay())
            throw new LoiNghiepVu("Chưa đến ngày học.");
        await quyenLop.KiemTraChuaChotSo(buoi.LopHocId, buoi.Ngay);
        return buoi;
    }

    /// <summary>Cho giao diện biết có mở ô nhập hay không, máy chủ vẫn kiểm tra lại khi lưu.</summary>
    private async Task<bool> DuocSua(BuoiHoc buoi) =>
        buoi.TrangThai != TrangThaiBuoi.DaHuy && buoi.Ngay <= NgayGio.HomNay()
        && await quyenLop.LaNguoiPhuTrach(buoi.LopHocId, buoi.Ngay)
        && !await quyenLop.DaChotSo(buoi.LopHocId, buoi.Ngay);

    private async Task<List<HocSinh>> LayHocSinhCuaBuoi(BuoiHoc buoi) =>
        (await danhSachLop.Lay(buoi.LopHocId, buoi.Ngay, buoi.Ngay)).Where(x => x.CoHoc(buoi.Ngay)).Select(x => x.HocSinh).ToList();

    private Task<BuoiHocDto> SangDto(int id) =>
        db.BuoiHoc.AsNoTracking().Where(x => x.Id == id).Select(BuoiHocService.SangDto).SingleAsync();

    private static string? CatKhoangTrang(string? chu) => string.IsNullOrWhiteSpace(chu) ? null : chu.Trim();
}
