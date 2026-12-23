using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

public class PhuHuynhNhapDto
{
    /// <summary>Có giá trị khi sửa một phụ huynh đã lưu, để trống khi thêm mới.</summary>
    public int? Id { get; set; }

    [Required(ErrorMessage = "Chưa nhập họ tên phụ huynh.")]
    [StringLength(100, ErrorMessage = "Họ tên dài tối đa 100 ký tự.")]
    public string HoTen { get; set; } = "";

    [Required(ErrorMessage = "Chưa nhập số điện thoại phụ huynh.")]
    [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và có 10 hoặc 11 số.")]
    public string SoDienThoai { get; set; } = "";

    public QuanHe QuanHe { get; set; }
}

public class DatCocNhapDto
{
    [Range(1, 100_000_000, ErrorMessage = "Số tiền cọc phải lớn hơn 0.")]
    public decimal SoTien { get; set; }
    public DateOnly NgayNop { get; set; }
    public HinhThucNop HinhThuc { get; set; }
}

public class HocSinhSuaDto
{
    [Required(ErrorMessage = "Chưa nhập họ tên học sinh.")]
    [StringLength(100, ErrorMessage = "Họ tên dài tối đa 100 ký tự.")]
    public string HoTen { get; set; } = "";

    [StringLength(100, ErrorMessage = "Tên trường dài tối đa 100 ký tự.")]
    public string? Truong { get; set; }

    [Range(1, 12, ErrorMessage = "Khối phải từ 1 đến 12.")]
    public short Khoi { get; set; }

    [StringLength(200, ErrorMessage = "Địa chỉ dài tối đa 200 ký tự.")]
    public string? DiaChi { get; set; }

    [StringLength(300, ErrorMessage = "Ghi chú dài tối đa 300 ký tự.")]
    public string? GhiChu { get; set; }

    [Required(ErrorMessage = "Nhập ít nhất một phụ huynh.")]
    [MinLength(1, ErrorMessage = "Nhập ít nhất một phụ huynh.")]
    public List<PhuHuynhNhapDto> PhuHuynh { get; set; } = [];
}

public class HocSinhTaoDto : HocSinhSuaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn cơ sở.")]
    public int CoSoId { get; set; }

    /// <summary>Để trống là hôm nay.</summary>
    public DateOnly? NgayDangKy { get; set; }

    [Required(ErrorMessage = "Chọn ít nhất một môn.")]
    [MinLength(1, ErrorMessage = "Chọn ít nhất một môn.")]
    public List<int> MonHocIds { get; set; } = [];

    /// <summary>Học lớp phân hóa thì được đăng ký một môn và không bắt buộc có Toán.</summary>
    public bool HocPhanHoa { get; set; }

    /// <summary>Để trống nếu phụ huynh chưa đặt cọc.</summary>
    public DatCocNhapDto? DatCoc { get; set; }

    /// <summary>Đã xem cảnh báo trùng hồ sơ và vẫn muốn lưu.</summary>
    public bool XacNhanTrung { get; set; }
}

public class DoiTrangThaiDto
{
    public TrangThaiHocSinh TrangThai { get; set; }
    public DateOnly NgayApDung { get; set; }

    [Required(ErrorMessage = "Chưa nhập lý do.")]
    [StringLength(300, ErrorMessage = "Lý do dài tối đa 300 ký tự.")]
    public string LyDo { get; set; } = "";

    /// <summary>Chỉ dùng khi chuyển cơ sở.</summary>
    public int? CoSoMoiId { get; set; }
}

public class ThemMonDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn môn.")]
    public int MonHocId { get; set; }
}

public record HocSinhDongDto(int Id, string MaHs, string HoTen, short Khoi, string? Truong, int CoSoId, string TenCoSo,
    TrangThaiHocSinh TrangThai, bool DaDatCoc, List<string> MonHoc);

public record PhuHuynhDto(int Id, string HoTen, string SoDienThoai, QuanHe QuanHe);

public record LopDangHocDto(int XepLopId, int LopHocId, string TenLop, HinhThucLop HinhThuc, LoaiXepLop Loai,
    DateOnly NgayBatDau, DateOnly? NgayKetThuc);

public record DangKyHocDto(int Id, int MonHocId, string TenMon, DateOnly NgayDangKy, decimal? DiemDauVao,
    TrangThaiDangKy TrangThai, List<LopDangHocDto> Lop);

public record DatCocDto(int Id, decimal SoTien, DateOnly NgayNop, HinhThucNop HinhThuc, string NguoiThu,
    DateOnly? NgayTra, decimal? SoTienTra);

public record LichSuTrangThaiDto(TrangThaiHocSinh TrangThai, string TenCoSo, DateOnly NgayApDung, string? LyDo,
    string NguoiCapNhat);

public record HocSinhChiTietDto(int Id, string MaHs, string HoTen, short Khoi, string? Truong, string? DiaChi,
    int CoSoId, string TenCoSo, DateOnly NgayDangKy, TrangThaiHocSinh TrangThai, string? GhiChu,
    List<PhuHuynhDto> PhuHuynh, List<DangKyHocDto> MonDangKy, List<DatCocDto> DatCoc,
    List<LichSuTrangThaiDto> LichSu);

/// <summary>TienCocChoQuyetToan là tiền cọc kế toán cần quyết toán, chỉ có giá trị khi học sinh nghỉ hẳn.</summary>
public record KetQuaDoiTrangThaiDto(TrangThaiHocSinh TrangThai, decimal? TienCocChoQuyetToan);
