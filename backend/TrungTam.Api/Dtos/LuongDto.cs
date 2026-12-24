using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

// ----- Kỳ lương -----

public class KyLuongNhapDto : ThangDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn cơ sở.")]
    public int CoSoId { get; set; }
}

public class MoLaiKyLuongDto : KyLuongNhapDto
{
    [Required(ErrorMessage = "Chưa nhập lý do.")]
    [StringLength(200, ErrorMessage = "Lý do dài tối đa 200 ký tự.")]
    public string LyDo { get; set; } = "";
}

/// <summary>SoCongPhatSinh là số buổi công có thêm sau khi đã duyệt, ví dụ học bù nhập muộn, nên chưa nằm trong kỳ.</summary>
public record KyLuongDto(int CoSoId, string TenCoSo, short Thang, short Nam, TrangThaiKyLuong TrangThai, string? NguoiDuyet,
    DateTime? NgayDuyet, string? NguoiChot, DateTime? NgayChot, string? LyDoMoLai, int SoCongPhatSinh);

// ----- Chấm công -----

public class BaoSaiCongDto
{
    [Required(ErrorMessage = "Chưa ghi chỗ sai.")]
    [StringLength(200, ErrorMessage = "Nội dung dài tối đa 200 ký tự.")]
    public string NoiDung { get; set; } = "";
}

public class ChamCongSuaDto
{
    public bool DuocTinh { get; set; }

    [Required(ErrorMessage = "Chưa nhập lý do.")]
    [StringLength(200, ErrorMessage = "Lý do dài tối đa 200 ký tự.")]
    public string GhiChu { get; set; } = "";
}

public class ChamCongThemDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn buổi học.")]
    public int BuoiHocId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn người làm.")]
    public int NhanSuId { get; set; }

    /// <summary>DayThay hoặc QuanSinh. Dạy bù lấy từ điểm danh nên không thêm tay.</summary>
    public LoaiCong Loai { get; set; }

    [Required(ErrorMessage = "Chưa nhập lý do.")]
    [StringLength(200, ErrorMessage = "Lý do dài tối đa 200 ký tự.")]
    public string GhiChu { get; set; } = "";
}

public record ChamCongDto(int Id, int NhanSuId, string HoTen, int BuoiHocId, int LopHocId, string TenLop, string TenMon, string TenCoSo,
    LoaiCong Loai, DateOnly Ngay, DateOnly NgayBuoiHoc, TimeOnly GioBatDau, TimeOnly GioKetThuc, bool DuocTinh, string? BaoSai,
    bool ChoXuLy, string? GhiChu, string? NguoiSua);

/// <summary>SoBuoiChuaDiemDanh là các buổi trong tháng chưa điểm danh nên chưa có công.</summary>
public record BangCongDto(KyLuongDto Ky, int SoBuoiChuaDiemDanh, List<ChamCongDto> Cong);

/// <summary>Công và lương của chính người đang đăng nhập ở một cơ sở. Luong chỉ có khi kỳ đã chốt.</summary>
public record CongCuaToiDto(KyLuongDto Ky, List<ChamCongDto> Cong, BangLuongDto? Luong);

// ----- Mức lương -----

public class MucLuongNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn nhân sự.")]
    public int NhanSuId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn lớp.")]
    public int LopHocId { get; set; }
    public LoaiCong Loai { get; set; }

    [Range(0, 10_000_000, ErrorMessage = "Mức lương một buổi phải từ 0 đến 10.000.000 đồng.")]
    public decimal DonGia { get; set; }
    public DateOnly ApDungTu { get; set; }
}

/// <summary>
/// Mức lương đang áp dụng ở cuối tháng. DonGia để trống là chưa đặt.
/// SoBuoiThieuMuc là số buổi trong tháng chưa có mức lương nào áp dụng.
/// </summary>
public record MucLuongDto(int NhanSuId, string HoTen, int LopHocId, string TenLop, string TenMon, LoaiCong Loai, int SoBuoi,
    decimal? DonGia, DateOnly? ApDungTu, int SoBuoiThieuMuc);

// ----- Bảng lương -----

public class DieuChinhLuongDto : KyLuongNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn nhân sự.")]
    public int NhanSuId { get; set; }

    /// <summary>Số tiền cộng thêm, số âm là trừ đi. Bằng 0 là bỏ điều chỉnh.</summary>
    [Range(-1_000_000_000, 1_000_000_000, ErrorMessage = "Số tiền điều chỉnh quá lớn.")]
    public decimal SoTien { get; set; }

    [Required(ErrorMessage = "Chưa nhập lý do.")]
    [StringLength(200, ErrorMessage = "Lý do dài tối đa 200 ký tự.")]
    public string LyDo { get; set; } = "";
}

public record ChiTietLuongDto(int LopHocId, string TenLop, string TenMon, LoaiCong Loai, short SoBuoi, decimal? DonGia, decimal ThanhTien);

/// <summary>ThieuMucLuong: còn buổi chưa có đơn giá nên tổng tiền chưa đủ.</summary>
public record BangLuongDto(int NhanSuId, string HoTen, int SoBuoi, List<ChiTietLuongDto> ChiTiet, decimal TienCong,
    decimal DieuChinh, string? LyDoDieuChinh, decimal TongTien, bool ThieuMucLuong);

public record BangLuongThangDto(KyLuongDto Ky, List<BangLuongDto> NhanSu, decimal TongTien);

public record LuongTheoCoSoDto(int CoSoId, string TenCoSo, int SoBuoi, decimal TongTien);

/// <summary>Lương của một người cộng từ mọi cơ sở người đó làm việc.</summary>
public record LuongNhanSuDto(int NhanSuId, string HoTen, List<LuongTheoCoSoDto> CoSo, int SoBuoi, decimal TongTien, bool ThieuMucLuong);

public record TongHopLuongDto(List<KyLuongDto> Ky, List<LuongNhanSuDto> NhanSu, decimal TongTien);
