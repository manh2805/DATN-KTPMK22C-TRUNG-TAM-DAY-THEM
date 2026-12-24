using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>Trả lời hai câu hỏi dùng ở nhiều nơi: ai được xem lớp này, ai được nhập dữ liệu học tập của lớp.</summary>
public class QuyenLopService(AppDbContext db, NguoiDungHienTai nguoiDung)
{
    /// <summary>
    /// Quản lý trung tâm xem mọi lớp. Người giữ một trong các vai trò đã cho thì xem mọi lớp của cơ sở mình.
    /// Còn lại chỉ xem lớp được phân công. Người có nhiều vai trò thì xem được tất cả phần đó.
    /// </summary>
    public IQueryable<LopHoc> LocLopDuocXem(IQueryable<LopHoc> truyVan, params string[] vaiTroCaCoSo)
    {
        if (nguoiDung.LaQuanLyTrungTam) return truyVan;
        var coSo = nguoiDung.CacCoSo(vaiTroCaCoSo);
        var nhanSuId = nguoiDung.Id;
        var homNay = NgayGio.HomNay();
        return truyVan.Where(x => coSo.Contains(x.CoSoId)
            || x.PhanCong.Any(p => p.NhanSuId == nhanSuId && (p.DenNgay == null || p.DenNgay >= homNay)));
    }

    /// <summary>
    /// Lấy lớp để xem dữ liệu học tập, báo lỗi 404 nếu không được xem.
    /// Người dạy thay một ngày đã qua vẫn xem được đúng buổi mình dạy, khi truyền ngày của buổi đó.
    /// </summary>
    public async Task<LopHoc> LayLopDuocXem(int lopHocId, DateOnly? ngay = null)
    {
        var lop = await LocLopDuocXem(db.LopHoc.AsNoTracking(), MaVaiTro.QuanLyCoSo)
            .Include(x => x.MonHoc).FirstOrDefaultAsync(x => x.Id == lopHocId);
        if (lop == null && ngay != null && await LaNguoiPhuTrach(lopHocId, ngay.Value))
            lop = await db.LopHoc.AsNoTracking().Include(x => x.MonHoc).FirstOrDefaultAsync(x => x.Id == lopHocId);
        return lop ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");
    }

    /// <summary>Người dùng đang phụ trách lớp, hoặc đã phụ trách lớp vào ngày đó.</summary>
    public Task<bool> LaNguoiPhuTrach(int lopHocId, DateOnly ngay)
    {
        var nhanSuId = nguoiDung.Id;
        var homNay = NgayGio.HomNay();
        return db.PhanCong.AnyAsync(x => x.LopHocId == lopHocId && x.NhanSuId == nhanSuId
            && ((x.TuNgay <= homNay && (x.DenNgay == null || x.DenNgay >= homNay))
                || (x.TuNgay <= ngay && (x.DenNgay == null || x.DenNgay >= ngay))));
    }

    /// <summary>
    /// Kiểm tra quyền nhập liệu rồi khóa dòng lớp đến hết giao dịch,
    /// để không ai sửa điểm trong lúc người khác đang chốt sổ của lớp đó.
    /// </summary>
    public async Task<LopHoc> KhoaLopDeNhap(int lopHocId, DateOnly ngay)
    {
        if (!await LaNguoiPhuTrach(lopHocId, ngay))
            throw LoiNghiepVu.KhongCoQuyen("Bạn không phụ trách lớp này.");
        return await db.LopHoc.FromSql($"SELECT * FROM lop_hoc WHERE id = {lopHocId} FOR UPDATE").SingleAsync();
    }

    /// <summary>Quản lý cơ sở và người phụ trách lớp được thêm, sửa, hủy buổi học và xếp lịch thi khảo sát.</summary>
    public async Task<LopHoc> LayLopDeXepLich(int lopHocId, DateOnly ngay)
    {
        var lop = await db.LopHoc.FindAsync(lopHocId) ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");
        if (!nguoiDung.CacCoSo(MaVaiTro.QuanLyCoSo).Contains(lop.CoSoId) && !await LaNguoiPhuTrach(lopHocId, ngay))
            throw LoiNghiepVu.KhongCoQuyen("Bạn không phụ trách lớp này.");
        return lop;
    }

    /// <summary>Tháng đã chốt sổ thì không sửa điểm danh, điểm của tháng đó nữa.</summary>
    public async Task KiemTraChuaChotSo(int lopHocId, DateOnly ngay)
    {
        if (await DaChotSo(lopHocId, ngay))
            throw LoiNghiepVu.XungDot($"Sổ học tập tháng {ngay.Month}/{ngay.Year} đã chốt. Hãy mở lại sổ trước khi sửa.");
    }

    public Task<bool> DaChotSo(int lopHocId, DateOnly ngay) =>
        db.SoHocTap.AnyAsync(x => x.LopHocId == lopHocId && x.Thang == ngay.Month && x.Nam == ngay.Year
            && x.TrangThai == TrangThaiSo.DaChot);
}
