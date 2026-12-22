using TrungTam.Api.Common;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>Kiểm thử các quy tắc tính toán, không cần CSDL.</summary>
public class QuyDinhTests
{
    private static readonly DateOnly Thu3 = new(2026, 12, 22);

    private static LichHoc Buoi(short thu, string tu, string den) =>
        new() { Thu = thu, GioBatDau = TimeOnly.Parse(tu), GioKetThuc = TimeOnly.Parse(den) };

    [Theory]
    [InlineData(14, false)] // đúng 2 tuần thì vẫn được vào thẳng
    [InlineData(15, true)]
    [InlineData(0, false)]
    public void PhaiHocDuoi_KhiLopDaHocHon2Tuan(int soNgay, bool mongDoi) =>
        Assert.Equal(mongDoi, QuyDinh.PhaiHocDuoi(Thu3, Thu3.AddDays(soNgay)));

    [Theory]
    [InlineData(3, "17:00", "19:45", true)]  // trùng hoàn toàn
    [InlineData(3, "19:00", "21:00", true)]  // chồng một phần
    [InlineData(3, "19:45", "21:00", false)] // nối tiếp nhau thì không trùng
    [InlineData(4, "17:00", "19:45", false)] // khác thứ
    public void TrungLich_TheoThuVaGio(short thu, string tu, string den, bool mongDoi) =>
        Assert.Equal(mongDoi, QuyDinh.TrungLich(Buoi(3, "17:00", "19:45"), Thu3, null, Buoi(thu, tu, den), Thu3, null));

    [Fact]
    public void TrungLich_ChiKhiKhoangNgayChungCoThuDo()
    {
        var buoi = Buoi(3, "17:00", "19:45");
        // Dạy thay đúng một ngày thứ 4 thì không đụng buổi thứ 3.
        Assert.False(QuyDinh.TrungLich(buoi, Thu3.AddDays(1), Thu3.AddDays(1), buoi, Thu3, null));
        Assert.True(QuyDinh.TrungLich(buoi, Thu3.AddDays(7), Thu3.AddDays(7), buoi, Thu3, null));
        // Hai khoảng ngày không giao nhau.
        Assert.False(QuyDinh.TrungLich(buoi, Thu3, Thu3.AddDays(6), buoi, Thu3.AddDays(7), null));
    }

    [Fact]
    public void LayThu_ChuNhatLa8()
    {
        Assert.Equal(3, QuyDinh.LayThu(Thu3));
        Assert.Equal(8, QuyDinh.LayThu(new DateOnly(2026, 12, 27)));
    }

    [Fact]
    public void TaoMaLop_GomCoSoTenLopMonNamHoc() =>
        Assert.Equal("CS2-9A3-TOAN-2627", QuyDinh.TaoMaLop("CS2", "9a3", "TOAN", "2026-2027"));
}
