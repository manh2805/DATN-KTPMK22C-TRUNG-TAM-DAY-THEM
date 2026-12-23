using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace TrungTam.Api.Entities;

public class MonHoc
{
    public int Id { get; set; }
    [MaxLength(10)] public string MaMon { get; set; } = "";
    [MaxLength(50)] public string TenMon { get; set; } = "";
}

/// <summary>Lớp học của một môn tại một cơ sở.</summary>
public class LopHoc
{
    public int Id { get; set; }
    [MaxLength(30)] public string MaLop { get; set; } = "";
    [MaxLength(20)] public string TenLop { get; set; } = "";
    public int CoSoId { get; set; }
    public CoSo CoSo { get; set; } = null!;
    public int MonHocId { get; set; }
    public MonHoc MonHoc { get; set; } = null!;
    public short Khoi { get; set; }
    [MaxLength(9)] public string NamHoc { get; set; } = "";
    public HinhThucLop HinhThuc { get; set; } = HinhThucLop.ChinhKhoa;
    public short SiSoToiDa { get; set; }

    /// <summary>Khoảng điểm thi đầu vào của lớp, chỉ để gợi ý khi phân lớp.</summary>
    [Precision(4, 2)] public decimal? DiemDauVaoTu { get; set; }
    [Precision(4, 2)] public decimal? DiemDauVaoDen { get; set; }

    /// <summary>Điểm chuẩn của bài kiểm tra cuối buổi.</summary>
    [Precision(4, 2)] public decimal DiemChuan { get; set; }

    /// <summary>Điểm qua bài khảo sát chất lượng theo chương.</summary>
    [Precision(4, 2)] public decimal DiemQuaKscl { get; set; }

    /// <summary>Học phí một buổi. Lớp học đuổi để trống vì tính theo số học sinh có mặt.</summary>
    [Precision(12, 0)] public decimal? DonGia { get; set; }
    public DateOnly NgayKhaiGiang { get; set; }
    public TrangThaiLop TrangThai { get; set; } = TrangThaiLop.DangMo;

    public List<LichHoc> LichHoc { get; set; } = [];
    public List<PhanCong> PhanCong { get; set; } = [];
    public List<XepLop> XepLop { get; set; } = [];
}

/// <summary>Lịch học hằng tuần của lớp.</summary>
public class LichHoc
{
    public int Id { get; set; }
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;

    /// <summary>Thứ 2 đến thứ 7 là 2 đến 7, Chủ nhật là 8.</summary>
    public short Thu { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    [MaxLength(10)] public string? Phong { get; set; }
}

/// <summary>Phân công nhân sự phụ trách lớp trong một khoảng thời gian.</summary>
public class PhanCong
{
    public int Id { get; set; }
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public int NhanSuId { get; set; }
    public NhanSu NhanSu { get; set; } = null!;
    public NhiemVu NhiemVu { get; set; }
    public DateOnly TuNgay { get; set; }

    /// <summary>Để trống là đang phụ trách.</summary>
    public DateOnly? DenNgay { get; set; }
}
