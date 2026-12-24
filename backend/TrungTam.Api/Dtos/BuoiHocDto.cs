using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

/// <summary>Tháng cần xem, nhận từ query string.</summary>
public class ThangDto
{
    [Range(1, 12, ErrorMessage = "Tháng phải từ 1 đến 12.")]
    public short Thang { get; set; }

    [Range(2020, 2100, ErrorMessage = "Năm không hợp lệ.")]
    public short Nam { get; set; }
}

public class TaoBuoiTheoLichDto : ThangDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn cơ sở.")]
    public int CoSoId { get; set; }
}

public class BuoiHocSuaDto
{
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }

    [StringLength(10, ErrorMessage = "Tên phòng dài tối đa 10 ký tự.")]
    public string? Phong { get; set; }

    /// <summary>Buổi có bài kiểm tra hay không.</summary>
    public bool CoKiemTra { get; set; } = true;
}

public class BuoiHocThemDto : BuoiHocSuaDto
{
    public DateOnly Ngay { get; set; }
}

/// <summary>ThieuKetQua là buổi có kiểm tra, đã điểm danh nhưng còn em chưa có điểm.</summary>
public record BuoiHocDto(int Id, int LopHocId, string TenLop, string TenMon, DateOnly Ngay, TimeOnly GioBatDau,
    TimeOnly GioKetThuc, string? Phong, bool CoKiemTra, TrangThaiBuoi TrangThai, int SoCoMat, int SoNghi, bool ThieuKetQua);

public class DiemDanhNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Thiếu học sinh.")]
    public int HocSinhId { get; set; }
    public TrangThaiDiemDanh TrangThai { get; set; }

    /// <summary>Nghỉ mà để trống là chưa xin phép.</summary>
    [StringLength(200, ErrorMessage = "Lý do dài tối đa 200 ký tự.")]
    public string? LyDoNghi { get; set; }

    /// <summary>Bắt buộc khi trạng thái là HocBu.</summary>
    public DateOnly? NgayHocBu { get; set; }
    public int? NguoiDayBuId { get; set; }
}

public record LienHeDto(string HoTen, string SoDienThoai, QuanHe QuanHe);

/// <summary>TrangThai để trống là chưa điểm danh.</summary>
public record DiemDanhDto(int HocSinhId, string MaHs, string HoTen, TrangThaiDiemDanh? TrangThai, string? LyDoNghi,
    DateOnly? NgayHocBu, int? NguoiDayBuId, string? NguoiDayBu, List<LienHeDto> PhuHuynh);

public record BangDiemDanhDto(BuoiHocDto Buoi, bool DuocSua, List<DiemDanhDto> HocSinh);

public class KetQuaNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Thiếu học sinh.")]
    public int HocSinhId { get; set; }

    [Range(0, 10, ErrorMessage = "Điểm phải từ 0 đến 10.")]
    public decimal? DiemKiemTra { get; set; }

    /// <summary>Không kiểm tra thì buổi này không tính vào điểm trung bình.</summary>
    public bool KhongKiemTra { get; set; }
    public YThuc? YThuc { get; set; }
    public GioVe? GioVe { get; set; }

    [StringLength(100, ErrorMessage = "Tên người trao đổi dài tối đa 100 ký tự.")]
    public string? NguoiTraoDoi { get; set; }

    [StringLength(300, ErrorMessage = "Ghi chú dài tối đa 300 ký tự.")]
    public string? GhiChu { get; set; }

    /// <summary>Các lỗi chọn trong danh mục. Lỗi điểm kiểm tra quá thấp do hệ thống tự ghi.</summary>
    public List<int> LoaiLoiIds { get; set; } = [];
}

/// <summary>
/// CanGoiPhuHuynh: buổi này có lỗi đặc biệt. BaoQuanLy: trong tháng đã có từ 2 buổi mắc lỗi đặc biệt.
/// </summary>
public record KetQuaDto(int HocSinhId, string MaHs, string HoTen, TrangThaiDiemDanh DiemDanh, decimal? DiemKiemTra,
    bool KhongKiemTra, YThuc? YThuc, GioVe? GioVe, string? NguoiTraoDoi, string? GhiChu, List<int> LoaiLoiIds,
    bool DuoiDiemChuan, bool CanGoiPhuHuynh, bool BaoQuanLy, decimal? DiemTrungBinhThang);

public record BangKetQuaDto(BuoiHocDto Buoi, bool DuocSua, decimal DiemChuan, List<KetQuaDto> HocSinh);
