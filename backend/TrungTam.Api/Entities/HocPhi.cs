using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;

namespace TrungTam.Api.Entities;

/// <summary>Khoản giảm học phí của một môn, do quản lý cơ sở duyệt.</summary>
public class GiamHocPhi : ICoLuuVet
{
    public int Id { get; set; }
    public int DangKyHocId { get; set; }
    public DangKyHoc DangKyHoc { get; set; } = null!;
    public LoaiGiam Loai { get; set; }
    public short PhanTram { get; set; }
    [MaxLength(200)] public string LyDo { get; set; } = "";
    public DateOnly TuNgay { get; set; }

    /// <summary>Để trống là còn áp dụng.</summary>
    public DateOnly? DenNgay { get; set; }
    public int NguoiDuyetId { get; set; }
    public NhanSu NguoiDuyet { get; set; } = null!;
}

/// <summary>
/// Phiếu học phí của một học sinh: phiếu tháng hoặc phiếu học đuổi.
/// Tổng tiền, đã nộp, còn nợ không lưu trong bảng mà tính từ chi tiết và các lần nộp.
/// </summary>
public class PhieuHocPhi : ICoLuuVet
{
    public int Id { get; set; }
    [MaxLength(20)] public string SoPhieu { get; set; } = "";
    public LoaiPhieu Loai { get; set; } = LoaiPhieu.HangThang;
    public int HocSinhId { get; set; }
    public HocSinh HocSinh { get; set; } = null!;
    public int CoSoId { get; set; }
    public CoSo CoSo { get; set; } = null!;
    public short Thang { get; set; }
    public short Nam { get; set; }
    public DateOnly NgayPhatHanh { get; set; }
    public DateOnly HanNop { get; set; }

    /// <summary>Quá hạn mà chưa nộp đủ thì mất phần khuyến học của tháng.</summary>
    public bool MatKhuyenHoc { get; set; }

    /// <summary>Số tiền kế toán cộng thêm hoặc bớt đi, phải có lý do.</summary>
    [Precision(12, 0)] public decimal DieuChinh { get; set; }
    [MaxLength(200)] public string? LyDoDieuChinh { get; set; }
    public TrangThaiPhieu TrangThai { get; set; } = TrangThaiPhieu.ChuaNop;
    public int NguoiLapId { get; set; }
    public NhanSu NguoiLap { get; set; } = null!;

    public List<ChiTietHocPhi> ChiTiet { get; set; } = [];
    public List<ThanhToan> ThanhToan { get; set; } = [];
    public List<HoanHocPhi> HoanHocPhi { get; set; } = [];

    /// <summary>Chỉ ghi vào nhật ký thay đổi, không có cột riêng.</summary>
    [NotMapped] public string? LyDoSua { get; set; }

    // ----- Các số tính được, cần đọc kèm ChiTiet.GiamHocPhi, ThanhToan, HoanHocPhi -----

    [NotMapped] public decimal TongTien => TinhTong(MatKhuyenHoc);

    [NotMapped] public decimal DaNop => ThanhToan.Sum(x => x.SoTien);

    /// <summary>Tiền học đuổi thừa đã hoàn thì không còn tính là đã nộp.</summary>
    [NotMapped] public decimal ConNo =>
        TongTien - DaNop + HoanHocPhi.Where(x => x.LyDo == LyDoHoan.HocDuoi).Sum(x => x.SoTien);

    public decimal TinhTong(bool matKhuyenHoc) => ChiTiet.Sum(x => x.ThanhTien(matKhuyenHoc)) + DieuChinh;

    /// <summary>
    /// Xét khuyến học và trạng thái nộp. Gọi sau khi phiếu có thay đổi hoặc khi xem nợ.
    /// Quá hạn mà đến hết hạn chưa nộp đủ thì mất khuyến học của tháng. Đã mất thì không tự có lại.
    /// </summary>
    public void CapNhat(DateOnly homNay)
    {
        if (!MatKhuyenHoc && homNay > HanNop && ChiTiet.Any(x => x.GiamHocPhi?.Loai == LoaiGiam.KhuyenHoc))
        {
            var nopTrongHan = ThanhToan.Where(x => x.NgayNop <= HanNop).Sum(x => x.SoTien);
            MatKhuyenHoc = nopTrongHan < TinhTong(matKhuyenHoc: false);
            if (MatKhuyenHoc) LyDoSua = "Hệ thống bỏ khuyến học vì quá hạn chưa nộp đủ";
        }
        TrangThai = ConNo <= 0 ? TrangThaiPhieu.DaNop : DaNop > 0 ? TrangThaiPhieu.NopMotPhan : TrangThaiPhieu.ChuaNop;
    }
}

/// <summary>Tiền học của một lớp trong phiếu. Phiếu học đuổi có một dòng cho mỗi mức giá.</summary>
public class ChiTietHocPhi
{
    public int Id { get; set; }
    public int PhieuHocPhiId { get; set; }
    public PhieuHocPhi PhieuHocPhi { get; set; } = null!;
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public short SoBuoi { get; set; }
    [Precision(12, 0)] public decimal DonGia { get; set; }
    public int? GiamHocPhiId { get; set; }
    public GiamHocPhi? GiamHocPhi { get; set; }

    /// <summary>Mức giảm lúc lập phiếu, sau này khoản giảm đổi thì phiếu cũ không đổi.</summary>
    public short PhanTramGiam { get; set; }
    [Precision(12, 0)] public decimal TienGiayKiemTra { get; set; }

    /// <summary>Đơn giá một buổi sau khi giảm. Mất khuyến học thì tính đủ, miễn học phí thì vẫn được miễn.</summary>
    public decimal DonGiaSauGiam(bool matKhuyenHoc) =>
        matKhuyenHoc && GiamHocPhi?.Loai == LoaiGiam.KhuyenHoc ? DonGia : TinhHocPhi.DonGiaSauGiam(DonGia, PhanTramGiam);

    public decimal ThanhTien(bool matKhuyenHoc) => SoBuoi * DonGiaSauGiam(matKhuyenHoc) + TienGiayKiemTra;
}

/// <summary>Một lần nộp tiền, hoặc một lần trừ nợ vào tiền cọc, vào học phí được hoàn.</summary>
public class ThanhToan
{
    public int Id { get; set; }
    public int PhieuHocPhiId { get; set; }
    public PhieuHocPhi PhieuHocPhi { get; set; } = null!;
    [Precision(12, 0)] public decimal SoTien { get; set; }
    public DateOnly NgayNop { get; set; }
    public HinhThucThanhToan HinhThuc { get; set; }

    /// <summary>Chỉ có khi trừ vào tiền cọc.</summary>
    public int? DatCocId { get; set; }
    public DatCoc? DatCoc { get; set; }

    /// <summary>Chỉ có khi trừ vào học phí được hoàn.</summary>
    public int? HoanHocPhiId { get; set; }
    public HoanHocPhi? HoanHocPhi { get; set; }
    public int NguoiThuId { get; set; }
    public NhanSu NguoiThu { get; set; } = null!;
    [MaxLength(200)] public string? GhiChu { get; set; }
}

/// <summary>Học phí hoàn lại khi nghỉ hẳn giữa tháng hoặc khi học đuổi thừa tiền.</summary>
public class HoanHocPhi : ICoLuuVet
{
    public int Id { get; set; }
    public int PhieuHocPhiId { get; set; }
    public PhieuHocPhi PhieuHocPhi { get; set; } = null!;
    public int LopHocId { get; set; }
    public LopHoc LopHoc { get; set; } = null!;
    public LyDoHoan LyDo { get; set; }
    public short SoBuoi { get; set; }

    /// <summary>Đơn giá một buổi sau khi giảm. Học đuổi thừa tiền thì ghi một dòng bằng đúng số thừa.</summary>
    [Precision(12, 0)] public decimal DonGia { get; set; }
    [Precision(12, 0)] public decimal SoTien { get; set; }
    public DateOnly NgayHoan { get; set; }

    /// <summary>Số tiền thực trả cho phụ huynh, sau khi trừ nợ.</summary>
    [Precision(12, 0)] public decimal SoTienTra { get; set; }
    public int NguoiHoanId { get; set; }
    public NhanSu NguoiHoan { get; set; } = null!;
}
