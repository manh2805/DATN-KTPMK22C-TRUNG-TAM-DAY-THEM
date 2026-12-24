using Hangfire;
using TrungTam.TacVu;

// Dịch vụ tác vụ định kỳ: đến giờ thì gọi Web API và dịch vụ trợ lý AI.
var builder = WebApplication.CreateBuilder(args);

var khoaDichVu = builder.Configuration["KhoaDichVu"];
if (string.IsNullOrEmpty(khoaDichVu))
    throw new InvalidOperationException("Chưa đặt KhoaDichVu, xem README.");

// 1. Địa chỉ và khóa của hai dịch vụ cần gọi
void ThemDichVu(string ten, string diaChi, TimeSpan thoiGianCho) => builder.Services.AddHttpClient(ten, client =>
{
    client.BaseAddress = new Uri(builder.Configuration[diaChi] ?? throw new InvalidOperationException($"Chưa đặt {diaChi}."));
    client.DefaultRequestHeaders.Add("X-Khoa-Dich-Vu", khoaDichVu);
    client.Timeout = thoiGianCho;
});
ThemDichVu(DichVu.WebApi, "DiaChiApi", TimeSpan.FromMinutes(2));
ThemDichVu(DichVu.TroLyAi, "DiaChiTroLyAi", TimeSpan.FromMinutes(5));

// 2. Hangfire lưu hàng đợi trong bộ nhớ. Tắt dịch vụ thì mất hàng đợi, nhưng lịch được đăng ký lại lúc khởi động
//    và các việc đều tự tìm chỗ còn thiếu nên lần chạy sau làm bù được.
builder.Services.AddHangfire(cauHinh => cauHinh.UseInMemoryStorage());
// Chỉ chạy một việc một lúc để không vượt giới hạn số lần gọi mỗi phút của nhà cung cấp mô hình.
builder.Services.AddHangfireServer(options => options.WorkerCount = 1);

var app = builder.Build();

// 3. Trang xem các việc đã chạy, mặc định Hangfire chỉ cho mở từ chính máy đang chạy
app.UseHangfireDashboard("/hangfire");
app.MapGet("/suc-khoe", () => new { trangThai = "Đang chạy" });

// 4. Lịch chạy, giờ Việt Nam. Đổi giờ trong appsettings.json, thứ tự là phút, giờ, ngày, tháng, thứ.
var lich = app.Services.GetRequiredService<IRecurringJobManager>();
var gioVietNam = new RecurringJobOptions { TimeZone = DichVu.GioVietNam };
lich.AddOrUpdate<TacVuRaSoat>("ra-soat", x => x.Chay(), builder.Configuration["Lich:RaSoat"], gioVietNam);
lich.AddOrUpdate<TacVuNhanXet>("nhan-xet-thang", x => x.ChiaViec(), builder.Configuration["Lich:NhanXet"], gioVietNam);

// Rà soát một lần ngay khi khởi động, phòng khi máy tắt đúng giờ hẹn.
app.Services.GetRequiredService<IBackgroundJobClient>().Enqueue<TacVuRaSoat>(x => x.Chay());

app.Run();
