using System.Net;
using System.Net.Http.Json;
using TrungTam.Api.Dtos;

namespace TrungTam.Tests;

[Collection("api")]
public class TaiKhoanTests(MayChuThu may)
{
    private Task<HttpResponseMessage> ThuDangNhap(string tenDangNhap, string matKhau) =>
        may.CreateClient().PostAsJsonAsync("/api/xac-thuc/dang-nhap", new { tenDangNhap, matKhau });

    [Fact]
    public async Task DangNhap_SaiMatKhau_BaoLoi401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await ThuDangNhap("qlcs1", "sai-mat-khau")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ThuDangNhap("khong-co-nguoi-nay", "abc")).StatusCode);
    }

    [Fact]
    public async Task KhongCoToken_BaoLoi401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await may.CreateClient().GetAsync("/api/hoc-sinh")).StatusCode);

    [Fact]
    public async Task ChiQuanLyTrungTam_XemDuocTaiKhoan()
    {
        var qlcs = await may.DangNhap("qlcs1");
        Assert.Equal(HttpStatusCode.Forbidden, (await qlcs.GetAsync("/api/tai-khoan")).StatusCode);
        var quanLy = await may.DangNhap("quanly");
        Assert.Equal(HttpStatusCode.OK, (await quanLy.GetAsync("/api/tai-khoan")).StatusCode);
    }

    [Fact]
    public async Task TaiKhoanMoi_PhaiDoiMatKhauTam_RoiMoiCoQuyen()
    {
        var quanLy = await may.DangNhap("quanly");
        var tao = await (await quanLy.PostAsJsonAsync("/api/tai-khoan", new
        {
            hoTen = "Người mới",
            tenDangNhap = "NguoiMoi",
            vaiTro = new[]
            {
                new { maVaiTro = "GV", coSoId = may.CoSo1 },
                new { maVaiTro = "QS", coSoId = may.CoSo2 }
            }
        })).DocJson<MatKhauTamDto>();
        Assert.Equal("nguoimoi", tao.TenDangNhap);

        var nguoiMoi = await may.DangNhap("nguoimoi", tao.MatKhauTam);
        Assert.Equal(HttpStatusCode.Forbidden, (await nguoiMoi.GetAsync("/api/lop-hoc")).StatusCode);

        (await nguoiMoi.PutAsJsonAsync("/api/xac-thuc/mat-khau",
            new { matKhauCu = tao.MatKhauTam, matKhauMoi = "MatKhauRieng9" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await nguoiMoi.GetAsync("/api/lop-hoc")).StatusCode);

        var toi = await nguoiMoi.Doc<NguoiDungDto>("/api/xac-thuc/toi");
        Assert.False(toi.PhaiDoiMatKhau);
        Assert.Equal(["GV", "QS"], toi.VaiTro.Select(x => x.MaVaiTro).Order());
    }

    [Fact]
    public async Task KhoaTaiKhoan_TokenCuMatTacDungNgay()
    {
        var quanLy = await may.DangNhap("quanly");
        var tao = await (await quanLy.PostAsJsonAsync("/api/tai-khoan", new
        {
            hoTen = "Sắp bị khóa",
            tenDangNhap = "sapkhoa",
            vaiTro = new[] { new { maVaiTro = "KT", coSoId = may.CoSo1 } }
        })).DocJson<MatKhauTamDto>();
        var nguoiBiKhoa = await may.DangNhap("sapkhoa", tao.MatKhauTam);

        (await quanLy.PostAsync($"/api/tai-khoan/{tao.Id}/khoa", null)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await nguoiBiKhoa.GetAsync("/api/xac-thuc/toi")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ThuDangNhap("sapkhoa", tao.MatKhauTam)).StatusCode);
        // Sai mật khẩu thì không được cho biết tài khoản đang bị khóa.
        Assert.Equal(HttpStatusCode.Unauthorized, (await ThuDangNhap("sapkhoa", "sai")).StatusCode);
    }

    [Fact]
    public async Task TrungTenDangNhap_BaoLoiTaiO()
    {
        var quanLy = await may.DangNhap("quanly");
        var phanHoi = await quanLy.PostAsJsonAsync("/api/tai-khoan", new
        {
            hoTen = "Trùng tên",
            tenDangNhap = "QLCS1",
            vaiTro = new[] { new { maVaiTro = "GV", coSoId = may.CoSo1 } }
        });
        Assert.Equal(HttpStatusCode.Conflict, phanHoi.StatusCode);
        Assert.Equal(["tenDangNhap"], await phanHoi.CacOLoi());
    }

    [Fact]
    public async Task SuaVaiTro_GiuVaiTroCu_ThemVaiTroMoi()
    {
        var quanLy = await may.DangNhap("quanly");
        var tao = await (await quanLy.PostAsJsonAsync("/api/tai-khoan", new
        {
            hoTen = "Đổi vai trò",
            tenDangNhap = "doivaitro",
            vaiTro = new[] { new { maVaiTro = "GV", coSoId = may.CoSo1 }, new { maVaiTro = "QS", coSoId = may.CoSo1 } }
        })).DocJson<MatKhauTamDto>();

        (await quanLy.PutAsJsonAsync($"/api/tai-khoan/{tao.Id}", new
        {
            hoTen = "Đổi vai trò",
            vaiTro = new[] { new { maVaiTro = "GV", coSoId = may.CoSo1 }, new { maVaiTro = "KT", coSoId = may.CoSo2 } }
        })).EnsureSuccessStatusCode();

        var taiKhoan = await quanLy.Doc<TaiKhoanDto>($"/api/tai-khoan/{tao.Id}");
        Assert.Equal(["GV", "KT"], taiKhoan.VaiTro.Select(x => x.MaVaiTro).Order());
    }

    [Fact]
    public async Task QuanLyTrungTam_KhongTuKhoaMinh()
    {
        var quanLy = await may.DangNhap("quanly");
        var phanHoi = await quanLy.PostAsync($"/api/tai-khoan/{may.NhanSu["quanly"]}/khoa", null);
        Assert.Equal(HttpStatusCode.BadRequest, phanHoi.StatusCode);
    }
}
