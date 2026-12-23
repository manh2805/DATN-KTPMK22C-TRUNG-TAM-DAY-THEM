using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

public class LichHocNhapDto
{
    [Range(2, 8, ErrorMessage = "Thứ phải từ 2 đến 8 (8 là Chủ nhật).")]
    public short Thu { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }

    [StringLength(10, ErrorMessage = "Tên phòng dài tối đa 10 ký tự.")]
    public string? Phong { get; set; }
}

public class LopHocSuaDto
{
    [Required(ErrorMessage = "Chưa nhập tên lớp.")]
    [RegularExpression("^[A-Za-z0-9 .]{1,12}$", ErrorMessage = "Tên lớp chỉ gồm chữ không dấu và số, tối đa 12 ký tự, ví dụ 9A3.")]
    public string TenLop { get; set; } = "";

    [Range(1, 200, ErrorMessage = "Số học sinh tối đa phải từ 1 đến 200.")]
    public short SiSoToiDa { get; set; }

    /// <summary>Khoảng điểm thi đầu vào của lớp, để gợi ý khi phân lớp. Có thể để trống.</summary>
    [Range(0, 10, ErrorMessage = "Điểm đầu vào phải từ 0 đến 10.")]
    public decimal? DiemDauVaoTu { get; set; }

    [Range(0, 10, ErrorMessage = "Điểm đầu vào phải từ 0 đến 10.")]
    public decimal? DiemDauVaoDen { get; set; }

    [Range(0, 10, ErrorMessage = "Điểm chuẩn phải từ 0 đến 10.")]
    public decimal DiemChuan { get; set; }

    [Range(0, 10, ErrorMessage = "Điểm qua khảo sát phải từ 0 đến 10.")]
    public decimal DiemQuaKscl { get; set; }

    /// <summary>Học phí một buổi. Để trống thì lấy theo bảng giá.</summary>
    [Range(0, 10_000_000, ErrorMessage = "Đơn giá không hợp lệ.")]
    public decimal? DonGia { get; set; }

    public DateOnly NgayKhaiGiang { get; set; }

    [Required(ErrorMessage = "Nhập ít nhất một buổi trong lịch học.")]
    [MinLength(1, ErrorMessage = "Nhập ít nhất một buổi trong lịch học.")]
    public List<LichHocNhapDto> LichHoc { get; set; } = [];
}

public class LopHocTaoDto : LopHocSuaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn cơ sở.")]
    public int CoSoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn môn.")]
    public int MonHocId { get; set; }

    [Range(1, 12, ErrorMessage = "Khối phải từ 1 đến 12.")]
    public short Khoi { get; set; }

    [Required(ErrorMessage = "Chưa nhập năm học.")]
    [RegularExpression(@"^20\d{2}-20\d{2}$", ErrorMessage = "Năm học ghi dạng 2026-2027.")]
    public string NamHoc { get; set; } = "";

    public HinhThucLop HinhThuc { get; set; }
}

public class PhanCongNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn nhân sự.")]
    public int NhanSuId { get; set; }
    public NhiemVu NhiemVu { get; set; }
    public DateOnly TuNgay { get; set; }

    /// <summary>Bắt buộc với giáo viên dạy thay.</summary>
    public DateOnly? DenNgay { get; set; }
}

public record LichHocDto(short Thu, TimeOnly GioBatDau, TimeOnly GioKetThuc, string? Phong);

public record PhanCongDto(int Id, int NhanSuId, string HoTen, NhiemVu NhiemVu, DateOnly TuNgay, DateOnly? DenNgay);

public record LopHocDongDto(int Id, string MaLop, string TenLop, short Khoi, int MonHocId, string TenMon, int CoSoId,
    string TenCoSo, string NamHoc, HinhThucLop HinhThuc, int SiSo, int SiSoToiDa, TrangThaiLop TrangThai,
    List<string> GiaoVien, List<string> QuanSinh);

public record LopHocChiTietDto(int Id, string MaLop, string TenLop, short Khoi, int MonHocId, string TenMon, int CoSoId,
    string TenCoSo, string NamHoc, HinhThucLop HinhThuc, int SiSo, int SiSoToiDa, decimal? DiemDauVaoTu,
    decimal? DiemDauVaoDen, decimal DiemChuan, decimal DiemQuaKscl, decimal? DonGia, DateOnly NgayKhaiGiang, TrangThaiLop TrangThai,
    List<LichHocDto> LichHoc, List<PhanCongDto> PhanCong);

/// <summary>DaXacNhanDat chỉ có nghĩa với học sinh đang học đuổi.</summary>
public record HocSinhTrongLopDto(int XepLopId, int HocSinhId, string MaHs, string HoTen, string? Truong,
    TrangThaiHocSinh TrangThai, LoaiXepLop Loai, DateOnly NgayBatDau, bool DaXacNhanDat);

public record NhanSuDto(int Id, string HoTen);
