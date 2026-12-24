namespace TrungTam.Api.Common;

public static class NgayGio
{
    private static readonly TimeZoneInfo MuiGioVietNam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    /// <summary>Ngày hôm nay theo giờ Việt Nam, kể cả khi máy chủ đặt múi giờ khác.</summary>
    public static DateOnly HomNay() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, MuiGioVietNam));

    public static DateOnly DauThang(int nam, int thang) => new(nam, thang, 1);

    public static DateOnly CuoiThang(int nam, int thang) => DauThang(nam, thang).AddMonths(1).AddDays(-1);
}
