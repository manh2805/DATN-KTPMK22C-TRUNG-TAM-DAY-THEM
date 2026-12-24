using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace TrungTam.Api.Entities;

/// <summary>Hồ sơ học sinh.</summary>
public class HocSinh
{
    public int Id { get; set; }

    /// <summary>Mã do CSDL tự cấp khi thêm mới, dạng HS00001.</summary>
    [MaxLength(20)] public string MaHs { get; set; } = null!;
    [MaxLength(100)] public string HoTen { get; set; } = "";
    [MaxLength(100)] public string? Truong { get; set; }
    public short Khoi { get; set; }
    [MaxLength(200)] public string? DiaChi { get; set; }
    public int CoSoId { get; set; }
    public CoSo CoSo { get; set; } = null!;
    public DateOnly NgayDangKy { get; set; }
    public TrangThaiHocSinh TrangThai { get; set; } = TrangThaiHocSinh.ChoXepLop;
    [MaxLength(300)] public string? GhiChu { get; set; }

    public List<HocSinhPhuHuynh> PhuHuynh { get; set; } = [];
    public List<DangKyHoc> DangKyHoc { get; set; } = [];
    public List<DatCoc> DatCoc { get; set; } = [];
    public List<LichSuTrangThai> LichSuTrangThai { get; set; } = [];
    public List<PhieuHocPhi> PhieuHocPhi { get; set; } = [];
}

/// <summary>Phụ huynh. Anh chị em học cùng trung tâm dùng chung một dòng.</summary>
public class PhuHuynh
{
    public int Id { get; set; }
    [MaxLength(100)] public string HoTen { get; set; } = "";
    [MaxLength(15)] public string SoDienThoai { get; set; } = "";
}

/// <summary>Bảng nối học sinh với phụ huynh.</summary>
[PrimaryKey(nameof(HocSinhId), nameof(PhuHuynhId))]
public class HocSinhPhuHuynh
{
    public int HocSinhId { get; set; }
    public HocSinh HocSinh { get; set; } = null!;
    public int PhuHuynhId { get; set; }
    public PhuHuynh PhuHuynh { get; set; } = null!;
    public QuanHe QuanHe { get; set; }
}

/// <summary>Các lần đổi trạng thái, chuyển cơ sở của học sinh.</summary>
public class LichSuTrangThai
{
    public int Id { get; set; }
    public int HocSinhId { get; set; }
    public HocSinh HocSinh { get; set; } = null!;
    public TrangThaiHocSinh TrangThai { get; set; }
    public int CoSoId { get; set; }
    public CoSo CoSo { get; set; } = null!;
    public DateOnly NgayApDung { get; set; }
    [MaxLength(300)] public string? LyDo { get; set; }
    public int NguoiCapNhatId { get; set; }
    public NhanSu NguoiCapNhat { get; set; } = null!;
}

/// <summary>Tiền đặt cọc, trả lại khi học sinh nghỉ hẳn.</summary>
public class DatCoc : ICoLuuVet
{
    public int Id { get; set; }
    public int HocSinhId { get; set; }
    public HocSinh HocSinh { get; set; } = null!;
    [Precision(12, 0)] public decimal SoTien { get; set; }
    public DateOnly NgayNop { get; set; }
    public HinhThucNop HinhThuc { get; set; }
    public int NguoiThuId { get; set; }
    public NhanSu NguoiThu { get; set; } = null!;
    public DateOnly? NgayTra { get; set; }
    [Precision(12, 0)] public decimal? SoTienTra { get; set; }
}

/// <summary>Môn học sinh đăng ký và điểm thi đầu vào của môn đó.</summary>
public class DangKyHoc : ICoLuuVet
{
    public int Id { get; set; }
    public int HocSinhId { get; set; }
    public HocSinh HocSinh { get; set; } = null!;
    public int MonHocId { get; set; }
    public MonHoc MonHoc { get; set; } = null!;
    public DateOnly NgayDangKy { get; set; }

    /// <summary>Để trống nếu chưa thi.</summary>
    [Precision(4, 2)] public decimal? DiemDauVao { get; set; }
    public TrangThaiDangKy TrangThai { get; set; } = TrangThaiDangKy.DangKy;

    public List<XepLop> XepLop { get; set; } = [];
}

/// <summary>Học sinh thuộc lớp nào, từ ngày nào đến ngày nào.</summary>
public class XepLop
{
    public int Id { get; set; }
    public int DangKyHocId { get; set; }
    public DangKyHoc DangKyHoc { get; set; } = null!;
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;

    /// <summary>HocDuoi là còn đang học đuổi để vào lớp này, chưa tính vào sĩ số.</summary>
    public LoaiXepLop Loai { get; set; } = LoaiXepLop.HocChinh;
    public DateOnly NgayBatDau { get; set; }

    /// <summary>Để trống là đang học.</summary>
    public DateOnly? NgayKetThuc { get; set; }

    /// <summary>Giáo viên hoặc quản sinh xác nhận học đuổi đạt. Để trống là chưa đạt.</summary>
    public int? NguoiXacNhanDatId { get; set; }
    public NhanSu? NguoiXacNhanDat { get; set; }
}
