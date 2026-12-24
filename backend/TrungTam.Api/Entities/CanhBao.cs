using System.ComponentModel.DataAnnotations;

namespace TrungTam.Api.Entities;

/// <summary>Chỗ nhập thiếu dữ liệu hoặc học sinh nghỉ quá nhiều. Mỗi cảnh báo gắn với đúng một đối tượng.</summary>
public class CanhBao
{
    public int Id { get; set; }
    public LoaiCanhBao Loai { get; set; }
    public int? BuoiHocId { get; set; }
    public BuoiHoc? BuoiHoc { get; set; }
    public int? BaiKsclId { get; set; }
    public BaiKscl? BaiKscl { get; set; }
    public int? SoHocTapId { get; set; }
    public SoHocTap? SoHocTap { get; set; }
    public int? HocSinhId { get; set; }
    public HocSinh? HocSinh { get; set; }
    [MaxLength(300)] public string NoiDung { get; set; } = "";
    public TrangThaiCanhBao TrangThai { get; set; } = TrangThaiCanhBao.ChuaXuLy;
    public DateTime NgayTao { get; set; }
    public DateTime? NgayXuLy { get; set; }
}

/// <summary>Câu hỏi của quản lý và câu trả lời của trợ lý AI.</summary>
public class HoiDapAi
{
    public int Id { get; set; }
    public int NhanSuId { get; set; }
    public NhanSu NhanSu { get; set; } = null!;
    public string CauHoi { get; set; } = "";

    /// <summary>Để trống nếu dịch vụ AI bị lỗi.</summary>
    public string? CauTraLoi { get; set; }
    public DateTime ThoiGian { get; set; }
}

/// <summary>Nhận xét tháng do trợ lý AI viết. HocSinhId để trống là nhận xét chung cả lớp.</summary>
public class NhanXetAi
{
    public int Id { get; set; }
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public int? HocSinhId { get; set; }
    public HocSinh? HocSinh { get; set; }
    public short Thang { get; set; }
    public short Nam { get; set; }
    public string NoiDung { get; set; } = "";
    public bool CanChuY { get; set; }
    public DateTime ThoiGian { get; set; }
}
