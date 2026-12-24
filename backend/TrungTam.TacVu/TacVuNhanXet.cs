using Hangfire;

namespace TrungTam.TacVu;

public record LopCanNhanXet(int LopHocId, string TenLop, string TenMon);

/// <summary>UC13: đầu tháng nhờ dịch vụ trợ lý AI viết nhận xét tháng trước cho từng lớp.</summary>
public class TacVuNhanXet(IHttpClientFactory httpClientFactory, IBackgroundJobClient hangDoi, ILogger<TacVuNhanXet> logger)
{
    /// <summary>
    /// Tìm các lớp chưa có nhận xét rồi đưa mỗi lớp vào hàng đợi thành một việc riêng.
    /// Một lớp bị lỗi thì chỉ lớp đó chạy lại, các lớp khác không bị ảnh hưởng.
    /// </summary>
    [AutomaticRetry(Attempts = 5)]
    public async Task ChiaViec()
    {
        var thangTruoc = DichVu.HomNay().AddMonths(-1);
        var api = httpClientFactory.CreateClient(DichVu.WebApi);
        var lop = await api.GetFromJsonAsync<List<LopCanNhanXet>>(
            $"/api/noi-bo/lop-can-nhan-xet?thang={thangTruoc.Month}&nam={thangTruoc.Year}") ?? [];
        foreach (var x in lop)
            hangDoi.Enqueue<TacVuNhanXet>(t => t.VietChoLop(x.LopHocId, thangTruoc.Month, thangTruoc.Year));
        logger.LogInformation("Tháng {Thang}/{Nam} có {SoLop} lớp cần viết nhận xét", thangTruoc.Month, thangTruoc.Year, lop.Count);
    }

    // Vẫn lỗi sau 3 lần thì thôi, ngày hôm sau ChiaViec tìm thấy lớp này chưa có nhận xét và đưa vào lại.
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = [60, 300, 900])]
    public async Task VietChoLop(int lopHocId, int thang, int nam)
    {
        var troLyAi = httpClientFactory.CreateClient(DichVu.TroLyAi);
        var phanHoi = await troLyAi.PostAsJsonAsync("/nhan-xet", new { lopHocId, thang, nam });
        phanHoi.EnsureSuccessStatusCode();
        logger.LogInformation("Đã viết nhận xét tháng {Thang}/{Nam} cho lớp {LopHocId}", thang, nam, lopHocId);
    }
}
