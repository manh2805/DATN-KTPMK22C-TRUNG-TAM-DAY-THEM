using TrungTam.Api.Common;

namespace TrungTam.Tests;

/// <summary>Kiểm thử các công thức tính điểm tháng, không cần CSDL.</summary>
public class TinhDiemTests
{
    private static List<decimal?> Diem(params double[] diem) => diem.Select(x => (decimal?)x).ToList();

    [Fact]
    public void TrungBinh_KhongTinhBuoiKhongKiemTra()
    {
        Assert.Equal(7.5m, TinhDiem.TrungBinh([8, null, 7]));
        Assert.Equal(6.67m, TinhDiem.TrungBinh([5, 7, 8]));
        Assert.Null(TinhDiem.TrungBinh([null, null]));
    }

    [Fact]
    public void XepHang_BangDiemThiCungHang()
    {
        var caLop = new List<decimal?> { 9, 8, 8, 5, null };
        Assert.Equal(new short?[] { 1, 2, 2, 4, null }, caLop.Select(x => TinhDiem.XepHang(x, caLop)));
    }

    [Theory]
    [InlineData(new[] { 2.5, 2, 1 }, true)]             // 3 bài liên tục dưới 3
    [InlineData(new[] { 2.5, 2, 3, 2 }, false)]         // bị ngắt quãng
    [InlineData(new[] { 4.0, 4, 4, 4, 4, 4 }, true)]    // 6 bài liên tục dưới 5
    [InlineData(new[] { 4.0, 4, 4, 4, 4, 5 }, false)]
    public void CanTangCuong_TheoNguongCuaLop(double[] diem, bool mongDoi) =>
        Assert.Equal(mongDoi, TinhDiem.CanTangCuong(Diem(diem)));

    [Theory]
    [InlineData(9, 3.0, MaLoi.KiemTraDuoi3)]
    [InlineData(9, 3.25, null)]
    [InlineData(5, 6.0, MaLoi.KiemTraDuoi6)]
    [InlineData(5, 6.5, null)]
    public void LoiDiemThap_TheoCapHoc(short khoi, double diem, string? mongDoi) =>
        Assert.Equal(mongDoi, TinhDiem.LoiDiemThap(khoi, (decimal)diem));
}
