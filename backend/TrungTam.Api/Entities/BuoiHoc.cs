using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace TrungTam.Api.Entities;

/// <summary>Một buổi học cụ thể của lớp, tạo từ lịch học hằng tuần hoặc thêm tay khi học bù.</summary>
public class BuoiHoc
{
    public int Id { get; set; }
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    [MaxLength(10)] public string? Phong { get; set; }

    /// <summary>Buổi có bài kiểm tra cuối buổi hay không.</summary>
    public bool CoKiemTra { get; set; } = true;
    public TrangThaiBuoi TrangThai { get; set; } = TrangThaiBuoi.ChuaHoc;

    public List<DiemDanh> DiemDanh { get; set; } = [];
}

/// <summary>Điểm danh của một học sinh trong một buổi.</summary>
public class DiemDanh : ICoLuuVet
{
    public int Id { get; set; }
    public int BuoiHocId { get; set; }
    public BuoiHoc BuoiHoc { get; set; } = null!;
    public int HocSinhId { get; set; }
    public HocSinh HocSinh { get; set; } = null!;
    public TrangThaiDiemDanh TrangThai { get; set; }

    /// <summary>Nghỉ mà để trống lý do là chưa xin phép.</summary>
    [MaxLength(200)] public string? LyDoNghi { get; set; }
    public DateOnly? NgayHocBu { get; set; }
    public int? NguoiDayBuId { get; set; }
    public NhanSu? NguoiDayBu { get; set; }

    public KetQuaBuoiHoc? KetQua { get; set; }
    public List<LoiBuoiHoc> Loi { get; set; } = [];
}

/// <summary>Điểm kiểm tra, ý thức, giờ về. Chỉ có với học sinh có mặt hoặc đã học bù.</summary>
[PrimaryKey(nameof(DiemDanhId))]
public class KetQuaBuoiHoc : ICoLuuVet
{
    public int DiemDanhId { get; set; }
    public DiemDanh DiemDanh { get; set; } = null!;
    [Precision(4, 2)] public decimal? DiemKiemTra { get; set; }

    /// <summary>Không kiểm tra thì buổi đó không tính vào điểm trung bình.</summary>
    public bool KhongKiemTra { get; set; }
    public YThuc? YThuc { get; set; }
    public GioVe? GioVe { get; set; }
    [MaxLength(100)] public string? NguoiTraoDoi { get; set; }
    [MaxLength(300)] public string? GhiChu { get; set; }

    int ICoLuuVet.Id => DiemDanhId;
}

/// <summary>Danh mục lỗi học tập của trung tâm.</summary>
public class LoaiLoi
{
    public int Id { get; set; }
    [MaxLength(20)] public string MaLoi { get; set; } = "";
    [MaxLength(100)] public string TenLoi { get; set; } = "";

    /// <summary>Lỗi đặc biệt thì phải gọi phụ huynh và cho học rèn ý thức.</summary>
    public bool LaLoiDacBiet { get; set; }
}

/// <summary>Lỗi của học sinh trong buổi, một em có thể có nhiều lỗi.</summary>
[PrimaryKey(nameof(DiemDanhId), nameof(LoaiLoiId))]
public class LoiBuoiHoc
{
    public int DiemDanhId { get; set; }
    public DiemDanh DiemDanh { get; set; } = null!;
    public int LoaiLoiId { get; set; }
    public LoaiLoi LoaiLoi { get; set; } = null!;
}
