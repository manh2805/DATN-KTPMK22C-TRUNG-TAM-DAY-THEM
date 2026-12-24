using System.ComponentModel.DataAnnotations;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Dtos;

// ----- Rà soát, cảnh báo -----

/// <summary>Các mã cho giao diện biết mở màn hình nào để nhập bổ sung.</summary>
public record CanhBaoDto(int Id, LoaiCanhBao Loai, string NoiDung, TrangThaiCanhBao TrangThai, DateTime NgayTao, DateTime? NgayXuLy,
    int? LopHocId, string? TenLop, int? BuoiHocId, int? BaiKsclId, short? Thang, short? Nam, int? HocSinhId);

/// <summary>SoConLai bằng 0 là dữ liệu đã nhập đủ.</summary>
public record KetQuaRaSoatDto(int SoMoi, int SoDaDong, int SoConLai);

public class CoSoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Chưa chọn cơ sở.")]
    public int CoSoId { get; set; }
}

// ----- Báo cáo -----

/// <summary>TyLeDiHoc tính theo phần trăm. SoEmYeu là số em có điểm trung bình tháng dưới 5.</summary>
public record BaoCaoLopDto(int LopHocId, string TenLop, short Khoi, string TenMon, List<string> GiaoVien, int SoHocSinh, int SoBuoi,
    decimal? TyLeDiHoc, decimal? DiemTrungBinh, int SoLoi, int SoLoiDacBiet, int SoEmYeu, TrangThaiSo TrangThaiSo);

public record BaoCaoCoSoDto(int CoSoId, string TenCoSo, short Thang, short Nam, int SoLop, int SoHocSinh, decimal? TyLeDiHoc,
    decimal? DiemTrungBinh, int SoLoiDacBiet, int SoEmYeu, int SoSoChuaChot, int SoCanhBao, List<BaoCaoLopDto> Lop);

public record NhanXetAiDto(int? HocSinhId, string? MaHs, string? HoTen, string NoiDung, bool CanChuY, DateTime ThoiGian);

public record BaoCaoChiTietLopDto(SoHocTapDto So, List<KsclChuongDto> Kscl, List<NhanXetAiDto> NhanXetAi);

public record BuoiCuaHocSinhDto(DateOnly Ngay, TrangThaiDiemDanh TrangThai, string? LyDoNghi, decimal? Diem, YThuc? YThuc,
    List<string> Loi, string? GhiChu);

public record KsclCuaHocSinhDto(string TenChuong, short LanThi, DateOnly NgayThi, decimal? Diem, decimal DiemQua, bool Dat);

public record HocTapMonDto(int LopHocId, string TenLop, string TenMon, ChiTietSoDto? TongKet, List<BuoiCuaHocSinhDto> Buoi,
    List<KsclCuaHocSinhDto> Kscl, string? NhanXetAi);

public record BaoCaoHocSinhDto(int HocSinhId, string MaHs, string HoTen, short Khoi, string TenCoSo, TrangThaiHocSinh TrangThai,
    short Thang, short Nam, List<HocTapMonDto> Mon);

/// <summary>
/// Kết quả một tháng của một học sinh ở một lớp. LyDo ghi vì sao em cần chú ý, ví dụ điểm trung bình dưới 5, nghỉ 3 buổi;
/// để trống là em học bình thường.
/// </summary>
public record KetQuaThangDto(int HocSinhId, string MaHs, string HoTen, int CoSoId, int LopHocId, string TenLop, string TenMon,
    decimal? DiemTrungBinh, int SoBuoi, int SoBuoiNghi, int SoLoi, int SoLoiDacBiet, List<string> LyDo);

public record ViecCanXemDto(DateTime ThoiGian, string NoiDung, int? HocSinhId, int? LopHocId);

public record DanhBaHocSinhDto(int HocSinhId, string MaHs, string HoTen, List<string> Lop);

// ----- Trợ lý AI -----

public class HoiDapAiNhapDto
{
    [Required(ErrorMessage = "Chưa nhập câu hỏi.")]
    [StringLength(1000, ErrorMessage = "Câu hỏi dài tối đa 1000 ký tự.")]
    public string CauHoi { get; set; } = "";

    /// <summary>Để trống khi dịch vụ AI bị lỗi.</summary>
    [StringLength(20000, ErrorMessage = "Câu trả lời quá dài.")]
    public string? CauTraLoi { get; set; }
}

public record HoiDapAiDto(int Id, string CauHoi, string? CauTraLoi, DateTime ThoiGian);

public class NhanXetHocSinhNhapDto
{
    [Required(ErrorMessage = "Thiếu mã học sinh.")]
    public string MaHs { get; set; } = "";

    [Required(ErrorMessage = "Thiếu nội dung.")]
    [StringLength(2000, ErrorMessage = "Nội dung dài tối đa 2000 ký tự.")]
    public string NoiDung { get; set; } = "";
    public bool CanChuY { get; set; }
}

public class NhanXetAiNhapDto : ThangDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Thiếu lớp.")]
    public int LopHocId { get; set; }

    /// <summary>Nhận xét chung cả lớp.</summary>
    [Required(ErrorMessage = "Thiếu nhận xét chung.")]
    [StringLength(4000, ErrorMessage = "Nội dung dài tối đa 4000 ký tự.")]
    public string NoiDung { get; set; } = "";
    public List<NhanXetHocSinhNhapDto> HocSinh { get; set; } = [];
}

public record LopCanNhanXetDto(int LopHocId, string TenLop, string TenMon);

/// <summary>Số liệu một học sinh gửi cho dịch vụ AI, chỉ có mã, không có họ tên và số điện thoại.</summary>
public record SoLieuHocSinhDto(string MaHs, decimal? DiemTrungBinh, decimal? DiemThangTruoc, int SoBuoi, int SoBuoiNghi, int SoLoi,
    int SoLoiDacBiet, List<string> LyDoCanChuY);

public record SoLieuLopDto(int LopHocId, string TenLop, string TenMon, short Khoi, decimal DiemChuan, short Thang, short Nam,
    int SoBuoi, decimal? DiemTrungBinh, decimal? DiemThangTruoc, decimal? TyLeDiHoc, List<SoLieuHocSinhDto> HocSinh);
