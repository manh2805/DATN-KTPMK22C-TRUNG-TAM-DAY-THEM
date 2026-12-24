using TrungTam.Api.Common;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>Kiểm thử các công thức học phí, không cần CSDL. Số liệu lấy từ ví dụ trong đặc tả.</summary>
public class TinhHocPhiTests
{
    private static PhieuHocPhi Phieu(short soBuoi, LoaiGiam? loaiGiam = null, short phanTram = 0, decimal giay = 10_000) => new()
    {
        HanNop = new DateOnly(2026, 12, 15),
        ChiTiet =
        [
            new ChiTietHocPhi
            {
                SoBuoi = soBuoi, DonGia = 50_000, PhanTramGiam = phanTram, TienGiayKiemTra = giay,
                GiamHocPhi = loaiGiam == null ? null : new GiamHocPhi { Loai = loaiGiam.Value }
            }
        ]
    };

    private static void Nop(PhieuHocPhi phieu, decimal soTien, int ngay)
    {
        phieu.ThanhToan.Add(new ThanhToan { SoTien = soTien, NgayNop = new DateOnly(2026, 12, ngay) });
        phieu.CapNhat(new DateOnly(2026, 12, ngay));
    }

    [Fact]
    public void KhuyenHoc_ChuaNopDuTrongHan_ThiMat()
    {
        var phieu = Phieu(8, LoaiGiam.KhuyenHoc, 50);
        Assert.Equal(210_000, phieu.TongTien);
        Nop(phieu, 100_000, 10);
        Assert.Equal((110_000m, TrangThaiPhieu.NopMotPhan), (phieu.ConNo, phieu.TrangThai));

        phieu.CapNhat(new DateOnly(2026, 12, 15));
        Assert.Equal(110_000, phieu.ConNo); // ngày 15 vẫn còn trong hạn
        phieu.CapNhat(new DateOnly(2026, 12, 16));
        Assert.True(phieu.MatKhuyenHoc);
        Assert.Equal(310_000, phieu.ConNo);
    }

    [Fact]
    public void KhuyenHoc_NopDuTrongHan_ThiGiu()
    {
        var phieu = Phieu(8, LoaiGiam.KhuyenHoc, 50);
        Nop(phieu, 210_000, 15);
        phieu.CapNhat(new DateOnly(2026, 12, 31));
        Assert.Equal((false, 0m, TrangThaiPhieu.DaNop), (phieu.MatKhuyenHoc, phieu.ConNo, phieu.TrangThai));
    }

    [Fact]
    public void MienHocPhi_KhongBiMatKhiQuaHan()
    {
        var phieu = Phieu(8, LoaiGiam.MienHocPhi, 100, giay: 0);
        phieu.CapNhat(new DateOnly(2026, 12, 31));
        Assert.Equal((0m, TrangThaiPhieu.DaNop), (phieu.TongTien, phieu.TrangThai));
    }

    [Theory]
    [InlineData("2026-12-01", "2026-12-15")]
    [InlineData("2026-12-05", "2026-12-15")]
    [InlineData("2026-12-20", "2026-12-30")] // vào học giữa tháng, vẫn có 10 ngày để nộp
    public void HanNop_NgayMuoiLamHoacDu10Ngay(string phatHanh, string han) =>
        Assert.Equal(DateOnly.Parse(han), TinhHocPhi.HanNop(2026, 12, DateOnly.Parse(phatHanh)));

    [Fact]
    public void NoQuaHaiThang_TinhTuNgay15CuaThangNoDauTien()
    {
        var han = new DateOnly(2026, 10, 15);
        Assert.False(TinhHocPhi.NoQuaHaiThang(han, new DateOnly(2026, 12, 15)));
        Assert.True(TinhHocPhi.NoQuaHaiThang(han, new DateOnly(2026, 12, 16)));
    }

    [Theory]
    [InlineData(1, 120_000)]
    [InlineData(2, 100_000)]
    [InlineData(3, 100_000)]
    [InlineData(5, 80_000)]
    [InlineData(6, 60_000)]
    [InlineData(20, 60_000)]
    public void GiaHocDuoi_TheoSoEmCoMat(int soEm, decimal gia)
    {
        var tuNgay = new DateOnly(2026, 6, 1);
        BangGia Muc(short tu, short? den, decimal donGia, DateOnly apDung) =>
            new() { LoaiPhi = LoaiPhi.HocDuoi, SiSoTu = tu, SiSoDen = den, DonGia = donGia, ApDungTu = apDung };
        List<BangGia> bangGia =
        [
            Muc(1, 1, 120_000, tuNgay), Muc(2, 3, 100_000, tuNgay), Muc(4, 5, 80_000, tuNgay), Muc(6, null, 60_000, tuNgay),
            Muc(1, null, 200_000, new DateOnly(2027, 6, 1)) // giá năm sau, chưa áp dụng
        ];
        Assert.Equal(gia, TinhHocPhi.GiaHocDuoi(bangGia, soEm, new DateOnly(2026, 12, 1)));
    }
}
