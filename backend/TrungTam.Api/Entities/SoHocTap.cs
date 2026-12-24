using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TrungTam.Api.Entities;

/// <summary>Chương của một môn ở một khối.</summary>
public class Chuong
{
    public int Id { get; set; }
    public int MonHocId { get; set; }
    public MonHoc MonHoc { get; set; } = null!;
    public short Khoi { get; set; }
    public short ThuTu { get; set; }
    [MaxLength(150)] public string TenChuong { get; set; } = "";
}

/// <summary>Một lần thi khảo sát chất lượng của lớp theo chương.</summary>
public class BaiKscl
{
    public int Id { get; set; }
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public int ChuongId { get; set; }
    public Chuong Chuong { get; set; } = null!;
    public short LanThi { get; set; }
    public DateOnly NgayThi { get; set; }

    /// <summary>Điểm qua của lớp lúc thi, để sau này lớp đổi điểm qua thì kết quả cũ không đổi.</summary>
    [Precision(4, 2)] public decimal DiemQua { get; set; }

    public List<DiemKscl> Diem { get; set; } = [];
}

public class DiemKscl : ICoLuuVet
{
    public int Id { get; set; }
    public int BaiKsclId { get; set; }
    public BaiKscl BaiKscl { get; set; } = null!;
    public int HocSinhId { get; set; }
    public HocSinh HocSinh { get; set; } = null!;

    /// <summary>Để trống là vắng thi.</summary>
    [Precision(4, 2)] public decimal? Diem { get; set; }
}

/// <summary>Sổ học tập một tháng của lớp.</summary>
public class SoHocTap : ICoLuuVet
{
    public int Id { get; set; }
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public short Thang { get; set; }
    public short Nam { get; set; }
    public TrangThaiSo TrangThai { get; set; } = TrangThaiSo.DangLap;
    public int? NguoiChotId { get; set; }
    public NhanSu? NguoiChot { get; set; }
    public DateTime? NgayChot { get; set; }

    public List<ChiTietSoHocTap> ChiTiet { get; set; } = [];

    /// <summary>Lý do mở lại sổ, chỉ ghi vào nhật ký chứ không có cột riêng.</summary>
    [NotMapped] public string? LyDoSua { get; set; }
}

/// <summary>Đánh giá tháng của một học sinh. Các con số chỉ lưu khi chốt sổ.</summary>
public class ChiTietSoHocTap
{
    public int Id { get; set; }
    public int SoHocTapId { get; set; }
    public SoHocTap SoHocTap { get; set; } = null!;
    public int HocSinhId { get; set; }
    public HocSinh HocSinh { get; set; } = null!;

    [Precision(4, 2)] public decimal? DiemTrungBinh { get; set; }
    public short SoBuoiNghi { get; set; }
    public short SoLoi { get; set; }
    public short SoLoiDacBiet { get; set; }
    public short? XepHang { get; set; }

    public MucTiepThu? MucTiepThu { get; set; }
    public bool TangCuong { get; set; }
    public string? NhanXet { get; set; }
    public string? GiaiPhap { get; set; }
    [MaxLength(100)] public string? NguoiTraoDoi { get; set; }
    public DateOnly? NgayTraoDoi { get; set; }
    public string? NoiDungTraoDoi { get; set; }
    public MucQuanTam? MucQuanTam { get; set; }
    public string? YKienPhuHuynh { get; set; }
    [MaxLength(200)] public string? LyDoKhongLienLac { get; set; }
}
