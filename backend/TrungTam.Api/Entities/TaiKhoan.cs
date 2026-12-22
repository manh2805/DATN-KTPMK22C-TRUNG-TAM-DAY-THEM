using System.ComponentModel.DataAnnotations;

namespace TrungTam.Api.Entities;

/// <summary>Cơ sở của trung tâm.</summary>
public class CoSo
{
    public int Id { get; set; }
    [MaxLength(10)] public string MaCoSo { get; set; } = "";
    [MaxLength(100)] public string TenCoSo { get; set; } = "";
    [MaxLength(200)] public string? DiaChi { get; set; }
    [MaxLength(15)] public string? SoDienThoai { get; set; }
}

/// <summary>Nhân sự, mỗi người có một tài khoản đăng nhập.</summary>
public class NhanSu
{
    public int Id { get; set; }
    [MaxLength(100)] public string HoTen { get; set; } = "";
    [MaxLength(15)] public string? SoDienThoai { get; set; }
    [MaxLength(50)] public string TenDangNhap { get; set; } = "";

    /// <summary>Mật khẩu đã mã hóa một chiều bằng BCrypt.</summary>
    [MaxLength(100)] public string MatKhau { get; set; } = "";
    public bool PhaiDoiMatKhau { get; set; } = true;
    public TrangThaiTaiKhoan TrangThai { get; set; } = TrangThaiTaiKhoan.HoatDong;

    public List<NhanSuVaiTro> VaiTro { get; set; } = [];
    public List<PhanCong> PhanCong { get; set; } = [];
}

/// <summary>Danh mục 5 vai trò.</summary>
public class VaiTro
{
    public int Id { get; set; }
    [MaxLength(20)] public string MaVaiTro { get; set; } = "";
    [MaxLength(50)] public string TenVaiTro { get; set; } = "";
}

/// <summary>Vai trò của nhân sự tại một cơ sở. Một người có thể có nhiều dòng.</summary>
public class NhanSuVaiTro
{
    public int Id { get; set; }
    public int NhanSuId { get; set; }
    public NhanSu NhanSu { get; set; } = null!;
    public int VaiTroId { get; set; }
    public VaiTro VaiTro { get; set; } = null!;

    /// <summary>Để trống với quản lý trung tâm vì họ xem được mọi cơ sở.</summary>
    public int? CoSoId { get; set; }
    public CoSo? CoSo { get; set; }
}
