using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>
/// Chạy API thật với một CSDL riêng tên trung_tam_test. CSDL này bị xóa và tạo lại mỗi lần chạy kiểm thử.
/// </summary>
public class MayChuThu : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string MatKhau = "MatKhauThu1";
    public const string KhoaDichVu = "khoa-dich-vu-chi-dung-khi-kiem-thu-01";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public int CoSo1 { get; private set; }
    public int CoSo2 { get; private set; }
    public Dictionary<string, int> Mon { get; private set; } = [];
    public Dictionary<string, int> NhanSu { get; private set; } = [];

    protected virtual string TenCsdl => "trung_tam_test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var cauHinh = new ConfigurationBuilder().AddUserSecrets<Program>().AddEnvironmentVariables().Build();
        var ketNoi = new NpgsqlConnectionStringBuilder(cauHinh.GetConnectionString("TrungTam")) { Database = TenCsdl };
        builder.UseSetting("ConnectionStrings:TrungTam", ketNoi.ConnectionString);
        builder.UseSetting("Jwt:Khoa", "khoa-chi-dung-khi-kiem-thu-0123456789");
        builder.UseSetting("KhoaDichVu", KhoaDichVu);
    }

    public async Task InitializeAsync()
    {
        using var phamVi = Services.CreateScope();
        var db = phamVi.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        var coSo1 = new CoSo { MaCoSo = "CS1", TenCoSo = "Cơ sở 1" };
        var coSo2 = new CoSo { MaCoSo = "CS2", TenCoSo = "Cơ sở 2" };
        db.CoSo.AddRange(coSo1, coSo2);
        var vaiTro = await db.VaiTro.ToDictionaryAsync(x => x.MaVaiTro);
        var matKhau = BCrypt.Net.BCrypt.HashPassword(MatKhau, workFactor: 4);

        void ThemNguoi(string ten, params (string VaiTro, CoSo? CoSo)[] quyen) => db.NhanSu.Add(new NhanSu
        {
            HoTen = ten,
            TenDangNhap = ten,
            MatKhau = matKhau,
            PhaiDoiMatKhau = false,
            VaiTro = quyen.Select(q => new NhanSuVaiTro { VaiTro = vaiTro[q.VaiTro], CoSo = q.CoSo }).ToList()
        });

        ThemNguoi("quanly", (MaVaiTro.QuanLyTrungTam, null));
        ThemNguoi("qlcs1", (MaVaiTro.QuanLyCoSo, coSo1));
        ThemNguoi("qlcs2", (MaVaiTro.QuanLyCoSo, coSo2));
        ThemNguoi("quansinh1", (MaVaiTro.QuanSinh, coSo1));
        ThemNguoi("giaovien1", (MaVaiTro.GiaoVien, coSo1));
        ThemNguoi("giaovien2", (MaVaiTro.GiaoVien, coSo1));
        ThemNguoi("ketoan1", (MaVaiTro.KeToan, coSo1));
        ThemNguoi("gvqs1", (MaVaiTro.GiaoVien, coSo1), (MaVaiTro.QuanSinh, coSo1));
        await db.SaveChangesAsync();

        CoSo1 = coSo1.Id;
        CoSo2 = coSo2.Id;
        Mon = await db.MonHoc.ToDictionaryAsync(x => x.MaMon, x => x.Id);
        NhanSu = await db.NhanSu.ToDictionaryAsync(x => x.TenDangNhap, x => x.Id);
    }

    public new Task DisposeAsync() => Task.CompletedTask;

    /// <summary>Đăng nhập và trả về HttpClient đã gắn token.</summary>
    public async Task<HttpClient> DangNhap(string tenDangNhap, string matKhau = MatKhau)
    {
        var client = CreateClient();
        var phanHoi = await client.PostAsJsonAsync("/api/xac-thuc/dang-nhap", new { tenDangNhap, matKhau });
        var ketQua = await phanHoi.DocJson<KetQuaDangNhapDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ketQua.Token);
        return client;
    }

    public async Task<T> TruyVan<T>(Func<AppDbContext, Task<T>> truyVan)
    {
        using var phamVi = Services.CreateScope();
        return await truyVan(phamVi.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    // ----- Dữ liệu dùng chung cho các ca kiểm thử -----

    private int soThuTu;
    public int SoMoi() => Interlocked.Increment(ref soThuTu);

    public object HocSinhMau(string? hoTen = null, string? soDienThoai = null, string[]? mon = null, int? coSoId = null)
    {
        var so = SoMoi();
        return new
        {
            hoTen = hoTen ?? $"Học sinh {so}",
            khoi = 9,
            truong = "THCS Số 1",
            coSoId = coSoId ?? CoSo1,
            phuHuynh = new[] { new { hoTen = "Phụ huynh mẫu", soDienThoai = soDienThoai ?? $"09{so:D8}", quanHe = "Me" } },
            monHocIds = (mon ?? ["TOAN", "ANH"]).Select(m => Mon[m]).ToArray(),
            datCoc = new { soTien = 1_000_000, ngayNop = NgayGio.HomNay(), hinhThuc = "TienMat" }
        };
    }

    public object LopMau(DateOnly ngayKhaiGiang, int siSoToiDa = 30, string mon = "TOAN", string hinhThuc = "ChinhKhoa",
        string? tenLop = null, int thu = 2, string gioBatDau = "17:00", string gioKetThuc = "19:45", decimal? donGia = null,
        string? phong = null, decimal? diemDauVaoTu = null, decimal? diemDauVaoDen = null) => new
    {
        tenLop = tenLop ?? $"9T{SoMoi()}",
        coSoId = CoSo1,
        monHocId = Mon[mon],
        khoi = 9,
        namHoc = "2026-2027",
        hinhThuc,
        siSoToiDa,
        diemDauVaoTu,
        diemDauVaoDen,
        diemChuan = 7,
        diemQuaKscl = 6,
        donGia,
        ngayKhaiGiang,
        lichHoc = new[] { new { thu, gioBatDau, gioKetThuc, phong = phong ?? $"P{SoMoi()}" } }
    };

    public async Task<HocSinhChiTietDto> ThemHocSinh(HttpClient client, object? duLieu = null) =>
        await (await client.PostAsJsonAsync("/api/hoc-sinh", duLieu ?? HocSinhMau())).DocJson<HocSinhChiTietDto>();

    public async Task<LopHocChiTietDto> ThemLop(HttpClient client, object duLieu) =>
        await (await client.PostAsJsonAsync("/api/lop-hoc", duLieu)).DocJson<LopHocChiTietDto>();

    /// <summary>Thêm một học sinh đã có điểm Toán, trả về mã đăng ký môn Toán.</summary>
    public async Task<(HocSinhChiTietDto HocSinh, int DangKyToan)> ThemHocSinhDaThi(HttpClient client)
    {
        var hocSinh = await ThemHocSinh(client);
        var dangKy = hocSinh.MonDangKy.Single(x => x.MonHocId == Mon["TOAN"]).Id;
        (await client.PutAsJsonAsync("/api/phan-lop/diem-dau-vao", new[] { new { dangKyHocId = dangKy, diem = 7.5 } }))
            .EnsureSuccessStatusCode();
        return (hocSinh, dangKy);
    }

    /// <summary>Mở lớp khai giảng ngày đã cho, có giaovien1 phụ trách và một số học sinh vào học từ ngày khai giảng.</summary>
    public async Task<(int LopId, List<int> HocSinhIds)> TaoLopCoHocSinh(DateOnly khaiGiang, int soHocSinh, object? lop = null)
    {
        var quanLy = await DangNhap("qlcs1");
        var lopId = (await ThemLop(quanLy, lop ?? LopMau(khaiGiang, thu: 8, gioBatDau: "05:00", gioKetThuc: "05:30"))).Id;
        var ids = new List<int>();
        for (var i = 0; i < soHocSinh; i++)
        {
            var (hocSinh, dangKy) = await ThemHocSinhDaThi(quanLy);
            (await XepLop(quanLy, dangKy, lopId, khaiGiang)).EnsureSuccessStatusCode();
            ids.Add(hocSinh.Id);
        }
        await TruyVan(async db =>
        {
            db.PhanCong.Add(new PhanCong
            {
                LopHocId = lopId, NhanSuId = NhanSu["giaovien1"], NhiemVu = NhiemVu.GiaoVienChinh, TuNgay = khaiGiang
            });
            return await db.SaveChangesAsync();
        });
        return (lopId, ids);
    }

    /// <summary>Thêm một buổi ngoài lịch cho lớp, trả về mã buổi.</summary>
    public async Task<int> ThemBuoi(HttpClient client, int lopId, DateOnly ngay, string gio = "08:00") =>
        await (await client.PostAsJsonAsync($"/api/lop-hoc/{lopId}/buoi-hoc",
            new { ngay, gioBatDau = gio, gioKetThuc = gio[..2] + ":45", coKiemTra = true })).DocJson<int>();

    public Task<HttpResponseMessage> XepLop(HttpClient client, int dangKyHocId, int lopHocId, DateOnly? ngay = null) =>
        client.PostAsJsonAsync("/api/phan-lop", new { dangKyHocId, lopHocId, ngayBatDau = ngay ?? NgayGio.HomNay() });
}

public static class TienIch
{
    /// <summary>Phản hồi phải báo lỗi với đúng mã HTTP này.</summary>
    public static async Task PhaiLoi(this Task<HttpResponseMessage> phanHoi, System.Net.HttpStatusCode ma, string? trongThongBao = null)
    {
        var ketQua = await phanHoi;
        var noiDung = await ketQua.Content.ReadAsStringAsync();
        Assert.True(ma == ketQua.StatusCode, $"Cần {ma}, nhận {ketQua.StatusCode}: {noiDung}");
        if (trongThongBao != null)
            Assert.Contains(trongThongBao, JsonDocument.Parse(noiDung).RootElement.GetProperty("title").GetString());
    }

    public static async Task<T> DocJson<T>(this HttpResponseMessage phanHoi)
    {
        var noiDung = await phanHoi.Content.ReadAsStringAsync();
        Assert.True(phanHoi.IsSuccessStatusCode, $"{(int)phanHoi.StatusCode}: {noiDung}");
        return JsonSerializer.Deserialize<T>(noiDung, MayChuThu.Json)!;
    }

    public static Task<T> Doc<T>(this HttpClient client, string url) => client.GetFromJsonAsync<T>(url, MayChuThu.Json)!;

    /// <summary>Tên các ô bị báo lỗi trong phản hồi.</summary>
    public static async Task<List<string>> CacOLoi(this HttpResponseMessage phanHoi)
    {
        var json = await phanHoi.Content.ReadFromJsonAsync<JsonElement>();
        return json.TryGetProperty("errors", out var loi) ? loi.EnumerateObject().Select(x => x.Name).ToList() : [];
    }
}

[CollectionDefinition("api")]
public class NhomApi : ICollectionFixture<MayChuThu>;

/// <summary>CSDL riêng cho kiểm thử lương, vì mỗi ca tạo thêm một cơ sở. Hai nhóm chạy song song.</summary>
public class MayChuThuLuong : MayChuThu
{
    protected override string TenCsdl => "trung_tam_test_luong";
}

[CollectionDefinition("luong")]
public class NhomLuong : ICollectionFixture<MayChuThuLuong>;
