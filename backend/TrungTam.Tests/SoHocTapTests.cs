using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>Kiểm thử buổi học, điểm danh (UC6), kết quả buổi học (UC7), khảo sát (UC8), sổ tháng (UC9).</summary>
[Collection("api")]
public class SoHocTapTests(MayChuThu may)
{
    private static readonly DateOnly HomNay = NgayGio.HomNay();

    // Các ca về sổ tháng dùng tháng trước, để hôm nay là ngày nào thì kết quả cũng như nhau.
    private static readonly DateOnly DauThangTruoc = NgayGio.DauThang(HomNay.Year, HomNay.Month).AddMonths(-1);
    private static string DuongDanSo(int lopId) => $"/api/lop-hoc/{lopId}/so-hoc-tap/{DauThangTruoc.Year}/{DauThangTruoc.Month}";

    private static async Task DiemDanh(HttpClient gv, int buoiId, params (int HocSinhId, string TrangThai)[] ds) =>
        (await gv.PutAsJsonAsync($"/api/buoi-hoc/{buoiId}/diem-danh",
            ds.Select(x => new { hocSinhId = x.HocSinhId, trangThai = x.TrangThai }))).EnsureSuccessStatusCode();

    private static Task<HttpResponseMessage> NhapDiem(HttpClient gv, int buoiId, params (int HocSinhId, double Diem)[] ds) =>
        gv.PutAsJsonAsync($"/api/buoi-hoc/{buoiId}/ket-qua", ds.Select(x => new { hocSinhId = x.HocSinhId, diemKiemTra = x.Diem }));

    // ----- Buổi học -----

    [Fact]
    public async Task MoLop_TuTaoBuoiTheoLich_ChayLaiKhongTrung()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var khaiGiang = HomNay.AddMonths(1);
        khaiGiang = new DateOnly(khaiGiang.Year, khaiGiang.Month, 1);
        var lop = await may.ThemLop(qlcs, may.LopMau(khaiGiang, thu: 3));
        var url = $"/api/lop-hoc/{lop.Id}/buoi-hoc?thang={khaiGiang.Month}&nam={khaiGiang.Year}";
        var buoi = await qlcs.Doc<List<BuoiHocDto>>(url);
        Assert.InRange(buoi.Count, 4, 5);
        Assert.All(buoi, x => Assert.Equal(DayOfWeek.Tuesday, x.Ngay.DayOfWeek));

        await qlcs.PostAsJsonAsync("/api/buoi-hoc/tao-theo-lich", new { coSoId = may.CoSo1, thang = khaiGiang.Month, nam = khaiGiang.Year });
        Assert.Equal(buoi.Count, (await qlcs.Doc<List<BuoiHocDto>>(url)).Count);
    }

    [Fact]
    public async Task DoiLichLop_BuoiChuaHocDoiTheo_BuoiBuGiuNguyen()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var khaiGiang = NgayGio.DauThang(HomNay.Year, HomNay.Month).AddMonths(1);
        dynamic mau = may.LopMau(khaiGiang, thu: 3);
        var lop = await may.ThemLop(qlcs, (object)mau);
        var buoiBu = await may.ThemBuoi(qlcs, lop.Id, khaiGiang.AddDays(9));

        (await qlcs.PutAsJsonAsync($"/api/lop-hoc/{lop.Id}", (object)new
        {
            mau.tenLop, mau.siSoToiDa, mau.diemChuan, mau.diemQuaKscl, mau.ngayKhaiGiang,
            lichHoc = new[] { new { thu = 4, gioBatDau = "18:00", gioKetThuc = "20:00", phong = $"P{may.SoMoi()}" } }
        })).EnsureSuccessStatusCode();

        var buoi = await qlcs.Doc<List<BuoiHocDto>>($"/api/lop-hoc/{lop.Id}/buoi-hoc?thang={khaiGiang.Month}&nam={khaiGiang.Year}");
        Assert.Contains(buoi, x => x.Id == buoiBu);
        Assert.All(buoi.Where(x => x.Id != buoiBu), x => Assert.Equal(DayOfWeek.Wednesday, x.Ngay.DayOfWeek));
        Assert.InRange(buoi.Count, 5, 6);
    }

    // ----- UC6 -----

    [Fact]
    public async Task DiemDanh_ThieuHocSinh_KhongLuu()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(HomNay.AddDays(-3), 2);
        var gv = await may.DangNhap("giaovien1");
        var buoiId = await may.ThemBuoi(gv, lopId, HomNay);
        await gv.PutAsJsonAsync($"/api/buoi-hoc/{buoiId}/diem-danh", new[] { new { hocSinhId = hs[0], trangThai = "CoMat" } })
            .PhaiLoi(HttpStatusCode.BadRequest, "Còn 1 học sinh chưa điểm danh");
        Assert.Equal(0, await may.TruyVan(db => db.DiemDanh.CountAsync(x => x.BuoiHocId == buoiId)));
    }

    [Fact]
    public async Task DiemDanh_NguoiKhongPhuTrach_BiChan()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(HomNay.AddDays(-3), 1);
        var buoiId = await may.ThemBuoi(await may.DangNhap("giaovien1"), lopId, HomNay);
        var duLieu = new[] { new { hocSinhId = hs[0], trangThai = "CoMat" } };
        foreach (var (ten, ma) in new[] { ("giaovien2", HttpStatusCode.Forbidden), ("qlcs1", HttpStatusCode.Forbidden), ("ketoan1", HttpStatusCode.Forbidden) })
            await (await may.DangNhap(ten)).PutAsJsonAsync($"/api/buoi-hoc/{buoiId}/diem-danh", duLieu).PhaiLoi(ma);

        // Quản lý cơ sở xem được, giáo viên lớp khác và quản lý cơ sở khác không thấy.
        Assert.False((await (await may.DangNhap("qlcs1")).Doc<BangDiemDanhDto>($"/api/buoi-hoc/{buoiId}/diem-danh")).DuocSua);
        await (await may.DangNhap("giaovien2")).GetAsync($"/api/buoi-hoc/{buoiId}/diem-danh").PhaiLoi(HttpStatusCode.NotFound);
        await (await may.DangNhap("qlcs2")).GetAsync($"/api/buoi-hoc/{buoiId}/diem-danh").PhaiLoi(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DiemDanh_HocBuPhaiCoNguoiDay()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(HomNay.AddDays(-3), 1);
        var gv = await may.DangNhap("giaovien1");
        var buoiId = await may.ThemBuoi(gv, lopId, HomNay);
        var url = $"/api/buoi-hoc/{buoiId}/diem-danh";
        var thieu = await gv.PutAsJsonAsync(url, new[] { new { hocSinhId = hs[0], trangThai = "HocBu", ngayHocBu = HomNay } });
        Assert.Contains("nguoiDayBuId", await thieu.CacOLoi());

        var bang = await (await gv.PutAsJsonAsync(url, new[]
        {
            new { hocSinhId = hs[0], trangThai = "HocBu", ngayHocBu = HomNay, nguoiDayBuId = may.NhanSu["giaovien2"] }
        })).DocJson<BangDiemDanhDto>();
        Assert.Equal("giaovien2", Assert.Single(bang.HocSinh).NguoiDayBu);
    }

    [Fact]
    public async Task HocSinhTamNghi_KhongCoTrongDanhSachDiemDanh()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(HomNay.AddDays(-5), 2);
        var qlcs = await may.DangNhap("qlcs1");
        (await qlcs.PostAsJsonAsync($"/api/hoc-sinh/{hs[0]}/trang-thai",
            new { trangThai = "TamNghi", ngayApDung = HomNay, lyDo = "Ốm dài ngày" })).EnsureSuccessStatusCode();
        var gv = await may.DangNhap("giaovien1");
        var homQua = await gv.Doc<BangDiemDanhDto>($"/api/buoi-hoc/{await may.ThemBuoi(gv, lopId, HomNay.AddDays(-1))}/diem-danh");
        var homNay = await gv.Doc<BangDiemDanhDto>($"/api/buoi-hoc/{await may.ThemBuoi(gv, lopId, HomNay)}/diem-danh");
        Assert.Equal(2, homQua.HocSinh.Count);
        Assert.Equal(hs[1], Assert.Single(homNay.HocSinh).HocSinhId);
    }

    // ----- UC7 -----

    [Fact]
    public async Task KetQua_TuGhiLoiDiemThap_LanHaiTrongThangBaoQuanLy()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(DauThangTruoc, 1);
        var gv = await may.DangNhap("giaovien1");
        var buoi1 = await may.ThemBuoi(gv, lopId, DauThangTruoc.AddDays(2));
        var buoi2 = await may.ThemBuoi(gv, lopId, DauThangTruoc.AddDays(4));
        await DiemDanh(gv, buoi1, (hs[0], "CoMat"));
        await DiemDanh(gv, buoi2, (hs[0], "CoMat"));

        var lan1 = (await (await NhapDiem(gv, buoi1, (hs[0], 3))).DocJson<BangKetQuaDto>()).HocSinh[0];
        Assert.Single(lan1.LoaiLoiIds);
        Assert.True(lan1.CanGoiPhuHuynh);
        Assert.False(lan1.BaoQuanLy);

        var lan2 = (await (await NhapDiem(gv, buoi2, (hs[0], 2))).DocJson<BangKetQuaDto>()).HocSinh[0];
        Assert.True(lan2.BaoQuanLy);
        Assert.Equal(2.5m, lan2.DiemTrungBinhThang);

        // Sửa điểm lên cao thì lỗi tự ghi mất đi, và lần sửa được ghi vào nhật ký.
        var daSua = (await (await NhapDiem(gv, buoi2, (hs[0], 8))).DocJson<BangKetQuaDto>()).HocSinh[0];
        Assert.Empty(daSua.LoaiLoiIds);
        Assert.False(daSua.CanGoiPhuHuynh);
        Assert.True(await may.TruyVan(db => db.NhatKyThayDoi.AnyAsync(x => x.TenBang == "ket_qua_buoi_hoc"
            && x.NguoiSuaId == may.NhanSu["giaovien1"])));
    }

    [Fact]
    public async Task KetQua_DiemKhongHopLe_BaoTaiO()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(HomNay.AddDays(-3), 1);
        var gv = await may.DangNhap("giaovien1");
        var buoiId = await may.ThemBuoi(gv, lopId, HomNay);
        await NhapDiem(gv, buoiId, (hs[0], 8)).PhaiLoi(HttpStatusCode.BadRequest, "chưa điểm danh");
        await DiemDanh(gv, buoiId, (hs[0], "CoMat"));
        Assert.Contains((await (await NhapDiem(gv, buoiId, (hs[0], 11))).CacOLoi()), x => x.Contains("iemKiemTra"));
    }

    [Fact]
    public async Task DoiCoMatThanhNghi_XoaKetQua()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(HomNay.AddDays(-3), 1);
        var gv = await may.DangNhap("giaovien1");
        var buoiId = await may.ThemBuoi(gv, lopId, HomNay);
        await DiemDanh(gv, buoiId, (hs[0], "CoMat"));
        (await NhapDiem(gv, buoiId, (hs[0], 2))).EnsureSuccessStatusCode();
        await DiemDanh(gv, buoiId, (hs[0], "Nghi"));
        Assert.Equal(0, await may.TruyVan(db => db.KetQuaBuoiHoc.CountAsync(x => x.DiemDanh.BuoiHocId == buoiId)));
        Assert.Equal(0, await may.TruyVan(db => db.LoiBuoiHoc.CountAsync(x => x.DiemDanh.BuoiHocId == buoiId)));
    }

    // ----- UC8 -----

    [Fact]
    public async Task Kscl_DatMotLanLaDat_LanBonChiConEmChuaDat()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(HomNay.AddDays(-14), 2);
        var qlcs = await may.DangNhap("qlcs1");
        var gv = await may.DangNhap("giaovien1");
        var chuong = await (await qlcs.PostAsJsonAsync("/api/chuong",
            new { monHocId = may.Mon["TOAN"], khoi = 9, thuTu = 90, tenChuong = "Chương thử" })).DocJson<ChuongDto>();

        // Em 0 đạt ngay lần 1; em 1 thi ba lần đều chưa đạt.
        BangKsclDto bang = null!;
        for (var lan = 1; lan <= 4; lan++)
        {
            bang = await (await gv.PostAsJsonAsync($"/api/lop-hoc/{lopId}/kscl",
                new { chuongId = chuong.Id, ngayThi = HomNay.AddDays(lan - 8) })).DocJson<BangKsclDto>();
            Assert.Equal(lan, bang.LanThi);
            if (lan == 4) break;
            (await gv.PutAsJsonAsync($"/api/kscl/{bang.Id}/diem", new object[]
            {
                new { hocSinhId = hs[0], diem = lan == 1 ? 6.0 : 4.0 }, new { hocSinhId = hs[1], diem = 5.0 }
            })).EnsureSuccessStatusCode();
        }
        Assert.Equal(hs[1], Assert.Single(bang.HocSinh).HocSinhId);

        await gv.PutAsJsonAsync($"/api/kscl/{bang.Id}/diem", new[] { new { hocSinhId = hs[1], vang = false } })
            .PhaiLoi(HttpStatusCode.BadRequest, "hoặc chọn Vắng");
        bang = await (await gv.PutAsJsonAsync($"/api/kscl/{bang.Id}/diem", new[] { new { hocSinhId = hs[1], vang = true } }))
            .DocJson<BangKsclDto>();
        Assert.True(bang.HocSinh[0].Vang);

        var tong = (await qlcs.Doc<List<KsclChuongDto>>($"/api/lop-hoc/{lopId}/kscl")).Single(x => x.ChuongId == chuong.Id);
        Assert.Equal((1, 1), (tong.SoDat, tong.SoChuaDat));
        Assert.Equal([2, 2, 2, 1], tong.LanThi.Select(x => x.SoHocSinh));
    }

    // ----- UC9 -----

    [Fact]
    public async Task SoThang_ThieuDuLieuKhongChot_ChotRoiKhoa_MoLaiCoLyDo()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(DauThangTruoc, 2);
        var gv = await may.DangNhap("giaovien1");
        var url = DuongDanSo(lopId);
        var buoi1 = await may.ThemBuoi(gv, lopId, DauThangTruoc.AddDays(2));
        var buoi2 = await may.ThemBuoi(gv, lopId, DauThangTruoc.AddDays(4));
        await DiemDanh(gv, buoi1, (hs[0], "CoMat"), (hs[1], "CoMat"));
        await NhapDiem(gv, buoi1, (hs[0], 9), (hs[1], 4));

        // Buổi 2 chưa điểm danh.
        Assert.Equal(buoi2, Assert.Single((await gv.Doc<SoHocTapDto>(url)).BuoiThieu).Id);
        await gv.PostAsync($"{url}/chot", null).PhaiLoi(HttpStatusCode.BadRequest, "Còn buổi chưa học");
        await DiemDanh(gv, buoi2, (hs[0], "CoMat"), (hs[1], "Nghi"));
        await NhapDiem(gv, buoi2, (hs[0], 8));

        var so = await gv.Doc<SoHocTapDto>(url);
        Assert.Empty(so.BuoiThieu);
        Assert.Equal((8.5m, 0, (short?)1), (so.HocSinh[0].DiemTrungBinh, so.HocSinh[0].SoBuoiNghi, so.HocSinh[0].XepHang));
        Assert.Equal((4m, 1, (short?)2), (so.HocSinh[1].DiemTrungBinh, so.HocSinh[1].SoBuoiNghi, so.HocSinh[1].XepHang));

        // Em tiếp thu chậm phải có nhận xét, giải pháp và trao đổi với phụ huynh.
        await gv.PutAsJsonAsync(url, new[] { new { hocSinhId = hs[0], mucTiepThu = "Nhanh" }, new { hocSinhId = hs[1], mucTiepThu = "Cham" } });
        await gv.PostAsync($"{url}/chot", null).PhaiLoi(HttpStatusCode.BadRequest, "nhận xét và giải pháp");
        await gv.PutAsJsonAsync(url, new[] { new { hocSinhId = hs[1], mucTiepThu = "Cham", nhanXet = "Yếu phần căn bậc hai", giaiPhap = "Học thêm" } });
        await gv.PostAsync($"{url}/chot", null).PhaiLoi(HttpStatusCode.BadRequest, "phụ huynh");
        await gv.PutAsJsonAsync(url, new[]
        {
            new { hocSinhId = hs[1], mucTiepThu = "Cham", nhanXet = "Yếu phần căn bậc hai", giaiPhap = "Học thêm", lyDoKhongLienLac = "Gọi 3 lần không nghe" }
        });
        so = await (await gv.PostAsync($"{url}/chot", null)).DocJson<SoHocTapDto>();
        Assert.Equal((TrangThaiSo.DaChot, "giaovien1"), (so.TrangThai, so.NguoiChot));

        // Đã chốt thì không sửa điểm, điểm danh, đánh giá.
        await NhapDiem(gv, buoi1, (hs[0], 5)).PhaiLoi(HttpStatusCode.Conflict, "đã chốt");
        await gv.PutAsJsonAsync(url, new[] { new { hocSinhId = hs[0], mucTiepThu = "Cham" } }).PhaiLoi(HttpStatusCode.Conflict);
        await (await may.DangNhap("qlcs1")).PostAsJsonAsync($"/api/lop-hoc/{lopId}/buoi-hoc",
            new { ngay = DauThangTruoc.AddDays(6), gioBatDau = "08:00", gioKetThuc = "09:00" }).PhaiLoi(HttpStatusCode.Conflict);

        await gv.PostAsJsonAsync($"{url}/mo-lai", new { lyDo = "" }).PhaiLoi(HttpStatusCode.BadRequest);
        so = await (await gv.PostAsJsonAsync($"{url}/mo-lai", new { lyDo = "Nhập nhầm điểm" })).DocJson<SoHocTapDto>();
        Assert.Equal(TrangThaiSo.DangLap, so.TrangThai);
        (await NhapDiem(gv, buoi1, (hs[0], 5))).EnsureSuccessStatusCode();
        var nhatKy = await may.TruyVan(db => db.NhatKyThayDoi.Where(x => x.TenBang == "so_hoc_tap").Select(x => x.GiaTriMoi).ToListAsync());
        Assert.Contains(nhatKy, x => x!.Contains("Nhập nhầm điểm"));
    }

    [Fact]
    public async Task ChotSoVaSuaDiemCungLuc_KhongLechSoLieu()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(DauThangTruoc, 1);
        var gv = await may.DangNhap("giaovien1");
        var url = DuongDanSo(lopId);
        var buoiId = await may.ThemBuoi(gv, lopId, DauThangTruoc.AddDays(2));
        await DiemDanh(gv, buoiId, (hs[0], "CoMat"));
        await NhapDiem(gv, buoiId, (hs[0], 9));
        await gv.PutAsJsonAsync(url, new[] { new { hocSinhId = hs[0], mucTiepThu = "Nhanh" } });

        await Task.WhenAll(gv.PostAsync($"{url}/chot", null), NhapDiem(gv, buoiId, (hs[0], 6)));

        var diemHienTai = await may.TruyVan(db => db.KetQuaBuoiHoc.Where(x => x.DiemDanh.BuoiHocId == buoiId).Select(x => x.DiemKiemTra).SingleAsync());
        Assert.Equal(diemHienTai, (await gv.Doc<SoHocTapDto>(url)).HocSinh[0].DiemTrungBinh);
    }

    // ----- Lớp học đuổi -----

    [Fact]
    public async Task LopHocDuoi_NhanEmHocDuoi_DatRoiVaoLopChinh()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var (lopChinh, _) = await may.TaoLopCoHocSinh(HomNay.AddDays(-40), 1);
        var (lopDuoi, _) = await may.TaoLopCoHocSinh(HomNay.AddDays(-5), 0,
            may.LopMau(HomNay.AddDays(-5), hinhThuc: "HocDuoi", thu: 8, gioBatDau: "06:00", gioKetThuc: "06:30"));
        var (hocSinh, dangKy) = await may.ThemHocSinhDaThi(qlcs);

        await may.XepLop(qlcs, dangKy, lopDuoi).PhaiLoi(HttpStatusCode.BadRequest, "không cần học đuổi");
        var lanChinh = await (await may.XepLop(qlcs, dangKy, lopChinh, HomNay.AddDays(-3))).DocJson<KetQuaXepLopDto>();
        Assert.Equal(LoaiXepLop.HocDuoi, lanChinh.Loai);
        var lanDuoi = await (await may.XepLop(qlcs, dangKy, lopDuoi, HomNay.AddDays(-3))).DocJson<KetQuaXepLopDto>();

        // Em có tên ở lớp học đuổi, chưa có tên ở lớp chính.
        var gv = await may.DangNhap("giaovien1");
        var diemDanhDuoi = await gv.Doc<BangDiemDanhDto>($"/api/buoi-hoc/{await may.ThemBuoi(gv, lopDuoi, HomNay)}/diem-danh");
        var diemDanhChinh = await gv.Doc<BangDiemDanhDto>($"/api/buoi-hoc/{await may.ThemBuoi(gv, lopChinh, HomNay)}/diem-danh");
        Assert.Contains(diemDanhDuoi.HocSinh, x => x.HocSinhId == hocSinh.Id);
        Assert.DoesNotContain(diemDanhChinh.HocSinh, x => x.HocSinhId == hocSinh.Id);

        // Giáo viên lớp học đuổi xác nhận đạt thì quản lý chuyển được vào lớp chính.
        (await gv.PostAsync($"/api/lop-hoc/{lopDuoi}/hoc-sinh/{lanDuoi.XepLopId}/xac-nhan-dat", null)).EnsureSuccessStatusCode();
        (await qlcs.PostAsJsonAsync($"/api/phan-lop/{lanChinh.XepLopId}/chuyen-lop", new { lopHocId = lopChinh, ngayChuyen = HomNay }))
            .EnsureSuccessStatusCode();
        Assert.Equal(HomNay.AddDays(-1), await may.TruyVan(db => db.XepLop.Where(x => x.Id == lanDuoi.XepLopId).Select(x => x.NgayKetThuc).SingleAsync()));
    }
}
