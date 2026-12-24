namespace TrungTam.TacVu;

/// <summary>Hai dịch vụ mà các tác vụ gọi tới. Tác vụ không nối thẳng tới CSDL.</summary>
public static class DichVu
{
    public const string WebApi = "WebApi";
    public const string TroLyAi = "TroLyAi";

    /// <summary>Tìm theo mã của Linux trước, máy Windows cũ dùng tên khác.</summary>
    public static readonly TimeZoneInfo GioVietNam =
        TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Ho_Chi_Minh", out var gio) ? gio
        : TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

    public static DateTime HomNay() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, GioVietNam).Date;
}
