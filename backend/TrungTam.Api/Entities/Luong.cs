using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace TrungTam.Api.Entities;

/// <summary>Một buổi công của một người. Hệ thống tự tạo từ buổi đã điểm danh và phân công của lớp.</summary>
public class ChamCong : ICoLuuVet
{
    public int Id { get; set; }

    /// <summary>Buổi đã dạy. Dạy bù thì là buổi mà học sinh đã nghỉ.</summary>
    public int BuoiHocId { get; set; }
    public BuoiHoc BuoiHoc { get; set; } = null!;
    public int NhanSuId { get; set; }
    public NhanSu NhanSu { get; set; } = null!;
    public LoaiCong Loai { get; set; }

    /// <summary>Ngày làm việc. Dạy bù thì là ngày học bù, khác ngày của buổi học.</summary>
    public DateOnly Ngay { get; set; }

    /// <summary>Người dạy vắng thì bỏ đánh dấu, buổi đó không tính lương.</summary>
    public bool DuocTinh { get; set; } = true;

    /// <summary>Giáo viên, quản sinh báo công của mình bị sai.</summary>
    [MaxLength(200)] public string? BaoSai { get; set; }

    /// <summary>Đã báo sai và đang chờ quản lý cơ sở xem.</summary>
    public bool ChoXuLy { get; set; }

    /// <summary>Lý do quản lý cơ sở sửa, hoặc câu trả lời cho lần báo sai.</summary>
    [MaxLength(200)] public string? GhiChu { get; set; }

    /// <summary>Quản lý cơ sở đã sửa hoặc thêm tay. Để trống là dòng do hệ thống tạo, được tính lại khi phân công đổi.</summary>
    public int? NguoiSuaId { get; set; }
    public NhanSu? NguoiSua { get; set; }
}

/// <summary>Tiền công một buổi của một người ở một lớp, áp dụng từ một ngày.</summary>
public class MucLuong : ICoLuuVet
{
    public int Id { get; set; }
    public int NhanSuId { get; set; }
    public NhanSu NhanSu { get; set; } = null!;
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public LoaiCong Loai { get; set; }
    [Precision(12, 0)] public decimal DonGia { get; set; }
    public DateOnly ApDungTu { get; set; }
    public int NguoiDatId { get; set; }
    public NhanSu NguoiDat { get; set; } = null!;
}

/// <summary>Kỳ lương của một cơ sở trong một tháng.</summary>
public class KyLuong : ICoLuuVet
{
    public int Id { get; set; }
    public int CoSoId { get; set; }
    public CoSo CoSo { get; set; } = null!;
    public short Thang { get; set; }
    public short Nam { get; set; }
    public TrangThaiKyLuong TrangThai { get; set; } = TrangThaiKyLuong.DangChamCong;

    /// <summary>Quản lý cơ sở duyệt công.</summary>
    public int? NguoiDuyetId { get; set; }
    public NhanSu? NguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }

    /// <summary>Kế toán chốt lương.</summary>
    public int? NguoiChotId { get; set; }
    public NhanSu? NguoiChot { get; set; }
    public DateTime? NgayChot { get; set; }

    /// <summary>Lý do của lần trả lại công hoặc mở lại kỳ gần nhất.</summary>
    [MaxLength(200)] public string? LyDoMoLai { get; set; }

    public List<BangLuong> BangLuong { get; set; } = [];
}

/// <summary>Lương của một người trong kỳ. Tổng tiền không lưu mà tính từ chi tiết và khoản điều chỉnh.</summary>
public class BangLuong : ICoLuuVet
{
    public int Id { get; set; }
    public int KyLuongId { get; set; }
    public KyLuong KyLuong { get; set; } = null!;
    public int NhanSuId { get; set; }
    public NhanSu NhanSu { get; set; } = null!;

    /// <summary>Số tiền kế toán cộng thêm hoặc trừ đi (thưởng, phạt, tạm ứng), phải có lý do.</summary>
    [Precision(12, 0)] public decimal DieuChinh { get; set; }
    [MaxLength(200)] public string? LyDoDieuChinh { get; set; }

    /// <summary>Chỉ có khi kỳ lương đã chốt.</summary>
    public List<ChiTietLuong> ChiTiet { get; set; } = [];
}

/// <summary>Số buổi và đơn giá lúc chốt, sau này mức lương đổi thì kỳ cũ không đổi.</summary>
public class ChiTietLuong
{
    public int Id { get; set; }
    public int BangLuongId { get; set; }
    public BangLuong BangLuong { get; set; } = null!;
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public LoaiCong Loai { get; set; }
    public short SoBuoi { get; set; }
    [Precision(12, 0)] public decimal DonGia { get; set; }
}
