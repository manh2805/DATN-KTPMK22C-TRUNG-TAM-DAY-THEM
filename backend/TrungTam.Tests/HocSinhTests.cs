using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

[Collection("api")]
public class HocSinhTests(MayChuThu may)
{
    [Fact]
    public async Task LapHoSo_QuanSinhCungLamDuoc_VaDuocCapMa()
    {
        var quanSinh = await may.DangNhap("quansinh1");
        var a = await may.ThemHocSinh(quanSinh);
        var b = await may.ThemHocSinh(quanSinh);

        Assert.Matches(@"^HS\d{5}$", a.MaHs);
        Assert.NotEqual(a.MaHs, b.MaHs);
        Assert.Equal(TrangThaiHocSinh.ChoXepLop, a.TrangThai);
        Assert.Equal(1_000_000, a.DatCoc.Single().SoTien);
        Assert.Single(a.LichSu);
    }

    [Fact]
    public async Task LapHoSo_ThieuToan_BaoLoiTaiOMonHoc()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var phanHoi = await qlcs.PostAsJsonAsync("/api/hoc-sinh", may.HocSinhMau(mon: ["VAN", "ANH"]));
        Assert.Equal(HttpStatusCode.BadRequest, phanHoi.StatusCode);
        Assert.Equal(["monHocIds"], await phanHoi.CacOLoi());
    }

    [Fact]
    public async Task LapHoSo_DuLieuSai_BaoLoiTungO()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var phanHoi = await qlcs.PostAsJsonAsync("/api/hoc-sinh", new
        {
            hoTen = "",
            khoi = 13,
            coSoId = may.CoSo1,
            phuHuynh = new[] { new { hoTen = "A", soDienThoai = "12345", quanHe = "Bo" } },
            monHocIds = new[] { may.Mon["TOAN"] }
        });
        var cacO = await phanHoi.CacOLoi();
        Assert.Contains("hoTen", cacO);
        Assert.Contains("khoi", cacO);
        Assert.Contains("phuHuynh[0].soDienThoai", cacO);
    }

    [Fact]
    public async Task LapHoSo_TrungTenVaSoDienThoai_CanhBao_XacNhanThiVanLuu()
    {
        var qlcs = await may.DangNhap("qlcs1");
        await may.ThemHocSinh(qlcs, may.HocSinhMau("Trùng Hồ Sơ", "0900111222"));

        var lan2 = await qlcs.PostAsJsonAsync("/api/hoc-sinh", may.HocSinhMau("trùng hồ sơ", "0900111222"));
        Assert.Equal(HttpStatusCode.Conflict, lan2.StatusCode);

        var lan3 = await qlcs.PostAsJsonAsync("/api/hoc-sinh", new
        {
            hoTen = "Trùng Hồ Sơ",
            khoi = 9,
            coSoId = may.CoSo1,
            phuHuynh = new[] { new { hoTen = "Phụ huynh mẫu", soDienThoai = "0900111222", quanHe = "Me" } },
            monHocIds = new[] { may.Mon["TOAN"], may.Mon["ANH"] },
            xacNhanTrung = true
        });
        Assert.Equal(HttpStatusCode.Created, lan3.StatusCode);
    }

    [Fact]
    public async Task AnhChiEm_DungChungMotPhuHuynh()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var anh = await may.ThemHocSinh(qlcs, may.HocSinhMau("Người Anh", "0900333444"));
        var em = await may.ThemHocSinh(qlcs, may.HocSinhMau("Người Em", "0900333444"));
        Assert.Equal(anh.PhuHuynh.Single().Id, em.PhuHuynh.Single().Id);
    }

    [Fact]
    public async Task SuaHoSo_ThayPhuHuynh()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var hocSinh = await may.ThemHocSinh(qlcs);
        var me = hocSinh.PhuHuynh.Single();

        async Task Sua(params object[] phuHuynh) =>
            (await qlcs.PutAsJsonAsync($"/api/hoc-sinh/{hocSinh.Id}", new { hoTen = "Tên Đã Sửa", khoi = 9, phuHuynh }))
            .EnsureSuccessStatusCode();

        // Đổi số của mẹ, thêm bố.
        await Sua(new { id = me.Id, hoTen = me.HoTen, soDienThoai = "0900555666", quanHe = "Me" },
            new { hoTen = "Bố mẫu", soDienThoai = "0900555777", quanHe = "Bo" });
        var lan1 = await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}");
        Assert.Equal("Tên Đã Sửa", lan1.HoTen);
        Assert.Equal(["0900555666", "0900555777"], lan1.PhuHuynh.Select(x => x.SoDienThoai).Order());

        // Gửi lại bố không kèm id và bỏ mẹ.
        await Sua(new { hoTen = "Bố mẫu", soDienThoai = "0900555777", quanHe = "Bo" });
        var lan2 = await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}");
        Assert.Equal(QuanHe.Bo, lan2.PhuHuynh.Single().QuanHe);
    }

    [Fact]
    public async Task CoSoKhac_KhongXemKhongSuaDuoc()
    {
        var qlcs1 = await may.DangNhap("qlcs1");
        var hocSinh = await may.ThemHocSinh(qlcs1);

        var qlcs2 = await may.DangNhap("qlcs2");
        Assert.Equal(HttpStatusCode.NotFound, (await qlcs2.GetAsync($"/api/hoc-sinh/{hocSinh.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await qlcs2.PostAsJsonAsync("/api/hoc-sinh", may.HocSinhMau(coSoId: may.CoSo1))).StatusCode);
        var danhSach = await qlcs2.Doc<TrangKetQua<HocSinhDongDto>>("/api/hoc-sinh");
        Assert.DoesNotContain(danhSach.DuLieu, x => x.CoSoId == may.CoSo1);

        // Quản lý trung tâm xem được nhưng không lập hồ sơ.
        var quanLy = await may.DangNhap("quanly");
        Assert.Equal(HttpStatusCode.OK, (await quanLy.GetAsync($"/api/hoc-sinh/{hocSinh.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await quanLy.PostAsJsonAsync("/api/hoc-sinh", may.HocSinhMau())).StatusCode);

        var giaoVien = await may.DangNhap("giaovien1");
        Assert.Equal(HttpStatusCode.Forbidden, (await giaoVien.GetAsync("/api/hoc-sinh")).StatusCode);
    }

    [Fact]
    public async Task NghiHan_KetThucLop_CocChoKeToanQuyetToan()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(NgayGio.HomNay()));
        var (hocSinh, dangKy) = await may.ThemHocSinhDaThi(qlcs);
        await (await may.XepLop(qlcs, dangKy, lop.Id)).DocJson<KetQuaXepLopDto>();

        var ketQua = await (await qlcs.PostAsJsonAsync($"/api/hoc-sinh/{hocSinh.Id}/trang-thai",
            new { trangThai = "NghiHan", ngayApDung = NgayGio.HomNay(), lyDo = "Chuyển nhà" })).DocJson<KetQuaDoiTrangThaiDto>();
        Assert.Equal(1_000_000, ketQua.TienCocChoQuyetToan);

        var chiTiet = await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}");
        Assert.Equal(TrangThaiHocSinh.NghiHan, chiTiet.TrangThai);
        Assert.Null(chiTiet.DatCoc.Single().NgayTra);
        Assert.All(chiTiet.MonDangKy, x => Assert.Equal(TrangThaiDangKy.DaDung, x.TrangThai));
        Assert.All(chiTiet.MonDangKy.SelectMany(x => x.Lop), x => Assert.NotNull(x.NgayKetThuc));
        Assert.Equal(0, (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lop.Id}")).SiSo);
        Assert.Equal([TrangThaiHocSinh.ChoXepLop, TrangThaiHocSinh.DangHoc, TrangThaiHocSinh.NghiHan],
            chiTiet.LichSu.Select(x => x.TrangThai));
    }

    [Fact]
    public async Task DinhChi_GiuChoTrongLop_KhongXepLopMoi_RoiHocLai()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(NgayGio.HomNay()));
        var lopAnh = await may.ThemLop(qlcs, may.LopMau(NgayGio.HomNay(), mon: "ANH"));
        var (hocSinh, dangKy) = await may.ThemHocSinhDaThi(qlcs);
        var anh = hocSinh.MonDangKy.Single(x => x.MonHocId == may.Mon["ANH"]).Id;
        (await qlcs.PutAsJsonAsync("/api/phan-lop/diem-dau-vao", new[] { new { dangKyHocId = anh, diem = 7 } })).EnsureSuccessStatusCode();
        (await may.XepLop(qlcs, dangKy, lop.Id)).EnsureSuccessStatusCode();
        Task<HttpResponseMessage> DoiTrangThai(string trangThai) =>
            qlcs.PostAsJsonAsync($"/api/hoc-sinh/{hocSinh.Id}/trang-thai",
                new { trangThai, ngayApDung = NgayGio.HomNay(), lyDo = "Nợ học phí quá 2 tháng" });

        (await DoiTrangThai("DinhChi")).EnsureSuccessStatusCode();
        Assert.Equal(1, (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lop.Id}")).SiSo);
        Assert.Equal(HttpStatusCode.BadRequest, (await may.XepLop(qlcs, anh, lopAnh.Id)).StatusCode);

        (await DoiTrangThai("DangHoc")).EnsureSuccessStatusCode();
        (await may.XepLop(qlcs, anh, lopAnh.Id)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task NghiHanRoiHocLai()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var hocSinh = await may.ThemHocSinh(qlcs);
        async Task DoiTrangThai(string trangThai) =>
            (await qlcs.PostAsJsonAsync($"/api/hoc-sinh/{hocSinh.Id}/trang-thai",
                new { trangThai, ngayApDung = NgayGio.HomNay(), lyDo = "Thử" })).EnsureSuccessStatusCode();

        await DoiTrangThai("NghiHan");
        await DoiTrangThai("ChoXepLop");
        (await qlcs.PostAsJsonAsync($"/api/hoc-sinh/{hocSinh.Id}/mon-hoc", new { monHocId = may.Mon["TOAN"] })).EnsureSuccessStatusCode();

        var chiTiet = await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}");
        Assert.Equal(TrangThaiHocSinh.ChoXepLop, chiTiet.TrangThai);
        Assert.Equal(TrangThaiDangKy.DangKy, chiTiet.MonDangKy.Single(x => x.MonHocId == may.Mon["TOAN"]).TrangThai);
    }

    [Fact]
    public async Task ChuyenCoSo_CoSoMoiThayHocSinhChoXepLop()
    {
        var qlcs1 = await may.DangNhap("qlcs1");
        var (hocSinh, _) = await may.ThemHocSinhDaThi(qlcs1);
        (await qlcs1.PostAsJsonAsync($"/api/hoc-sinh/{hocSinh.Id}/trang-thai", new
        {
            trangThai = "ChuyenCoSo", ngayApDung = NgayGio.HomNay(), lyDo = "Gần nhà hơn", coSoMoiId = may.CoSo2
        })).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await qlcs1.GetAsync($"/api/hoc-sinh/{hocSinh.Id}")).StatusCode);
        var qlcs2 = await may.DangNhap("qlcs2");
        var cho = await qlcs2.Doc<List<HocSinhChoLopDto>>(
            $"/api/phan-lop/hoc-sinh-cho?coSoId={may.CoSo2}&khoi=9&monHocId={may.Mon["TOAN"]}");
        Assert.Contains(cho, x => x.HocSinhId == hocSinh.Id && x.DiemXepLop == 7.5m);
    }

    [Fact]
    public async Task DatCocLan2_BiChan()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var hocSinh = await may.ThemHocSinh(qlcs);
        var phanHoi = await qlcs.PostAsJsonAsync($"/api/hoc-sinh/{hocSinh.Id}/dat-coc",
            new { soTien = 500_000, ngayNop = NgayGio.HomNay(), hinhThuc = "TienMat" });
        Assert.Equal(HttpStatusCode.Conflict, phanHoi.StatusCode);
    }

    [Fact]
    public async Task TimKiem_TheoTenVaSoDienThoai()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var hocSinh = await may.ThemHocSinh(qlcs, may.HocSinhMau("Đặng Tìm Kiếm", "0900777888"));
        foreach (var tuKhoa in new[] { "tìm kiếm", "0900777888", hocSinh.MaHs })
        {
            var ketQua = await qlcs.Doc<TrangKetQua<HocSinhDongDto>>($"/api/hoc-sinh?tuKhoa={Uri.EscapeDataString(tuKhoa)}");
            Assert.Equal(hocSinh.Id, ketQua.DuLieu.Single().Id);
        }
    }

    [Fact]
    public async Task ThemHocSinhCungLuc_MaKhongTrung()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var ds = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => may.ThemHocSinh(qlcs)));
        Assert.Equal(10, ds.Select(x => x.MaHs).Distinct().Count());
        Assert.Equal(10, await may.TruyVan(db => db.HocSinh.CountAsync(x => ds.Select(d => d.Id).Contains(x.Id))));
    }
}
