using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

// ----- Giảm học phí -----

public class GiamHocPhiNhapDto
{
    /// <summary>Môn đăng ký được giảm, lấy trong hồ sơ học sinh.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn môn được giảm.")]
    public int DangKyHocId { get; set; }
    public LoaiGiam Loai { get; set; }

    /// <summary>Miễn học phí thì luôn là 100.</summary>
    [Range(1, 100, ErrorMessage = "Mức giảm phải từ 1 đến 100 phần trăm.")]
    public short PhanTram { get; set; } = 100;

    [Required(ErrorMessage = "Chưa nhập lý do.")]
    [StringLength(200, ErrorMessage = "Lý do dài tối đa 200 ký tự.")]
    public string LyDo { get; set; } = "";
    public DateOnly TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }
}

public record GiamHocPhiDto(int Id, int DangKyHocId, int HocSinhId, string MaHs, string HoTen, string TenMon, LoaiGiam Loai,
    short PhanTram, string LyDo, DateOnly TuNgay, DateOnly? DenNgay, string NguoiDuyet);

// ----- Phiếu học phí -----

public class LapPhieuThangDto : ThangDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn cơ sở.")]
    public int CoSoId { get; set; }
}

public class PhatHanhPhieuDto : LapPhieuThangDto
{
    /// <summary>Chỉ phát hành cho những em này. Bỏ trống là phát hành hết.</summary>
    public List<int>? HocSinhIds { get; set; }
}

public class PhieuHocDuoiNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn học sinh.")]
    public int HocSinhId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn lớp học đuổi.")]
    public int LopHocId { get; set; }

    [Range(1, 100, ErrorMessage = "Số buổi ước lượng phải từ 1 đến 100.")]
    public short SoBuoi { get; set; }
}

public class DieuChinhPhieuDto
{
    /// <summary>Số tiền cộng thêm, số âm là bớt đi. Bằng 0 là bỏ điều chỉnh.</summary>
    public decimal SoTien { get; set; }

    [Required(ErrorMessage = "Chưa nhập lý do.")]
    [StringLength(200, ErrorMessage = "Lý do dài tối đa 200 ký tự.")]
    public string LyDo { get; set; } = "";
}

public record ChiTietHocPhiDto(int LopHocId, string TenLop, string TenMon, short SoBuoi, decimal DonGia, LoaiGiam? LoaiGiam,
    short PhanTramGiam, decimal TienGiayKiemTra, decimal ThanhTien);

public record ThanhToanDto(int Id, decimal SoTien, DateOnly NgayNop, HinhThucThanhToan HinhThuc, string NguoiThu, string? GhiChu);

/// <summary>
/// NoThangTruoc là số còn nợ ở các phiếu trước, chỉ để nhắc, không cộng vào TongTien.
/// Phiếu xem trước chưa lưu thì Id bằng 0.
/// </summary>
public record PhieuHocPhiDto(int Id, string SoPhieu, LoaiPhieu Loai, int HocSinhId, string MaHs, string HoTen, short Khoi,
    int CoSoId, short Thang, short Nam, DateOnly NgayPhatHanh, DateOnly HanNop, List<ChiTietHocPhiDto> ChiTiet,
    decimal DieuChinh, string? LyDoDieuChinh, bool MatKhuyenHoc, decimal TongTien, decimal DaNop, decimal ConNo,
    TrangThaiPhieu TrangThai, decimal NoThangTruoc, List<ThanhToanDto> ThanhToan);

public record TongHopHocPhiDto(int SoPhieu, int SoPhieuDaNop, decimal PhaiThu, decimal DaThu, decimal ConNo);

/// <summary>Học sinh ở lớp học đuổi. PhieuId để trống là chưa lập phiếu.</summary>
public record HocDuoiHocPhiDto(int HocSinhId, string MaHs, string HoTen, int LopHocId, string TenLop, string TenMon,
    DateOnly NgayBatDau, bool DaHocXong, int SoBuoiCoMat, int? PhieuId);

/// <summary>ThuaTien là số hoàn cho phụ huynh sau khi trừ nợ khác, ThieuTien là số phải nộp thêm.</summary>
public record TinhLaiHocDuoiDto(PhieuHocPhiDto Phieu, decimal TruVaoNo, decimal ThuaTien, decimal ThieuTien);

// ----- Thu tiền, công nợ, quyết toán -----

public class ThuTienDto
{
    public decimal SoTien { get; set; }
    public DateOnly NgayNop { get; set; }

    /// <summary>TienMat hoặc ChuyenKhoan.</summary>
    public HinhThucNop HinhThuc { get; set; }

    [StringLength(200, ErrorMessage = "Ghi chú dài tối đa 200 ký tự.")]
    public string? GhiChu { get; set; }
}

/// <summary>DaMoDinhChi: học sinh đang đình chỉ vừa nộp đủ nợ nên được học lại.</summary>
public record KetQuaThuTienDto(PhieuHocPhiDto Phieu, bool DaMoDinhChi);

public record CongNoDto(int HocSinhId, string MaHs, string HoTen, short Khoi, TrangThaiHocSinh TrangThai,
    int SoPhieuNo, decimal TongNo, DateOnly? HanNopCuNhat, bool NoQuaHaiThang);

public record HocPhiHocSinhDto(int HocSinhId, string MaHs, string HoTen, TrangThaiHocSinh TrangThai, List<LienHeDto> PhuHuynh,
    decimal TongNo, decimal? TienCoc, List<PhieuHocPhiDto> Phieu);

public record KhoanHoanDto(string SoPhieu, string TenLop, string TenMon, short SoBuoi, decimal DonGia, decimal SoTien);

/// <summary>TraPhuHuynh và ConPhaiNop có nhiều nhất một số lớn hơn 0.</summary>
public record QuyetToanDto(int HocSinhId, string MaHs, string HoTen, DateOnly NgayNghi, List<KhoanHoanDto> KhoanHoan,
    decimal TongHoan, decimal TienCoc, decimal TongNo, decimal TraPhuHuynh, decimal ConPhaiNop, string? LuuY);
