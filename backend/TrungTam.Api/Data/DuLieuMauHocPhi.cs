using Bogus;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Data;

/// <summary>Dữ liệu giả về học phí của ba tháng: khoản giảm, phiếu, các lần nộp, em nợ lâu, em học đuổi.</summary>
public static class DuLieuMauHocPhi
{
    public static async Task Tao(AppDbContext db, Faker faker)
    {
        var homNay = NgayGio.HomNay();
        foreach (var coSo in await db.CoSo.AsNoTracking().OrderBy(x => x.Id).ToListAsync())
        {
            var keToan = await db.NhanSu.FirstAsync(x => x.VaiTro.Any(v => v.CoSoId == coSo.Id && v.VaiTro.MaVaiTro == MaVaiTro.KeToan));
            var quanLy = await db.NhanSu.FirstAsync(x => x.VaiTro.Any(v => v.CoSoId == coSo.Id && v.VaiTro.MaVaiTro == MaVaiTro.QuanLyCoSo));
            var xepLop = await db.XepLop.Where(x => x.LopHoc.CoSoId == coSo.Id && x.Loai == LoaiXepLop.HocChinh && x.LopHoc.DonGia > 0)
                .Include(x => x.LopHoc).Include(x => x.DangKyHoc).ThenInclude(x => x.HocSinh).ToListAsync();
            var buoiHoc = (await db.BuoiHoc.AsNoTracking().Where(x => x.LopHoc.CoSoId == coSo.Id).ToListAsync()).ToLookup(x => x.LopHocId);
            var coDinhChi = false;

            foreach (var nhom in xepLop.GroupBy(x => x.DangKyHoc.HocSinh).OrderBy(x => x.Key.MaHs))
            {
                var giam = TaoKhoanGiam(faker, nhom.Select(x => x.DangKyHoc).ToList(), quanLy);
                db.GiamHocPhi.AddRange(giam);
                var khongNop = faker.Random.Bool(0.04f); // nợ từ tháng đầu
                for (var i = -2; i <= 0; i++)
                {
                    var thang = NgayGio.DauThang(homNay.Year, homNay.Month).AddMonths(i);
                    var ngayPhatHanh = thang.AddDays(2) < homNay ? thang.AddDays(2) : homNay;
                    var phieu = new PhieuHocPhi
                    {
                        SoPhieu = PhieuHocPhiService.TaoSoPhieu(LoaiPhieu.HangThang, (short)thang.Year, (short)thang.Month, coSo.Id, nhom.Key.MaHs),
                        HocSinh = nhom.Key,
                        CoSoId = coSo.Id,
                        Thang = (short)thang.Month,
                        Nam = (short)thang.Year,
                        NgayPhatHanh = ngayPhatHanh,
                        HanNop = TinhHocPhi.HanNop((short)thang.Year, (short)thang.Month, ngayPhatHanh),
                        NguoiLap = keToan
                    };
                    foreach (var x in nhom)
                    {
                        var khoanGiam = giam.FirstOrDefault(g => g.DangKyHoc == x.DangKyHoc);
                        var soBuoi = buoiHoc[x.LopHocId].Count(b => b.Ngay >= thang && b.Ngay < thang.AddMonths(1));
                        if (soBuoi == 0) continue;
                        phieu.ChiTiet.Add(new ChiTietHocPhi
                        {
                            LopHoc = x.LopHoc,
                            SoBuoi = (short)soBuoi,
                            DonGia = x.LopHoc.DonGia!.Value,
                            GiamHocPhi = khoanGiam,
                            PhanTramGiam = khoanGiam?.PhanTram ?? 0,
                            TienGiayKiemTra = khoanGiam?.Loai == LoaiGiam.MienHocPhi ? 0 : 10_000
                        });
                    }
                    if (phieu.ChiTiet.Count == 0) continue;
                    if (!khongNop) NopTien(faker, phieu, keToan, homNay);
                    phieu.CapNhat(homNay);
                    khongNop |= phieu.ConNo > 0; // chưa trả xong phiếu cũ thì chưa nộp phiếu sau
                    db.PhieuHocPhi.Add(phieu);

                    // Mỗi cơ sở có một em đã bị đình chỉ vì nợ lâu.
                    if (i == -2 && khongNop && !coDinhChi && phieu.ConNo > 0 && nhom.Key.TrangThai == TrangThaiHocSinh.DangHoc)
                    {
                        coDinhChi = true;
                        nhom.Key.TrangThai = TrangThaiHocSinh.DinhChi;
                        nhom.Key.LichSuTrangThai.Add(new LichSuTrangThai
                        {
                            TrangThai = TrangThaiHocSinh.DinhChi, CoSoId = coSo.Id, NgayApDung = homNay,
                            LyDo = "Nợ học phí quá 2 tháng", NguoiCapNhat = quanLy
                        });
                    }
                }
            }
            await TaoPhieuHocDuoi(db, coSo.Id, keToan, homNay);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
        }
    }

    /// <summary>Khoảng 8% em được khuyến học một môn, 2% em được miễn học phí mọi môn.</summary>
    private static List<GiamHocPhi> TaoKhoanGiam(Faker faker, List<DangKyHoc> cacMon, NhanSu quanLy)
    {
        var so = faker.Random.Int(1, 100);
        GiamHocPhi Tao(DangKyHoc mon, LoaiGiam loai, short phanTram, string lyDo) => new()
        {
            DangKyHoc = mon, Loai = loai, PhanTram = phanTram, LyDo = lyDo, TuNgay = mon.NgayDangKy, NguoiDuyet = quanLy
        };
        if (so <= 2) return cacMon.Select(x => Tao(x, LoaiGiam.MienHocPhi, 100, "Mồ côi cả bố mẹ")).ToList();
        if (so <= 10) return [Tao(cacMon[0], LoaiGiam.KhuyenHoc, faker.PickRandom<short>(20, 30, 50), faker.PickRandom("Hiếu học", "Có anh chị em cùng học"))];
        return [];
    }

    /// <summary>Phần lớn nộp đủ trong hạn, một số em nộp muộn, nộp một phần hoặc chưa nộp.</summary>
    private static void NopTien(Faker faker, PhieuHocPhi phieu, NhanSu keToan, DateOnly homNay)
    {
        var kieu = faker.Random.Int(1, 100);
        var laThangNay = phieu.Thang == homNay.Month;
        if (kieu > (laThangNay ? 88 : 97)) return; // chưa nộp
        var ngayNop = kieu <= 85 ? phieu.NgayPhatHanh.AddDays(faker.Random.Int(0, 10)) : phieu.HanNop.AddDays(faker.Random.Int(1, 8));
        if (ngayNop > homNay) return;
        phieu.CapNhat(ngayNop); // nộp muộn thì đã mất khuyến học nên phải nộp đủ
        if (phieu.ConNo <= 0) return;
        phieu.ThanhToan.Add(new ThanhToan
        {
            SoTien = kieu is > 80 and <= 85 && (laThangNay || kieu == 81) ? Math.Round(phieu.ConNo / 2, 0) : phieu.ConNo,
            NgayNop = ngayNop,
            HinhThuc = faker.PickRandom(HinhThucThanhToan.TienMat, HinhThucThanhToan.ChuyenKhoan),
            NguoiThu = keToan
        });
    }

    private static async Task TaoPhieuHocDuoi(AppDbContext db, int coSoId, NhanSu keToan, DateOnly homNay)
    {
        var hocDuoi = await db.XepLop.Where(x => x.LopHoc.CoSoId == coSoId && x.LopHoc.HinhThuc == HinhThucLop.HocDuoi)
            .Include(x => x.DangKyHoc).ThenInclude(x => x.HocSinh).OrderBy(x => x.Id).Take(2).ToListAsync();
        foreach (var x in hocDuoi)
        {
            var phieu = new PhieuHocPhi
            {
                SoPhieu = PhieuHocPhiService.TaoSoPhieu(LoaiPhieu.HocDuoi, (short)x.NgayBatDau.Year, (short)x.NgayBatDau.Month, coSoId, x.DangKyHoc.HocSinh.MaHs),
                Loai = LoaiPhieu.HocDuoi,
                HocSinhId = x.DangKyHoc.HocSinhId,
                CoSoId = coSoId,
                Thang = (short)x.NgayBatDau.Month,
                Nam = (short)x.NgayBatDau.Year,
                NgayPhatHanh = x.NgayBatDau,
                HanNop = x.NgayBatDau,
                NguoiLap = keToan,
                ChiTiet = [new ChiTietHocPhi { LopHocId = x.LopHocId, SoBuoi = 4, DonGia = 100_000 }],
                ThanhToan = [new ThanhToan { SoTien = 400_000, NgayNop = x.NgayBatDau, HinhThuc = HinhThucThanhToan.TienMat, NguoiThu = keToan }]
            };
            phieu.CapNhat(homNay);
            db.PhieuHocPhi.Add(phieu);
        }
    }
}
