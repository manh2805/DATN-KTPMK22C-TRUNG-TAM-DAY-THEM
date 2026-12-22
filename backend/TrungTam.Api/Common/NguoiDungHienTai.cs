using System.Security.Claims;

namespace TrungTam.Api.Common;

/// <summary>Người đang gọi API và quyền của họ, đọc từ token đã được kiểm tra.</summary>
public class NguoiDungHienTai(IHttpContextAccessor http)
{
    /// <summary>Mỗi claim ghi một cặp vai trò và cơ sở, ví dụ "QLCS:2".</summary>
    public const string ClaimVaiTroCoSo = "vai_tro_co_so";

    private ClaimsPrincipal? User => http.HttpContext?.User;

    /// <summary>Null khi chạy ngoài một yêu cầu HTTP, ví dụ lúc tạo dữ liệu mẫu.</summary>
    public int? IdHoacNull => int.TryParse(User?.FindFirstValue("sub"), out var id) ? id : null;

    public int Id => IdHoacNull ?? throw LoiNghiepVu.KhongCoQuyen();

    public bool LaQuanLyTrungTam => User?.IsInRole(MaVaiTro.QuanLyTrungTam) ?? false;

    /// <summary>Các cơ sở mà người dùng giữ ít nhất một trong các vai trò đã cho.</summary>
    public List<int> CacCoSo(params string[] vaiTro) =>
        (User?.FindAll(ClaimVaiTroCoSo) ?? [])
            .Select(c => c.Value.Split(':'))
            .Where(c => vaiTro.Contains(c[0]))
            .Select(c => int.Parse(c[1]))
            .Distinct()
            .ToList();

    /// <summary>Báo lỗi 403 nếu người dùng không giữ vai trò nào trong số này ở cơ sở đó.</summary>
    public void KiemTraQuyen(int coSoId, params string[] vaiTro)
    {
        if (!CacCoSo(vaiTro).Contains(coSoId))
            throw LoiNghiepVu.KhongCoQuyen("Bạn không có quyền với dữ liệu của cơ sở này.");
    }
}
