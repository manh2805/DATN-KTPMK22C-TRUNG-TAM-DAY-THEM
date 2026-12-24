using Bogus;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Data;

/// <summary>
/// Dữ liệu giả về lương: tháng trước nữa đã chốt, tháng trước đang chấm công và còn một buổi bị báo sai.
/// Mức lương là số ngẫu nhiên, không phải mức của trung tâm.
/// </summary>
public static class DuLieuMauLuong
{
    public static async Task Tao(AppDbContext db, Faker faker, ChamCongService chamCongService, LuongService luongService)
    {
        var homNay = NgayGio.HomNay();
        var thangTruoc = NgayGio.DauThang(homNay.Year, homNay.Month).AddMonths(-1);
        await TaoDayThayKhacCoSo(db, thangTruoc);

        foreach (var coSoId in await db.CoSo.OrderBy(x => x.Id).Select(x => x.Id).ToListAsync())
        {
            var quanLyId = await TimNguoi(db, coSoId, MaVaiTro.QuanLyCoSo);
            var keToanId = await TimNguoi(db, coSoId, MaVaiTro.KeToan);
            var mucLuong = await TaoMucLuong(db, faker, coSoId, quanLyId);

            // Tháng trước nữa: công đã duyệt, có thưởng và tạm ứng, kế toán đã chốt.
            var thangDaChot = thangTruoc.AddMonths(-1);
            var ky = await chamCongService.CapNhatCong(coSoId, (short)thangDaChot.Month, (short)thangDaChot.Year);
            ky.TrangThai = TrangThaiKyLuong.DaDuyetCong;
            ky.NguoiDuyetId = quanLyId;
            ky.NgayDuyet = GioLamViec(thangTruoc);
            ky.BangLuong =
            [
                new BangLuong { NhanSuId = mucLuong.First(x => x.Loai == LoaiCong.QuanSinh).NhanSuId, DieuChinh = 200_000, LyDoDieuChinh = "Thưởng đi làm đủ buổi" },
                new BangLuong { NhanSuId = mucLuong.First(x => x.Loai == LoaiCong.DayChinh).NhanSuId, DieuChinh = -1_000_000, LyDoDieuChinh = "Đã tạm ứng giữa tháng" }
            ];
            await db.SaveChangesAsync();
            await luongService.Chot(ky, keToanId, GioLamViec(thangTruoc.AddDays(1)));

            // Tháng trước: còn một buổi quản sinh báo sai, quản lý cơ sở xem xong mới duyệt được.
            var kyMoi = await chamCongService.CapNhatCong(coSoId, (short)thangTruoc.Month, (short)thangTruoc.Year);
            var cong = await chamCongService.CongCuaKy(kyMoi).Where(x => x.Loai == LoaiCong.QuanSinh).OrderBy(x => x.Ngay).ThenBy(x => x.Id).FirstAsync();
            cong.BaoSai = "Hôm đó tôi nghỉ, có người khác trực thay";
            cong.ChoXuLy = true;
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
        }
    }

    /// <summary>gvqs1 ở cơ sở 1 sang dạy thay hai tuần ở cơ sở 2, để có người nhận lương ở hai cơ sở.</summary>
    private static async Task TaoDayThayKhacCoSo(AppDbContext db, DateOnly thangTruoc)
    {
        var nguoi = await db.NhanSu.FirstAsync(x => x.TenDangNhap == "gvqs1");
        var lop = await db.LopHoc.FirstAsync(x => x.CoSo.MaCoSo == "CS2" && x.TenLop == "7A1" && x.MonHoc.MaMon == MaMonHoc.Toan);
        db.NhanSuVaiTro.Add(new NhanSuVaiTro
        {
            NhanSu = nguoi, CoSoId = lop.CoSoId, VaiTro = await db.VaiTro.FirstAsync(x => x.MaVaiTro == MaVaiTro.GiaoVien)
        });
        db.PhanCong.Add(new PhanCong
        {
            LopHoc = lop, NhanSu = nguoi, NhiemVu = NhiemVu.GiaoVienDayThay, TuNgay = thangTruoc.AddDays(7), DenNgay = thangTruoc.AddDays(20)
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Mỗi người ở mỗi lớp một mức riêng, áp dụng từ ngày vào lớp.</summary>
    private static async Task<List<MucLuong>> TaoMucLuong(AppDbContext db, Faker faker, int coSoId, int quanLyId)
    {
        var phanCong = await db.PhanCong.AsNoTracking().Where(x => x.LopHoc.CoSoId == coSoId).OrderBy(x => x.Id).ToListAsync();
        var mucLuong = phanCong.Select(x => new MucLuong
        {
            NhanSuId = x.NhanSuId,
            LopHocId = x.LopHocId,
            Loai = ChamCongService.SangLoaiCong(x.NhiemVu),
            DonGia = x.NhiemVu == NhiemVu.QuanSinh ? faker.Random.Int(10, 17) * 10_000 : faker.Random.Int(8, 12) * 50_000,
            ApDungTu = x.TuNgay,
            NguoiDatId = quanLyId
        }).ToList();
        db.MucLuong.AddRange(mucLuong);
        await db.SaveChangesAsync();
        return mucLuong;
    }

    private static Task<int> TimNguoi(AppDbContext db, int coSoId, string maVaiTro) =>
        db.NhanSu.Where(x => x.VaiTro.Any(v => v.CoSoId == coSoId && v.VaiTro.MaVaiTro == maVaiTro)).OrderBy(x => x.Id).Select(x => x.Id).FirstAsync();

    /// <summary>9 giờ sáng ngày đó theo giờ Việt Nam.</summary>
    private static DateTime GioLamViec(DateOnly ngay) => ngay.ToDateTime(new TimeOnly(2, 0), DateTimeKind.Utc);
}
