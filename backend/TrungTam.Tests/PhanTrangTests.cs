using System.Text.Json;
using TrungTam.Api.Common;

namespace TrungTam.Tests;

[Collection("api")]
public class PhanTrangTests(MayChuThu may)
{
    [Theory]
    [InlineData("/api/tai-khoan")]
    [InlineData("/api/hoc-sinh")]
    [InlineData("/api/lop-hoc")]
    public async Task LayTrang2_KhacTrang1(string url)
    {
        var qlcs = await may.DangNhap("qlcs1");
        for (var i = 0; i < 2; i++)
        {
            await may.ThemHocSinh(qlcs);
            await may.ThemLop(qlcs, may.LopMau(NgayGio.HomNay()));
        }

        var quanLy = await may.DangNhap("quanly"); // chỉ quản lý trung tâm xem được cả ba danh sách
        var trang1 = await quanLy.Doc<JsonElement>($"{url}?Trang=1&SoDong=1");
        var trang2 = await quanLy.Doc<JsonElement>($"{url}?Trang=2&SoDong=1");

        Assert.Equal(2, trang2.GetProperty("trang").GetInt32());
        var dong1 = Assert.Single(trang1.GetProperty("duLieu").EnumerateArray());
        var dong2 = Assert.Single(trang2.GetProperty("duLieu").EnumerateArray());
        Assert.NotEqual(dong1.GetProperty("id").GetInt32(), dong2.GetProperty("id").GetInt32());
    }
}
