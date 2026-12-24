using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TrungTam.Api.Common;

/// <summary>
/// Chỉ cho dịch vụ nội bộ (tác vụ định kỳ, trợ lý AI) gọi, bằng một khóa chung đặt trong cấu hình.
/// Các dịch vụ này không phải người dùng nên không có tài khoản và token.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class KhoaDichVuAttribute : Attribute, IAuthorizationFilter
{
    public const string TenHeader = "X-Khoa-Dich-Vu";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var khoa = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()["KhoaDichVu"];
        var guiLen = context.HttpContext.Request.Headers[TenHeader].ToString();
        // Chưa đặt khóa hoặc khóa quá ngắn thì không cho ai gọi. So sánh với thời gian cố định để không dò được khóa.
        if (string.IsNullOrEmpty(khoa) || khoa.Length < 32
            || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(khoa), Encoding.UTF8.GetBytes(guiLen)))
            context.Result = new UnauthorizedResult();
    }
}
