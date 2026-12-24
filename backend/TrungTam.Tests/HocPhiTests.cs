using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>Kiểm thử lập phiếu học phí (UC10), thu tiền, học đuổi và quyết toán (UC11).</summary>
[Collection("api")]
public class HocPhiTests(MayChuThu may)
{
    private static readonly DateOnly HomNay = NgayGio.HomNay();

    // Dùng tháng trước để mọi buổi học đã xác định, hôm nay là ngày nào cũng được.
    private static readonly DateOnly Thang = NgayGio.DauThang(HomNay.Year, HomNay.Month).AddMonths(-1);

    /// <summary>Lớp có đúng số buổi này trong tháng trước, học các ngày 1, 2, 3...</summary>
    private async Task<(int LopId, List<int> HocSinhIds)> LopCoBuoi(int soBuoi, int soHocSinh)
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(Thang, soHocSinh);
        await may.TruyVan(async db =>
        {
            await db.LichHoc.Where(x => x.LopHocId == lopId).ExecuteDeleteAsync();
            await db.BuoiHoc.Where(x => x.LopHocId == lopId).ExecuteDeleteAsync();
            for (var i = 0; i < soBuoi; i++)
                db.BuoiHoc.Add(new BuoiHoc { LopHocId = lopId, Ngay = Thang.AddDays(i), GioBatDau = new(5, 0), GioKetThuc = new(6, 0) });
            return await db.SaveChangesAsync();
        });
        return (lopId, hs);
    }

    private object KyPhieu(params int[] hocSinhIds) =>
        new { coSoId = may.CoSo1, thang = Thang.Month, nam = Thang.Year, hocSinhIds = hocSinhIds.Length == 0 ? null : hocSinhIds };

    private async Task<PhieuHocPhiDto> PhatHanh(HttpClient keToan, int hocSinhId)
    {
        (await keToan.PostAsJsonAsync("/api/hoc-phi/phieu-thang/phat-hanh", KyPhieu(hocSinhId))).EnsureSuccessStatusCode();
        return (await keToan.Doc<HocPhiHocSinhDto>($"/api/hoc-phi/hoc-sinh/{hocSinhId}")).Phieu.First(x => x.Loai == LoaiPhieu.HangThang);
    }

    private static Task<HttpResponseMessage> Nop(HttpClient keToan, int phieuId, decimal soTien, DateOnly? ngay = null) =>
        keToan.PostAsJsonAsync($"/api/hoc-phi/phieu/{phieuId}/thu-tien", new { soTien, ngayNop = ngay ?? HomNay, hinhThuc = "ChuyenKhoan" });

    /// <summary>Giả lập phiếu đã phát hành từ trước và hết hạn hôm qua.</summary>
    private Task<int> ChoQuaHan(int phieuId, int soNgay = 1) => may.TruyVan(db => db.PhieuHocPhi.Where(x => x.Id == phieuId)
        .ExecuteUpdateAsync(x => x.SetProperty(p => p.HanNop, HomNay.AddDays(-soNgay)).SetProperty(p => p.NgayPhatHanh, HomNay.AddDays(-soNgay - 10))));

    private async Task DuyetGiam(int hocSinhId, string loai, int phanTram)
    {
        var dangKyHocId = await may.TruyVan(db => db.DangKyHoc.Where(x => x.HocSinhId == hocSinhId && x.MonHocId == may.Mon["TOAN"])
            .Select(x => x.Id).SingleAsync());
        (await (await may.DangNhap("qlcs1")).PostAsJsonAsync("/api/hoc-phi/giam",
            new { dangKyHocId, loai, phanTram, lyDo = "Hoàn cảnh khó khăn", tuNgay = Thang })).EnsureSuccessStatusCode();
    }

    private async Task NghiHan(int hocSinhId, DateOnly ngay) =>
        (await (await may.DangNhap("qlcs1")).PostAsJsonAsync($"/api/hoc-sinh/{hocSinhId}/trang-thai",
            new { trangThai = "NghiHan", ngayApDung = ngay, lyDo = "Chuyển nhà" })).EnsureSuccessStatusCode();

    // ----- UC10 -----

    [Fact]
    public async Task LapPhieu_TinhDungTien_ChayLaiKhongTinhHaiLan()
    {
        var (lopId, hs) = await LopCoBuoi(8, 3);
        await DuyetGiam(hs[1], "KhuyenHoc", 50);
        await DuyetGiam(hs[2], "MienHocPhi", 100);
        var keToan = await may.DangNhap("ketoan1");

        var xemTruoc = (await (await keToan.PostAsJsonAsync("/api/hoc-phi/phieu-thang/xem-truoc", KyPhieu())).DocJson<List<PhieuHocPhiDto>>())
            .ToDictionary(x => x.HocSinhId);
        Assert.Equal((410_000m, 210_000m, 0m), (xemTruoc[hs[0]].TongTien, xemTruoc[hs[1]].TongTien, xemTruoc[hs[2]].TongTien));
        Assert.False(await may.TruyVan(db => db.PhieuHocPhi.AnyAsync(x => x.HocSinhId == hs[0]))); // xem trước thì chưa lưu

        Assert.Equal(3, await (await keToan.PostAsJsonAsync("/api/hoc-phi/phieu-thang/phat-hanh", KyPhieu([.. hs]))).DocJson<int>());
        Assert.Equal(0, await (await keToan.PostAsJsonAsync("/api/hoc-phi/phieu-thang/phat-hanh", KyPhieu([.. hs]))).DocJson<int>());
        var phieuMien = (await keToan.Doc<HocPhiHocSinhDto>($"/api/hoc-phi/hoc-sinh/{hs[2]}")).Phieu.Single();
        Assert.Equal(TrangThaiPhieu.DaNop, phieuMien.TrangThai);
        Assert.Equal(lopId, phieuMien.ChiTiet.Single().LopHocId);
    }

    [Fact]
    public async Task LapPhieu_VaoGiuaThang_ChuyenLopSauKhiCoPhieu()
    {
        var (lopA, hs) = await LopCoBuoi(10, 1);
        var (lopB, _) = await LopCoBuoi(10, 0);
        // Em vào lớp từ ngày 7 nên còn 4 buổi.
        await may.TruyVan(db => db.XepLop.Where(x => x.LopHocId == lopA).ExecuteUpdateAsync(x => x.SetProperty(p => p.NgayBatDau, Thang.AddDays(6))));
        var keToan = await may.DangNhap("ketoan1");
        var phieu = await PhatHanh(keToan, hs[0]);
        Assert.Equal((4, 210_000m), (phieu.ChiTiet.Single().SoBuoi, phieu.TongTien));

        // Chuyển sang lớp khác cùng môn thì không bị tính tiền thêm lần nữa.
        var qlcs = await may.DangNhap("qlcs1");
        var xepLopId = await may.TruyVan(db => db.XepLop.Where(x => x.LopHocId == lopA).Select(x => x.Id).SingleAsync());
        (await qlcs.PostAsJsonAsync($"/api/phan-lop/{xepLopId}/chuyen-lop", new { lopHocId = lopB, ngayChuyen = Thang.AddDays(8) })).EnsureSuccessStatusCode();
        Assert.Equal(210_000, (await PhatHanh(keToan, hs[0])).TongTien);
    }

    [Fact]
    public async Task DieuChinh_PhaiCoLyDo_CoLuuVet()
    {
        var (_, hs) = await LopCoBuoi(8, 1);
        var keToan = await may.DangNhap("ketoan1");
        var phieu = await PhatHanh(keToan, hs[0]);
        var url = $"/api/hoc-phi/phieu/{phieu.Id}/dieu-chinh";
        await keToan.PutAsJsonAsync(url, new { soTien = -50_000, lyDo = "" }).PhaiLoi(HttpStatusCode.BadRequest);
        phieu = await (await keToan.PutAsJsonAsync(url, new { soTien = -50_000, lyDo = "Trung tâm nghỉ một buổi" })).DocJson<PhieuHocPhiDto>();
        Assert.Equal(360_000, phieu.TongTien);
        Assert.True(await may.TruyVan(db => db.NhatKyThayDoi.AnyAsync(x => x.TenBang == "phieu_hoc_phi" && x.BanGhiId == phieu.Id)));

        (await Nop(keToan, phieu.Id, 360_000)).EnsureSuccessStatusCode();
        await keToan.PutAsJsonAsync(url, new { soTien = -100_000, lyDo = "Nhầm" }).PhaiLoi(HttpStatusCode.BadRequest, "đã nộp");
    }

    [Fact]
    public async Task PhanQuyen_HocPhi()
    {
        var (_, hs) = await LopCoBuoi(1, 1);
        var phieu = await PhatHanh(await may.DangNhap("ketoan1"), hs[0]);
        await Nop(await may.DangNhap("qlcs1"), phieu.Id, 1000).PhaiLoi(HttpStatusCode.Forbidden);
        await (await may.DangNhap("giaovien1")).GetAsync($"/api/hoc-phi/phieu/{phieu.Id}").PhaiLoi(HttpStatusCode.Forbidden);
        await (await may.DangNhap("qlcs2")).GetAsync($"/api/hoc-phi/phieu/{phieu.Id}").PhaiLoi(HttpStatusCode.Forbidden);
        await (await may.DangNhap("ketoan1")).PostAsJsonAsync("/api/hoc-phi/phieu-thang/phat-hanh",
            new { coSoId = may.CoSo2, thang = Thang.Month, nam = Thang.Year }).PhaiLoi(HttpStatusCode.Forbidden);
        Assert.Equal(phieu.Id, (await (await may.DangNhap("qlcs1")).Doc<PhieuHocPhiDto>($"/api/hoc-phi/phieu/{phieu.Id}")).Id);
    }

    // ----- UC11 -----

    [Fact]
    public async Task ThuTien_QuaHanMatKhuyenHoc_NhapMuonLanNopTrongHanThiDuocXetLai()
    {
        var (_, hs) = await LopCoBuoi(8, 1);
        await DuyetGiam(hs[0], "KhuyenHoc", 50);
        var keToan = await may.DangNhap("ketoan1");
        var phieu = await PhatHanh(keToan, hs[0]);
        await Nop(keToan, phieu.Id, 0).PhaiLoi(HttpStatusCode.BadRequest);
        await Nop(keToan, phieu.Id, 300_000).PhaiLoi(HttpStatusCode.BadRequest, "còn nợ 210");
        await ChoQuaHan(phieu.Id);

        // Chỉ cần xem lại phiếu là khuyến học đã bị bỏ.
        phieu = await keToan.Doc<PhieuHocPhiDto>($"/api/hoc-phi/phieu/{phieu.Id}");
        Assert.Equal((true, 410_000m), (phieu.MatKhuyenHoc, phieu.ConNo));

        // Phụ huynh chuyển khoản đủ trong hạn, hôm nay kế toán mới nhập.
        var ketQua = await (await Nop(keToan, phieu.Id, 210_000, phieu.HanNop)).DocJson<KetQuaThuTienDto>();
        Assert.Equal((false, 0m, TrangThaiPhieu.DaNop), (ketQua.Phieu.MatKhuyenHoc, ketQua.Phieu.ConNo, ketQua.Phieu.TrangThai));
    }

    [Fact]
    public async Task HaiKeToanCungThu_KhongThuThua()
    {
        var (_, hs) = await LopCoBuoi(8, 1);
        var keToan = await may.DangNhap("ketoan1");
        var phieu = await PhatHanh(keToan, hs[0]);
        var ketQua = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Nop(keToan, phieu.Id, 410_000)));
        Assert.Equal(1, ketQua.Count(x => x.IsSuccessStatusCode));
        Assert.Equal(410_000, await may.TruyVan(db => db.ThanhToan.Where(x => x.PhieuHocPhiId == phieu.Id).SumAsync(x => x.SoTien)));
    }

    [Fact]
    public async Task NoQuaHaiThang_DinhChi_NopDuThiHocLai()
    {
        var (_, hs) = await LopCoBuoi(8, 1);
        var keToan = await may.DangNhap("ketoan1");
        var phieu = await PhatHanh(keToan, hs[0]);
        await ChoQuaHan(phieu.Id, soNgay: 70);
        var url = $"/api/hoc-phi/cong-no?coSoId={may.CoSo1}&noQuaHaiThang=true&tuKhoa={phieu.MaHs}";
        Assert.Equal(410_000, Assert.Single((await keToan.Doc<TrangKetQua<CongNoDto>>(url)).DuLieu).TongNo);

        (await (await may.DangNhap("qlcs1")).PostAsJsonAsync($"/api/hoc-sinh/{hs[0]}/trang-thai",
            new { trangThai = "DinhChi", ngayApDung = HomNay, lyDo = "Nợ học phí quá 2 tháng" })).EnsureSuccessStatusCode();
        Assert.False((await (await Nop(keToan, phieu.Id, 200_000)).DocJson<KetQuaThuTienDto>()).DaMoDinhChi);
        Assert.True((await (await Nop(keToan, phieu.Id, 210_000)).DocJson<KetQuaThuTienDto>()).DaMoDinhChi);
        Assert.Equal(TrangThaiHocSinh.DangHoc, (await keToan.Doc<HocPhiHocSinhDto>($"/api/hoc-phi/hoc-sinh/{hs[0]}")).TrangThai);
    }

    [Fact]
    public async Task ThuTien_PhieuCuTruoc()
    {
        var (lopId, hs) = await LopCoBuoi(8, 1);
        var keToan = await may.DangNhap("ketoan1");
        var phieuCu = await PhatHanh(keToan, hs[0]);
        await may.TruyVan(async db =>
        {
            db.BuoiHoc.Add(new BuoiHoc { LopHocId = lopId, Ngay = Thang.AddMonths(1), GioBatDau = new(5, 0), GioKetThuc = new(6, 0) });
            return await db.SaveChangesAsync();
        });
        (await keToan.PostAsJsonAsync("/api/hoc-phi/phieu-thang/phat-hanh",
            new { coSoId = may.CoSo1, thang = HomNay.Month, nam = HomNay.Year, hocSinhIds = hs })).EnsureSuccessStatusCode();
        var phieuMoi = (await keToan.Doc<HocPhiHocSinhDto>($"/api/hoc-phi/hoc-sinh/{hs[0]}")).Phieu.Single(x => x.Id != phieuCu.Id);
        Assert.Equal((60_000m, 410_000m), (phieuMoi.TongTien, phieuMoi.NoThangTruoc));
        await Nop(keToan, phieuMoi.Id, 60_000).PhaiLoi(HttpStatusCode.Conflict, "thu phiếu đó trước");
    }

    [Theory]
    [InlineData(true, 1_350_000)]  // đã nộp đủ: trả 7 buổi x 50.000 và cọc 1.000.000
    [InlineData(false, 690_000)]   // chưa nộp 660.000: trừ vào tiền hoàn 350.000 rồi trừ cọc 310.000
    public async Task QuyetToan_NghiHanGiuaThang_13BuoiDaHoc6(bool daNop, decimal phaiTra)
    {
        var (_, hs) = await LopCoBuoi(13, 1);
        var keToan = await may.DangNhap("ketoan1");
        var phieu = await PhatHanh(keToan, hs[0]);
        if (daNop) (await Nop(keToan, phieu.Id, 660_000)).EnsureSuccessStatusCode();
        var url = $"/api/hoc-phi/quyet-toan/{hs[0]}";
        await keToan.PostAsync(url, null).PhaiLoi(HttpStatusCode.BadRequest, "nghỉ hẳn");
        await NghiHan(hs[0], Thang.AddDays(5));

        var xemTruoc = await keToan.Doc<QuyetToanDto>(url);
        Assert.Equal((350_000m, phaiTra, 0m), (xemTruoc.TongHoan, xemTruoc.TraPhuHuynh, xemTruoc.ConPhaiNop));
        Assert.Contains(await keToan.Doc<List<QuyetToanDto>>($"/api/hoc-phi/quyet-toan?coSoId={may.CoSo1}"), x => x.HocSinhId == hs[0]);
        Assert.False(await may.TruyVan(db => db.HoanHocPhi.AnyAsync(x => x.PhieuHocPhiId == phieu.Id))); // xem trước không lưu

        Assert.Equal(phaiTra, (await (await keToan.PostAsync(url, null)).DocJson<QuyetToanDto>()).TraPhuHuynh);
        var (coc, hoan, thuCoc, thuHoan) = await may.TruyVan(async db => (
            await db.DatCoc.SingleAsync(x => x.HocSinhId == hs[0]),
            await db.HoanHocPhi.SingleAsync(x => x.PhieuHocPhiId == phieu.Id),
            await db.ThanhToan.Where(x => x.DatCoc!.HocSinhId == hs[0]).SumAsync(x => x.SoTien),
            await db.ThanhToan.Where(x => x.HoanHocPhi!.PhieuHocPhiId == phieu.Id).SumAsync(x => x.SoTien)));
        Assert.Equal(phaiTra, coc.SoTienTra + hoan.SoTienTra);
        Assert.Equal((coc.SoTien, hoan.SoTien), (coc.SoTienTra + thuCoc, hoan.SoTienTra + thuHoan));
        Assert.Equal(0, (await keToan.Doc<HocPhiHocSinhDto>($"/api/hoc-phi/hoc-sinh/{hs[0]}")).TongNo);
        await keToan.PostAsync(url, null).PhaiLoi(HttpStatusCode.BadRequest, "không còn khoản nào");
    }

    [Fact]
    public async Task QuyetToan_DuocGiam_HoanTheoDonGiaSauGiam()
    {
        var (_, hs) = await LopCoBuoi(13, 1);
        await DuyetGiam(hs[0], "KhuyenHoc", 20);
        var keToan = await may.DangNhap("ketoan1");
        var phieu = await PhatHanh(keToan, hs[0]);
        (await Nop(keToan, phieu.Id, phieu.TongTien)).EnsureSuccessStatusCode();
        await NghiHan(hs[0], Thang.AddDays(5));
        Assert.Equal(7 * 40_000, (await keToan.Doc<QuyetToanDto>($"/api/hoc-phi/quyet-toan/{hs[0]}")).TongHoan);
    }

    [Fact]
    public async Task HocDuoi_ThuTruoc_HocXongTinhLaiTheoSoEmCoMat()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var gv = await may.DangNhap("giaovien1");
        var keToan = await may.DangNhap("ketoan1");
        var (lopChinh, _) = await may.TaoLopCoHocSinh(HomNay.AddDays(-40), 0);
        var (lopDuoi, _) = await may.TaoLopCoHocSinh(HomNay.AddDays(-9), 0,
            may.LopMau(HomNay.AddDays(-9), hinhThuc: "HocDuoi", thu: 8, gioBatDau: "06:00", gioKetThuc: "06:30"));
        var hs = new List<int>();
        var lanDuoi = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            var (hocSinh, dangKy) = await may.ThemHocSinhDaThi(qlcs);
            (await may.XepLop(qlcs, dangKy, lopChinh, HomNay.AddDays(-8))).EnsureSuccessStatusCode();
            lanDuoi.Add((await (await may.XepLop(qlcs, dangKy, lopDuoi, HomNay.AddDays(-8))).DocJson<KetQuaXepLopDto>()).XepLopId);
            hs.Add(hocSinh.Id);
        }

        var phieu = await (await keToan.PostAsJsonAsync("/api/hoc-phi/phieu-hoc-duoi",
            new { hocSinhId = hs[0], lopHocId = lopDuoi, soBuoi = 3 })).DocJson<PhieuHocPhiDto>();
        Assert.Equal(300_000, phieu.TongTien); // 3 em nên 100.000 một buổi
        (await Nop(keToan, phieu.Id, 300_000)).EnsureSuccessStatusCode();

        // Buổi 1 chỉ em đầu có mặt (120.000), buổi 2 em đầu vắng, buổi 3 đủ 3 em (100.000).
        var coMat = new[] { new[] { true, false, false }, [false, true, true], [true, true, true] };
        for (var b = 0; b < 3; b++)
        {
            var buoiId = await may.ThemBuoi(gv, lopDuoi, HomNay.AddDays(b - 5));
            (await gv.PutAsJsonAsync($"/api/buoi-hoc/{buoiId}/diem-danh",
                hs.Select((id, i) => new { hocSinhId = id, trangThai = coMat[b][i] ? "CoMat" : "Nghi" }))).EnsureSuccessStatusCode();
        }

        var url = $"/api/hoc-phi/phieu/{phieu.Id}/hoc-duoi/{lopDuoi}/tinh-lai";
        Assert.Equal(80_000, (await keToan.Doc<TinhLaiHocDuoiDto>(url)).ThuaTien);
        await keToan.PostAsync(url, null).PhaiLoi(HttpStatusCode.BadRequest, "chưa học đuổi xong");
        (await gv.PostAsync($"/api/lop-hoc/{lopDuoi}/hoc-sinh/{lanDuoi[0]}/xac-nhan-dat", null)).EnsureSuccessStatusCode();
        var ketQua = await (await keToan.PostAsync(url, null)).DocJson<TinhLaiHocDuoiDto>();
        Assert.Equal((220_000m, 80_000m, 0m, 0m), (ketQua.Phieu.TongTien, ketQua.ThuaTien, ketQua.ThieuTien, ketQua.Phieu.ConNo));
        await keToan.PostAsync(url, null).PhaiLoi(HttpStatusCode.Conflict);
    }
}
