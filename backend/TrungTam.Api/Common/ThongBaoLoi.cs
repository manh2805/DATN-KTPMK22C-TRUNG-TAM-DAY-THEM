using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace TrungTam.Api.Common;

public static class ThongBaoLoi
{
    /// <summary>Đổi các câu báo lỗi tiếng Anh có sẵn của ASP.NET sang tiếng Việt.</summary>
    public static void DungTiengViet(DefaultModelBindingMessageProvider thongBao)
    {
        thongBao.SetAttemptedValueIsInvalidAccessor((giaTri, _) => $"Giá trị '{giaTri}' không hợp lệ.");
        thongBao.SetNonPropertyAttemptedValueIsInvalidAccessor(giaTri => $"Giá trị '{giaTri}' không hợp lệ.");
        thongBao.SetValueMustNotBeNullAccessor(_ => "Chưa nhập giá trị.");
        thongBao.SetMissingRequestBodyRequiredValueAccessor(() => "Chưa gửi dữ liệu.");
    }

    /// <summary>
    /// Phản hồi 400 khi dữ liệu gửi lên sai kiểu hoặc vi phạm [Required], [Range]...
    /// Lỗi đọc JSON của ASP.NET viết bằng tiếng Anh nên đổi thành câu tiếng Việt chung.
    /// </summary>
    public static IActionResult TaoPhanHoi(ActionContext context)
    {
        var loi = context.ModelState
            .Where(x => x.Value!.Errors.Count > 0 && x.Key != "dto" && x.Key != "danhSach")
            .ToDictionary(
                x => x.Key.StartsWith("$.") ? x.Key[2..] : x.Key,
                x => x.Value!.Errors
                    .Select(e => x.Key.StartsWith('$') ? "Giá trị không hợp lệ." : e.ErrorMessage).ToArray());
        return new BadRequestObjectResult(new ValidationProblemDetails(loi)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Dữ liệu nhập chưa hợp lệ."
        });
    }
}
