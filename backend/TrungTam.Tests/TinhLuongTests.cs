using TrungTam.Api.Common;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>Kiểm thử công thức tính lương, không cần CSDL.</summary>
public class TinhLuongTests
{
    private static MucLuong Muc(decimal donGia, int ngay, LoaiCong loai = LoaiCong.QuanSinh, int lopId = 1) =>
        new() { NhanSuId = 1, LopHocId = lopId, Loai = loai, DonGia = donGia, ApDungTu = new DateOnly(2026, 9, ngay) };

    private static ChamCong Cong(int ngay, LoaiCong loai = LoaiCong.QuanSinh, int lopId = 1, bool duocTinh = true) =>
        new() { NhanSuId = 1, Loai = loai, Ngay = new DateOnly(2026, 9, ngay), DuocTinh = duocTinh, BuoiHoc = new BuoiHoc { LopHocId = lopId } };

    [Theory]
    [InlineData(4, null)]
    [InlineData(5, 100_000)]
    [InlineData(14, 100_000)]
    [InlineData(15, 120_000)]
    [InlineData(30, 120_000)]
    public void DonGia_LayMucGanNhatKhongSauNgayDay(int ngay, int? mongDoi) =>
        Assert.Equal((decimal?)mongDoi, TinhLuong.DonGia([Muc(120_000, 15), Muc(100_000, 5)], new DateOnly(2026, 9, ngay)));

    [Fact]
    public void GopCong_DoiMucGiuaThang_TachHaiDong()
    {
        var dong = TinhLuong.GopCong([Cong(7), Cong(14), Cong(21)], [Muc(100_000, 1), Muc(120_000, 15)]);
        Assert.Equal([new(1, 1, LoaiCong.QuanSinh, 2, 100_000), new(1, 1, LoaiCong.QuanSinh, 1, 120_000)], dong.OrderBy(x => x.DonGia));
    }

    [Fact]
    public void GopCong_BoBuoiKhongTinh_TachTheoLopVaLoaiCong()
    {
        var dong = TinhLuong.GopCong(
            [Cong(1), Cong(2, duocTinh: false), Cong(3, lopId: 2), Cong(4, LoaiCong.DayThay)],
            [Muc(100_000, 1), Muc(500_000, 1, LoaiCong.DayThay)]);
        Assert.Equal(3, dong.Count);
        Assert.Contains(new DongLuong(1, 1, LoaiCong.QuanSinh, 1, 100_000), dong);
        Assert.Contains(new DongLuong(1, 1, LoaiCong.DayThay, 1, 500_000), dong);
        Assert.Contains(new DongLuong(1, 2, LoaiCong.QuanSinh, 1, null), dong); // lớp 2 chưa đặt mức lương
    }
}
