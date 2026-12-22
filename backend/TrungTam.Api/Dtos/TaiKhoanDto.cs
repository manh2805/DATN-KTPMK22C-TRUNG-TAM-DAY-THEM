using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

public class GanVaiTroDto
{
    [Required(ErrorMessage = "Chưa chọn vai trò.")]
    public string MaVaiTro { get; set; } = "";

    /// <summary>Bắt buộc với mọi vai trò, trừ quản lý trung tâm.</summary>
    public int? CoSoId { get; set; }
}

public class TaiKhoanSuaDto
{
    [Required(ErrorMessage = "Chưa nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên dài tối đa 100 ký tự.")]
    public string HoTen { get; set; } = "";

    [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và có 10 hoặc 11 số.")]
    public string? SoDienThoai { get; set; }

    [Required(ErrorMessage = "Chọn ít nhất một vai trò.")]
    [MinLength(1, ErrorMessage = "Chọn ít nhất một vai trò.")]
    public List<GanVaiTroDto> VaiTro { get; set; } = [];
}

public class TaiKhoanTaoDto : TaiKhoanSuaDto
{
    [Required(ErrorMessage = "Chưa nhập tên đăng nhập.")]
    [RegularExpression(@"^[A-Za-z0-9._]{4,50}$",
        ErrorMessage = "Tên đăng nhập từ 4 đến 50 ký tự, chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới.")]
    public string TenDangNhap { get; set; } = "";
}

public record TaiKhoanDto(int Id, string HoTen, string? SoDienThoai, string TenDangNhap,
    TrangThaiTaiKhoan TrangThai, bool PhaiDoiMatKhau, List<VaiTroCoSoDto> VaiTro);

/// <summary>Mật khẩu tạm chỉ hiện một lần, người dùng phải đổi khi đăng nhập lần đầu.</summary>
public record MatKhauTamDto(int Id, string TenDangNhap, string MatKhauTam);
