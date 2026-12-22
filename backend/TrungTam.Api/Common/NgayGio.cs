namespace TrungTam.Api.Common;

public static class NgayGio
{
    private static readonly TimeZoneInfo MuiGioVietNam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    /// <summary>Ngày hôm nay theo giờ Việt Nam, kể cả khi máy chủ đặt múi giờ khác.</summary>
    public static DateOnly HomNay() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, MuiGioVietNam));
}
