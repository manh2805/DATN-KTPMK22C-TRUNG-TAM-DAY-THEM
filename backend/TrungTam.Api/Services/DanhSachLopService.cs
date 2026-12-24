using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Data;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>Một học sinh của lớp cùng các lần xếp lớp, để biết em có học vào một ngày hay không.</summary>
public class HocSinhCuaLop(HocSinh hocSinh, List<XepLop> xepLop)
{
    public HocSinh HocSinh { get; } = hocSinh;

    /// <summary>Ngày đó em thuộc lớp và không tạm nghỉ, không bị đình chỉ.</summary>
    public bool CoHoc(DateOnly ngay) =>
        xepLop.Any(x => x.NgayBatDau <= ngay && (x.NgayKetThuc == null || x.NgayKetThuc >= ngay))
        && HocSinh.LichSuTrangThai.Where(x => x.NgayApDung <= ngay).OrderBy(x => x.NgayApDung).ThenBy(x => x.Id)
            .LastOrDefault()?.TrangThai is not (TrangThaiHocSinh.TamNghi or TrangThaiHocSinh.DinhChi);
}

/// <summary>Tìm học sinh của lớp trong một khoảng ngày, dùng cho điểm danh, sổ tháng và học phí.</summary>
public class DanhSachLopService(AppDbContext db)
{
    public async Task<List<HocSinhCuaLop>> Lay(int lopHocId, DateOnly tuNgay, DateOnly denNgay) =>
        (await Lay([lopHocId], tuNgay, denNgay))[lopHocId].ToList();

    /// <summary>
    /// Lấy một lần cho nhiều lớp. Em đang học đuổi thì chưa học chung với lớp chính,
    /// chỉ có tên trong danh sách của lớp học đuổi.
    /// </summary>
    public async Task<ILookup<int, HocSinhCuaLop>> Lay(List<int> lopHocIds, DateOnly tuNgay, DateOnly denNgay)
    {
        var xepLop = await db.XepLop.AsNoTracking()
            .Where(x => lopHocIds.Contains(x.LopHocId) && x.NgayBatDau <= denNgay
                && (x.NgayKetThuc == null || x.NgayKetThuc >= tuNgay)
                && (x.Loai == LoaiXepLop.HocChinh || x.LopHoc.HinhThuc == HinhThucLop.HocDuoi))
            .Include(x => x.DangKyHoc).ThenInclude(x => x.HocSinh).ThenInclude(x => x.LichSuTrangThai)
            .Include(x => x.DangKyHoc).ThenInclude(x => x.HocSinh).ThenInclude(x => x.PhuHuynh).ThenInclude(x => x.PhuHuynh)
            .AsSplitQuery()
            .ToListAsync();
        return xepLop
            .GroupBy(x => new { x.LopHocId, x.DangKyHoc.HocSinhId })
            .Select(x => new { x.Key.LopHocId, HocSinh = new HocSinhCuaLop(x.First().DangKyHoc.HocSinh, x.ToList()) })
            .OrderBy(x => x.HocSinh.HocSinh.MaHs)
            .ToLookup(x => x.LopHocId, x => x.HocSinh);
    }
}
