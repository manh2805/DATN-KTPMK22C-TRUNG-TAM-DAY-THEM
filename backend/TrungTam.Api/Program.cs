using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Cơ sở dữ liệu PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("TrungTam"))
    .UseSnakeCaseNamingConvention());

// 2. Các service nghiệp vụ, mỗi yêu cầu HTTP dùng một bản riêng
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<NguoiDungHienTai>();
builder.Services.AddScoped<XacThucService>();
builder.Services.AddScoped<TaiKhoanService>();
builder.Services.AddScoped<HocSinhService>();
builder.Services.AddScoped<PhanLopService>();
builder.Services.AddScoped<PhanCongService>();
builder.Services.AddScoped<LopHocService>();
builder.Services.AddScoped<QuyenLopService>();
builder.Services.AddScoped<DanhSachLopService>();
builder.Services.AddScoped<BuoiHocService>();
builder.Services.AddScoped<DiemDanhService>();
builder.Services.AddScoped<KsclService>();
builder.Services.AddScoped<SoHocTapService>();
builder.Services.AddScoped<GiamHocPhiService>();
builder.Services.AddScoped<PhieuHocPhiService>();
builder.Services.AddScoped<ThuHocPhiService>();
builder.Services.AddScoped<ChamCongService>();
builder.Services.AddScoped<LuongService>();
builder.Services.AddScoped<RaSoatService>();
builder.Services.AddScoped<BaoCaoService>();
builder.Services.AddScoped<TroLyAiService>();

// 3. Controller, JSON và thông báo lỗi
builder.Services.AddControllers(options =>
    {
        // Tên ô bị lỗi trả về dạng hoTen thay vì HoTen, khớp với tên trường trong JSON.
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
        ThongBaoLoi.DungTiengViet(options.ModelBindingMessageProvider);
    })
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)))
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = ThongBaoLoi.TaoPhanHoi);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<XuLyLoi>();

// 4. Đăng nhập bằng JWT và cho phép giao diện web gọi API
builder.Services.ThemXacThucJwt(builder.Configuration);
builder.Services.AddCors(options => options.AddDefaultPolicy(chinhSach => chinhSach
    .WithOrigins(builder.Configuration.GetSection("DiaChiWeb").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));

// 5. Trang Swagger để xem và gọi thử API
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "API quản lý trung tâm dạy thêm", Version = "v1" });
    options.IncludeXmlComments(Assembly.GetExecutingAssembly());
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Dán token nhận được khi đăng nhập."
    });
    options.AddSecurityRequirement(taiLieu => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", taiLieu)] = []
    });
});

var app = builder.Build();

// Chạy "dotnet run -- --tao-bang" để tạo bảng hoặc cập nhật bảng theo migration mới rồi thoát.
if (args.Contains("--tao-bang"))
{
    using var phamVi = app.Services.CreateScope();
    await phamVi.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    return;
}

// Chạy "dotnet run -- --du-lieu-mau" để tạo bảng và dữ liệu giả rồi thoát.
if (args.Contains("--du-lieu-mau"))
{
    await DuLieuMau.Tao(app.Services, app.Configuration);
    return;
}

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.UseAuthentication(); // bạn là ai
app.UseAuthorization();  // bạn được làm gì
app.MapControllers();
app.Run();

// Để dự án kiểm thử gọi được lớp Program.
public partial class Program;
