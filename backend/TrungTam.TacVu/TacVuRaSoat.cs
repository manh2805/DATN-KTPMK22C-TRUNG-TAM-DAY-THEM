using Hangfire;

namespace TrungTam.TacVu;

/// <summary>UC12: hằng ngày gọi Web API rà soát dữ liệu nhập thiếu của mọi cơ sở.</summary>
public class TacVuRaSoat(IHttpClientFactory httpClientFactory, ILogger<TacVuRaSoat> logger)
{
    // Hai lần chạy không được chồng lên nhau. Lỗi thì Hangfire tự chạy lại, tối đa 5 lần, mỗi lần chờ lâu hơn.
    [DisableConcurrentExecution(timeoutInSeconds: 60)]
    [AutomaticRetry(Attempts = 5)]
    public async Task Chay()
    {
        var api = httpClientFactory.CreateClient(DichVu.WebApi);
        var phanHoi = await api.PostAsync("/api/noi-bo/ra-soat", null);
        phanHoi.EnsureSuccessStatusCode();
        logger.LogInformation("Rà soát xong: {KetQua}", await phanHoi.Content.ReadAsStringAsync());
    }
}
