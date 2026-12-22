using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC5: phân công giáo viên chính, giáo viên dạy thay, quản sinh.</summary>
public class PhanCongService(AppDbContext db, NguoiDungHienTai nguoiDung)
{
    /// <summary>Nhân sự đang hoạt động có vai trò phù hợp ở một cơ sở, dùng cho ô chọn người.</summary>
    public async Task<List<NhanSuDto>> LayNhanSu(int coSoId, NhiemVu nhiemVu)
    {
        nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo);
        var maVaiTro = VaiTroCan(nhiemVu);
        return await db.NhanSu.AsNoTracking()
            .Where(x => x.TrangThai == TrangThaiTaiKhoan.HoatDong
                && x.VaiTro.Any(v => v.CoSoId == coSoId && v.VaiTro.MaVaiTro == maVaiTro))
            .OrderBy(x => x.HoTen)
            .Select(x => new NhanSuDto(x.Id, x.HoTen))
            .ToListAsync();
    }

    public async Task Them(int lopHocId, PhanCongNhapDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        // Khóa dòng nhân sự để hai quản lý không cùng lúc phân một người vào hai lớp trùng giờ.
        await db.NhanSu.FromSql($"SELECT * FROM nhan_su WHERE id = {dto.NhanSuId} FOR UPDATE").SingleOrDefaultAsync();

        var lop = await db.LopHoc.Include(x => x.LichHoc).Include(x => x.PhanCong).AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == lopHocId) ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");
        nguoiDung.KiemTraQuyen(lop.CoSoId, MaVaiTro.QuanLyCoSo);
        if (lop.TrangThai == TrangThaiLop.DaDong)
            throw new LoiNghiepVu("Lớp đã đóng.");

        KiemTraNgay(dto);
        await KiemTraVaiTro(dto, lop.CoSoId);
        KiemTraTrungNhiemVu(dto, lop);

        var phanCong = new PhanCong
        {
            NhanSuId = dto.NhanSuId,
            NhiemVu = dto.NhiemVu,
            TuNgay = dto.TuNgay,
            DenNgay = dto.DenNgay
        };
        await KiemTraTrungLich(lop, phanCong, "nhanSuId");
        lop.PhanCong.Add(phanCong);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Kết thúc một phân công, ví dụ khi đổi giáo viên chính.</summary>
    public async Task KetThuc(int lopHocId, int phanCongId, DateOnly ngay)
    {
        var phanCong = await db.PhanCong.Include(x => x.LopHoc)
            .FirstOrDefaultAsync(x => x.Id == phanCongId && x.LopHocId == lopHocId)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy phân công.");
        nguoiDung.KiemTraQuyen(phanCong.LopHoc.CoSoId, MaVaiTro.QuanLyCoSo);
        if (ngay < phanCong.TuNgay || ngay > (phanCong.DenNgay ?? DateOnly.MaxValue))
            throw new LoiNghiepVu("Ngày kết thúc phải nằm trong thời gian được phân công.", "ngay");
        phanCong.DenNgay = ngay;
        await db.SaveChangesAsync();
    }

    /// <summary>Kết thúc mọi phân công còn hiệu lực khi đóng lớp.</summary>
    public void KetThucTatCa(LopHoc lop, DateOnly ngay)
    {
        foreach (var phanCong in lop.PhanCong.Where(x => x.DenNgay == null || x.DenNgay > ngay).ToList())
        {
            if (phanCong.TuNgay > ngay)
                db.PhanCong.Remove(phanCong); // chưa đến ngày phụ trách
            else
                phanCong.DenNgay = ngay;
        }
    }

    /// <summary>Kiểm tra lại lịch của mọi người đang phụ trách lớp, dùng khi lớp đổi giờ học.</summary>
    public async Task KiemTraTrungLichCaLop(LopHoc lop)
    {
        var homNay = NgayGio.HomNay();
        foreach (var phanCong in lop.PhanCong.Where(x => x.DenNgay == null || x.DenNgay >= homNay))
            await KiemTraTrungLich(lop, phanCong, "lichHoc");
    }

    /// <summary>Báo lỗi nếu người được phân công đã có lớp khác trùng giờ.</summary>
    private async Task KiemTraTrungLich(LopHoc lop, PhanCong phanCong, string truong)
    {
        // Chỉ xét từ hôm nay trở đi, các buổi đã qua không còn cần sắp xếp.
        var homNay = NgayGio.HomNay();
        var tuNgay = phanCong.TuNgay > homNay ? phanCong.TuNgay : homNay;

        var lopKhac = await db.PhanCong.AsNoTracking()
            .Include(x => x.NhanSu)
            .Include(x => x.LopHoc).ThenInclude(x => x.LichHoc)
            .Where(x => x.NhanSuId == phanCong.NhanSuId && x.LopHocId != lop.Id
                && x.LopHoc.TrangThai == TrangThaiLop.DangMo && (x.DenNgay == null || x.DenNgay >= tuNgay))
            .ToListAsync();

        foreach (var khac in lopKhac)
            foreach (var buoiKhac in khac.LopHoc.LichHoc)
                if (lop.LichHoc.Any(buoi => QuyDinh.TrungLich(
                        buoi, tuNgay, phanCong.DenNgay, buoiKhac, khac.TuNgay, khac.DenNgay)))
                    throw LoiNghiepVu.XungDot(
                        $"{khac.NhanSu.HoTen} đã có lớp {khac.LopHoc.MaLop} vào {TenThu(buoiKhac.Thu)}, " +
                        $"{buoiKhac.GioBatDau:HH:mm}-{buoiKhac.GioKetThuc:HH:mm}.", truong);
    }

    private static void KiemTraNgay(PhanCongNhapDto dto)
    {
        if (dto.TuNgay.Year < 2020)
            throw new LoiNghiepVu("Chưa nhập ngày bắt đầu.", "tuNgay");
        if (dto.DenNgay < dto.TuNgay)
            throw new LoiNghiepVu("Đến ngày phải từ ngày bắt đầu trở đi.", "denNgay");
        if (dto.NhiemVu == NhiemVu.GiaoVienDayThay && dto.DenNgay == null)
            throw new LoiNghiepVu("Dạy thay phải có ngày kết thúc.", "denNgay");
    }

    private async Task KiemTraVaiTro(PhanCongNhapDto dto, int coSoId)
    {
        var maVaiTro = VaiTroCan(dto.NhiemVu);
        var hopLe = await db.NhanSu.AnyAsync(x => x.Id == dto.NhanSuId && x.TrangThai == TrangThaiTaiKhoan.HoatDong
            && x.VaiTro.Any(v => v.CoSoId == coSoId && v.VaiTro.MaVaiTro == maVaiTro));
        if (!hopLe)
            throw new LoiNghiepVu("Người này không có vai trò phù hợp ở cơ sở của lớp.", "nhanSuId");
    }

    private static void KiemTraTrungNhiemVu(PhanCongNhapDto dto, LopHoc lop)
    {
        var cungThoiGian = lop.PhanCong.Where(x =>
            x.TuNgay <= (dto.DenNgay ?? DateOnly.MaxValue) && dto.TuNgay <= (x.DenNgay ?? DateOnly.MaxValue)).ToList();

        if (dto.NhiemVu == NhiemVu.GiaoVienChinh && cungThoiGian.Any(x => x.NhiemVu == NhiemVu.GiaoVienChinh))
            throw LoiNghiepVu.XungDot("Lớp đã có giáo viên chính. Hãy kết thúc phân công cũ trước.", "nhanSuId");
        if (cungThoiGian.Any(x => x.NhanSuId == dto.NhanSuId))
            throw LoiNghiepVu.XungDot("Người này đang phụ trách lớp rồi.", "nhanSuId");
    }

    private static string VaiTroCan(NhiemVu nhiemVu) =>
        nhiemVu == NhiemVu.QuanSinh ? MaVaiTro.QuanSinh : MaVaiTro.GiaoVien;

    private static string TenThu(short thu) => thu == 8 ? "Chủ nhật" : $"thứ {thu}";
}
