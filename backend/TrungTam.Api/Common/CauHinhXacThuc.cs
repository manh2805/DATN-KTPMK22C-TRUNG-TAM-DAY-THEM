using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TrungTam.Api.Data;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Common;

public static class CauHinhXacThuc
{
    /// <summary>Bật xác thực bằng JWT. Giao diện gửi token trong header Authorization: Bearer ...</summary>
    public static void ThemXacThucJwt(this IServiceCollection services, IConfiguration cauHinh)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false; // giữ nguyên tên claim "sub", "role"
            options.TokenValidationParameters = new TokenValidationParameters
            {
                IssuerSigningKey = XacThucService.TaoKhoa(cauHinh),
                ValidateIssuer = false,
                ValidateAudience = false,
                RoleClaimType = "role",
                ClockSkew = TimeSpan.Zero
            };
            options.Events = new JwtBearerEvents { OnTokenValidated = NapVaiTro };
        });
        services.AddAuthorization();
    }

    /// <summary>Chạy sau khi token hợp lệ: chặn tài khoản đã khóa và nạp vai trò hiện tại từ CSDL.</summary>
    private static async Task NapVaiTro(TokenValidatedContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var id = int.Parse(context.Principal!.FindFirstValue("sub")!);
        var nhanSu = await db.NhanSu.AsNoTracking()
            .Include(x => x.VaiTro).ThenInclude(v => v.VaiTro)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (nhanSu == null || nhanSu.TrangThai == TrangThaiTaiKhoan.DaKhoa)
        {
            context.Fail("Tài khoản không còn hoạt động.");
            return;
        }

        // Đang dùng mật khẩu tạm thì chưa có vai trò nào, chỉ đổi được mật khẩu.
        if (nhanSu.PhaiDoiMatKhau) return;

        var danhTinh = (ClaimsIdentity)context.Principal!.Identity!;
        foreach (var v in nhanSu.VaiTro)
        {
            danhTinh.AddClaim(new Claim("role", v.VaiTro.MaVaiTro));
            if (v.CoSoId != null)
                danhTinh.AddClaim(new Claim(NguoiDungHienTai.ClaimVaiTroCoSo, $"{v.VaiTro.MaVaiTro}:{v.CoSoId}"));
        }
    }
}
