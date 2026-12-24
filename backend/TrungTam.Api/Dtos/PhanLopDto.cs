using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

/// <summary>Bộ lọc của màn hình phân lớp: cơ sở, khối, môn.</summary>
public class LocPhanLopDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn cơ sở.")]
    public int CoSoId { get; set; }

    [Range(1, 12, ErrorMessage = "Chưa chọn khối.")]
    public short Khoi { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn môn.")]
    public int MonHocId { get; set; }
}

public class NhapDiemDto
{
    public int DangKyHocId { get; set; }

    [Range(0, 10, ErrorMessage = "Điểm phải từ 0 đến 10.")]
    public decimal? Diem { get; set; }
}

public class XepLopDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn học sinh.")]
    public int DangKyHocId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn lớp.")]
    public int LopHocId { get; set; }

    public DateOnly NgayBatDau { get; set; }
}

public class ChuyenLopDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn lớp.")]
    public int LopHocId { get; set; }

    /// <summary>Ngày đầu tiên học ở lớp mới. Lớp cũ kết thúc vào hôm trước.</summary>
    public DateOnly NgayChuyen { get; set; }
}

/// <summary>DiemXepLop là điểm của môn; riêng môn Lý chưa có điểm thì lấy điểm Toán.</summary>
public record HocSinhChoLopDto(int DangKyHocId, int HocSinhId, string MaHs, string HoTen, string? Truong,
    TrangThaiHocSinh TrangThai, decimal? DiemDauVao, decimal? DiemXepLop);

public record LopConChoDto(int Id, string MaLop, string TenLop, HinhThucLop HinhThuc, int SiSo, int SiSoToiDa,
    decimal? DiemDauVaoTu, decimal? DiemDauVaoDen, DateOnly NgayKhaiGiang, bool DaHocHon2Tuan, List<LichHocDto> LichHoc)
{
    public int ConTrong => SiSoToiDa - SiSo;
}

/// <summary>
/// NguoiXacNhanDat để trống là chưa đạt, có tên là quản lý cơ sở xếp vào lớp được.
/// LopHocDuoi là lớp học đuổi em đang học, để trống là chưa xếp.
/// </summary>
public record HocDuoiDto(int XepLopId, int HocSinhId, string MaHs, string HoTen, int LopHocId, string TenLop,
    DateOnly NgayBatDau, string? NguoiXacNhanDat, string? LopHocDuoi, int DangKyHocId);

/// <summary>Loai cho biết học sinh vào lớp ngay (HocChinh) hay phải học đuổi trước (HocDuoi).</summary>
public record KetQuaXepLopDto(int XepLopId, LoaiXepLop Loai, string ThongBao);
