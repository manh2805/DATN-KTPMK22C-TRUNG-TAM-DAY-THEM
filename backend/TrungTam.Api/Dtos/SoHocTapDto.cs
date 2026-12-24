using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

public class ChuongNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn môn.")]
    public int MonHocId { get; set; }

    [Range(1, 12, ErrorMessage = "Khối phải từ 1 đến 12.")]
    public short Khoi { get; set; }

    [Range(1, 100, ErrorMessage = "Thứ tự chương phải từ 1 đến 100.")]
    public short ThuTu { get; set; }

    [Required(ErrorMessage = "Chưa nhập tên chương.")]
    [StringLength(150, ErrorMessage = "Tên chương dài tối đa 150 ký tự.")]
    public string TenChuong { get; set; } = "";
}

public record ChuongDto(int Id, int MonHocId, short Khoi, short ThuTu, string TenChuong);

public class DiemKsclNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Thiếu học sinh.")]
    public int HocSinhId { get; set; }

    [Range(0, 10, ErrorMessage = "Điểm phải từ 0 đến 10.")]
    public decimal? Diem { get; set; }

    /// <summary>Vắng thi thì không có điểm, học sinh thi vào lần sau.</summary>
    public bool Vang { get; set; }
}

public class LanThiNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn chương.")]
    public int ChuongId { get; set; }
    public DateOnly NgayThi { get; set; }
}

/// <summary>Một lần thi của một chương. SoHocSinh là số em phải thi lần này, SoDaNhap gồm cả em vắng.</summary>
public record LanThiDto(int Id, short LanThi, DateOnly NgayThi, decimal DiemQua, int SoHocSinh, int SoDaNhap);

/// <summary>SoDat, SoChuaDat tính theo mọi lần thi: chỉ cần đạt một lần là đạt.</summary>
public record KsclChuongDto(int ChuongId, short ThuTu, string TenChuong, List<LanThiDto> LanThi, int SoDat, int SoChuaDat);

/// <summary>Dat để trống khi chưa nhập điểm hoặc vắng. DaDatChuong tính theo mọi lần thi của chương.</summary>
public record DiemKsclDto(int HocSinhId, string MaHs, string HoTen, decimal? Diem, bool Vang, bool? Dat, bool DaDatChuong);

public record BangKsclDto(int Id, int LopHocId, string TenLop, int ChuongId, string TenChuong, short LanThi,
    DateOnly NgayThi, decimal DiemQua, bool DuocSua, List<DiemKsclDto> HocSinh);

public class ChiTietSoNhapDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Thiếu học sinh.")]
    public int HocSinhId { get; set; }
    public MucTiepThu? MucTiepThu { get; set; }
    public bool TangCuong { get; set; }

    [StringLength(2000, ErrorMessage = "Nhận xét dài tối đa 2000 ký tự.")]
    public string? NhanXet { get; set; }

    [StringLength(2000, ErrorMessage = "Giải pháp dài tối đa 2000 ký tự.")]
    public string? GiaiPhap { get; set; }

    [StringLength(100, ErrorMessage = "Tên người trao đổi dài tối đa 100 ký tự.")]
    public string? NguoiTraoDoi { get; set; }
    public DateOnly? NgayTraoDoi { get; set; }

    [StringLength(2000, ErrorMessage = "Nội dung trao đổi dài tối đa 2000 ký tự.")]
    public string? NoiDungTraoDoi { get; set; }
    public MucQuanTam? MucQuanTam { get; set; }

    [StringLength(2000, ErrorMessage = "Ý kiến phụ huynh dài tối đa 2000 ký tự.")]
    public string? YKienPhuHuynh { get; set; }

    /// <summary>Ghi khi không liên lạc được phụ huynh.</summary>
    [StringLength(200, ErrorMessage = "Lý do dài tối đa 200 ký tự.")]
    public string? LyDoKhongLienLac { get; set; }
}

public class LyDoDto
{
    [Required(ErrorMessage = "Chưa nhập lý do.")]
    [StringLength(300, ErrorMessage = "Lý do dài tối đa 300 ký tự.")]
    public string LyDo { get; set; } = "";
}

/// <summary>GoiYYeu: điểm thấp liên tục, nên xem lại mức tiếp thu và cho học tăng cường.</summary>
public record ChiTietSoDto(int HocSinhId, string MaHs, string HoTen, List<LienHeDto> PhuHuynh, decimal? DiemTrungBinh,
    int SoBuoiNghi, int SoLoi, int SoLoiDacBiet, short? XepHang, bool GoiYYeu, MucTiepThu? MucTiepThu, bool TangCuong,
    string? NhanXet, string? GiaiPhap, string? NguoiTraoDoi, DateOnly? NgayTraoDoi, string? NoiDungTraoDoi,
    MucQuanTam? MucQuanTam, string? YKienPhuHuynh, string? LyDoKhongLienLac);

public record SoHocTapDto(int LopHocId, string TenLop, string TenMon, short Thang, short Nam, TrangThaiSo TrangThai,
    string? NguoiChot, DateTime? NgayChot, bool DuocSua, List<BuoiHocDto> BuoiThieu, List<ChiTietSoDto> HocSinh);
