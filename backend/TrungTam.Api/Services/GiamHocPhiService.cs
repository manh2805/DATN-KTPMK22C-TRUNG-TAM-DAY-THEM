using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC10, bước 1a: quản lý cơ sở duyệt khuyến học, miễn học phí theo từng môn.</summary>
public class GiamHocPhiService(AppDbContext db, NguoiDungHienTai nguoiDung)
{
    public async Task<List<GiamHocPhiDto>> LayDanhSach(int coSoId, int? hocSinhId, bool conApDung)
    {
        if (!nguoiDung.LaQuanLyTrungTam) nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo, MaVaiTro.KeToan);
        var homNay = NgayGio.HomNay();
        return await db.GiamHocPhi.AsNoTracking()
            .Where(x => x.DangKyHoc.HocSinh.CoSoId == coSoId
                && (hocSinhId == null || x.DangKyHoc.HocSinhId == hocSinhId)
                && (!conApDung || x.DenNgay == null || x.DenNgay >= homNay))
            .OrderBy(x => x.DangKyHoc.HocSinh.MaHs).ThenBy(x => x.TuNgay)
            .Select(x => new GiamHocPhiDto(x.Id, x.DangKyHocId, x.DangKyHoc.HocSinhId, x.DangKyHoc.HocSinh.MaHs,
                x.DangKyHoc.HocSinh.HoTen, x.DangKyHoc.MonHoc.TenMon, x.Loai, x.PhanTram, x.LyDo, x.TuNgay, x.DenNgay,
                x.NguoiDuyet.HoTen))
            .ToListAsync();
    }

    public async Task<int> Them(GiamHocPhiNhapDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        // Khóa dòng môn đăng ký để không duyệt trùng hai khoản giảm cùng lúc.
        var dangKy = await db.DangKyHoc.FromSql($"SELECT * FROM dang_ky_hoc WHERE id = {dto.DangKyHocId} FOR UPDATE")
            .Include(x => x.HocSinh).SingleOrDefaultAsync() ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy môn đăng ký.");
        nguoiDung.KiemTraQuyen(dangKy.HocSinh.CoSoId, MaVaiTro.QuanLyCoSo);
        if (dangKy.TrangThai == TrangThaiDangKy.DaDung)
            throw new LoiNghiepVu("Học sinh đã dừng môn này.", "dangKyHocId");
        if (dto.TuNgay.Year < 2020)
            throw new LoiNghiepVu("Chưa nhập ngày bắt đầu áp dụng.", "tuNgay");
        if (dto.DenNgay < dto.TuNgay)
            throw new LoiNghiepVu("Ngày kết thúc phải từ ngày bắt đầu trở đi.", "denNgay");
        if (await db.GiamHocPhi.AnyAsync(x => x.DangKyHocId == dto.DangKyHocId
                && (x.DenNgay == null || x.DenNgay >= dto.TuNgay) && (dto.DenNgay == null || x.TuNgay <= dto.DenNgay)))
            throw LoiNghiepVu.XungDot("Môn này đã có khoản giảm trong thời gian đó. Hãy dừng khoản cũ trước.", "tuNgay");

        var giam = new GiamHocPhi
        {
            DangKyHocId = dto.DangKyHocId,
            Loai = dto.Loai,
            PhanTram = dto.Loai == LoaiGiam.MienHocPhi ? (short)100 : dto.PhanTram,
            LyDo = dto.LyDo.Trim(),
            TuNgay = dto.TuNgay,
            DenNgay = dto.DenNgay,
            NguoiDuyetId = nguoiDung.Id
        };
        db.GiamHocPhi.Add(giam);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return giam.Id;
    }

    /// <summary>Dừng áp dụng từ sau một ngày. Phiếu đã phát hành không đổi.</summary>
    public async Task Dung(int id, DateOnly ngay)
    {
        var giam = await db.GiamHocPhi.Include(x => x.DangKyHoc).ThenInclude(x => x.HocSinh).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy khoản giảm.");
        nguoiDung.KiemTraQuyen(giam.DangKyHoc.HocSinh.CoSoId, MaVaiTro.QuanLyCoSo);
        if (ngay < giam.TuNgay || ngay > (giam.DenNgay ?? DateOnly.MaxValue))
            throw new LoiNghiepVu("Ngày dừng phải nằm trong thời gian áp dụng.", "ngay");
        giam.DenNgay = ngay;
        await db.SaveChangesAsync();
    }
}
