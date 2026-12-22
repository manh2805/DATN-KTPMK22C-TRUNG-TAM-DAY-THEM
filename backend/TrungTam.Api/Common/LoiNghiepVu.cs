using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TrungTam.Api.Common;

/// <summary>
/// Lỗi do vi phạm quy tắc nghiệp vụ. Service ném lỗi này, XuLyLoi đổi thành phản hồi HTTP.
/// Truong là tên ô nhập bị lỗi để giao diện hiện thông báo đúng chỗ.
/// </summary>
public class LoiNghiepVu(string thongBao, string? truong = null, int maHttp = StatusCodes.Status400BadRequest)
    : Exception(thongBao)
{
    public string? Truong { get; } = truong;
    public int MaHttp { get; } = maHttp;

    public static LoiNghiepVu KhongTimThay(string thongBao) => new(thongBao, null, StatusCodes.Status404NotFound);
    public static LoiNghiepVu KhongCoQuyen(string thongBao = "Bạn không có quyền thực hiện việc này.") =>
        new(thongBao, null, StatusCodes.Status403Forbidden);
    public static LoiNghiepVu XungDot(string thongBao, string? truong = null) =>
        new(thongBao, truong, StatusCodes.Status409Conflict);
}

/// <summary>Bắt lỗi chung cho toàn bộ API, trả về JSON theo chuẩn ProblemDetails.</summary>
public class XuLyLoi : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception loi, CancellationToken ct)
    {
        if (loi is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } })
            loi = LoiNghiepVu.XungDot("Dữ liệu vừa nhập bị trùng với dữ liệu đã có.");

        if (loi is not LoiNghiepVu loiNghiepVu)
            return false; // lỗi ngoài dự kiến: để ASP.NET ghi log và trả về 500

        var chiTiet = new ProblemDetails { Status = loiNghiepVu.MaHttp, Title = loiNghiepVu.Message };
        if (loiNghiepVu.Truong != null)
            chiTiet.Extensions["errors"] = new Dictionary<string, string[]>
            {
                [loiNghiepVu.Truong] = [loiNghiepVu.Message]
            };

        http.Response.StatusCode = loiNghiepVu.MaHttp;
        await http.Response.WriteAsJsonAsync(chiTiet, options: null, contentType: "application/problem+json", ct);
        return true;
    }
}
