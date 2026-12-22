using System.ComponentModel.DataAnnotations;

namespace TrungTam.Api.Dtos;

public class DangNhapDto
{
    [Required(ErrorMessage = "Chưa nhập tên đăng nhập.")]
    public string TenDangNhap { get; set; } = "";

    [Required(ErrorMessage = "Chưa nhập mật khẩu.")]
    public string MatKhau { get; set; } = "";
}

public class DoiMatKhauDto
{
    [Required(ErrorMessage = "Chưa nhập mật khẩu hiện tại.")]
    public string MatKhauCu { get; set; } = "";

    [Required(ErrorMessage = "Chưa nhập mật khẩu mới.")]
    [StringLength(50, MinimumLength = 8, ErrorMessage = "Mật khẩu mới phải từ 8 đến 50 ký tự.")]
    public string MatKhauMoi { get; set; } = "";
}

public record VaiTroCoSoDto(string MaVaiTro, string TenVaiTro, int? CoSoId, string? TenCoSo);

public record NguoiDungDto(int Id, string HoTen, string TenDangNhap, bool PhaiDoiMatKhau, List<VaiTroCoSoDto> VaiTro);

public record KetQuaDangNhapDto(string Token, DateTime HetHan, NguoiDungDto NguoiDung);
