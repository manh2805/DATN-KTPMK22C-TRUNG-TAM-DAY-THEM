using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>Kiểm thử phân lớp (UC4), quản lý lớp và phân công (UC5).</summary>
[Collection("api")]
public class LopHocTests(MayChuThu may)
{
    private static readonly DateOnly HomNay = NgayGio.HomNay();

    private string Loc(string mon = "TOAN") => $"coSoId={may.CoSo1}&khoi=9&monHocId={may.Mon[mon]}";

    private static Task<HttpResponseMessage> PhanCong(HttpClient client, int lopId, int nhanSuId, string nhiemVu,
        DateOnly tuNgay, DateOnly? denNgay = null) =>
        client.PostAsJsonAsync($"/api/lop-hoc/{lopId}/phan-cong", new { nhanSuId, nhiemVu, tuNgay, denNgay });

    /// <summary>Tạo một giáo viên riêng cho ca kiểm thử, để lịch không đụng ca khác.</summary>
    private async Task<int> GiaoVienMoi(params string[] vaiTro)
    {
        var quanLy = await may.DangNhap("quanly");
        return (await (await quanLy.PostAsJsonAsync("/api/tai-khoan", new
        {
            hoTen = "Giáo viên thử",
            tenDangNhap = $"gvthu{may.SoMoi()}",
            vaiTro = (vaiTro.Length == 0 ? ["GV"] : vaiTro).Select(v => new { maVaiTro = v, coSoId = may.CoSo1 })
        })).DocJson<MatKhauTamDto>()).Id;
    }

    // ----- Phân lớp -----

    [Fact]
    public async Task XepLop_ChuaCoDiem_BiChan()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay));
        var hocSinh = await may.ThemHocSinh(qlcs);
        var phanHoi = await may.XepLop(qlcs, hocSinh.MonDangKy.First(x => x.MonHocId == may.Mon["TOAN"]).Id, lop.Id);
        Assert.Equal(HttpStatusCode.BadRequest, phanHoi.StatusCode);
    }

    [Fact]
    public async Task XepLop_ThanhCong_ChuyenSangDangHoc_RoiDanhSachCho()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay));
        var (hocSinh, dangKy) = await may.ThemHocSinhDaThi(qlcs);
        Assert.Contains(await qlcs.Doc<List<HocSinhChoLopDto>>($"/api/phan-lop/hoc-sinh-cho?{Loc()}"), x => x.HocSinhId == hocSinh.Id);

        var ketQua = await (await may.XepLop(qlcs, dangKy, lop.Id)).DocJson<KetQuaXepLopDto>();
        Assert.Equal(LoaiXepLop.HocChinh, ketQua.Loai);

        Assert.DoesNotContain(await qlcs.Doc<List<HocSinhChoLopDto>>($"/api/phan-lop/hoc-sinh-cho?{Loc()}"), x => x.HocSinhId == hocSinh.Id);
        // Môn Anh chưa có lớp nên vẫn nằm trong danh sách chờ của môn Anh.
        Assert.Contains(await qlcs.Doc<List<HocSinhChoLopDto>>($"/api/phan-lop/hoc-sinh-cho?{Loc("ANH")}"), x => x.HocSinhId == hocSinh.Id);
        Assert.Equal(TrangThaiHocSinh.DangHoc, (await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}")).TrangThai);

        var lopConCho = (await qlcs.Doc<List<LopConChoDto>>($"/api/phan-lop/lop-con-cho?{Loc()}")).Single(x => x.Id == lop.Id);
        Assert.Equal(1, lopConCho.SiSo);
        Assert.Equal(29, lopConCho.ConTrong);

        Assert.Equal(HttpStatusCode.Conflict, (await may.XepLop(qlcs, dangKy, lop.Id)).StatusCode);
    }

    [Fact]
    public async Task XepLop_HaiNguoiCungLay1ChoCuoi_ChiMotNguoiDuoc()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay, siSoToiDa: 1));
        var dangKy = new List<int>();
        for (var i = 0; i < 6; i++) dangKy.Add((await may.ThemHocSinhDaThi(qlcs)).DangKyToan);

        var ketQua = await Task.WhenAll(dangKy.Select(x => may.XepLop(qlcs, x, lop.Id)));
        Assert.Equal(1, ketQua.Count(x => x.IsSuccessStatusCode));
        Assert.Equal(5, ketQua.Count(x => x.StatusCode == HttpStatusCode.Conflict));
    }

    /// <summary>Xếp một học sinh vào lớp đã học 30 ngày, tức là phải học đuổi từ 7 ngày trước.</summary>
    private async Task<(HocSinhChiTietDto HocSinh, int XepLopId)> ThemHocSinhHocDuoi(HttpClient qlcs, int lopId)
    {
        var (hocSinh, dangKy) = await may.ThemHocSinhDaThi(qlcs);
        var xep = await (await may.XepLop(qlcs, dangKy, lopId, HomNay.AddDays(-7))).DocJson<KetQuaXepLopDto>();
        Assert.Equal(LoaiXepLop.HocDuoi, xep.Loai);
        return (hocSinh, xep.XepLopId);
    }

    private static Task<HttpResponseMessage> ChuyenLop(HttpClient client, int xepLopId, int lopHocId, DateOnly ngayChuyen) =>
        client.PostAsJsonAsync($"/api/phan-lop/{xepLopId}/chuyen-lop", new { lopHocId, ngayChuyen });

    [Fact]
    public async Task HocDuoi_GiaoVienXacNhanDat_QuanLyMoiXepVaoLop()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-30), thu: 6));
        (await PhanCong(qlcs, lop.Id, may.NhanSu["giaovien1"], "GiaoVienChinh", HomNay)).EnsureSuccessStatusCode();
        var (hocSinh, xepLopId) = await ThemHocSinhHocDuoi(qlcs, lop.Id);
        var xacNhan = $"/api/lop-hoc/{lop.Id}/hoc-sinh/{xepLopId}/xac-nhan-dat";

        // Học đuổi chưa tính vào sĩ số, nhưng lớp chưa đóng được và chưa xếp vào lớp được.
        Assert.Equal(0, (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lop.Id}")).SiSo);
        Assert.Equal(HttpStatusCode.Conflict, (await qlcs.PostAsync($"/api/lop-hoc/{lop.Id}/dong", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ChuyenLop(qlcs, xepLopId, lop.Id, HomNay)).StatusCode);

        // Quản lý cơ sở và giáo viên không dạy lớp này thì không xác nhận được.
        Assert.Equal(HttpStatusCode.Forbidden, (await qlcs.PostAsync(xacNhan, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await may.DangNhap("giaovien2")).PostAsync(xacNhan, null)).StatusCode);

        var giaoVien = await may.DangNhap("giaovien1");
        (await giaoVien.PostAsync(xacNhan, null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await giaoVien.PostAsync(xacNhan, null)).StatusCode);
        Assert.True((await giaoVien.Doc<List<HocSinhTrongLopDto>>($"/api/lop-hoc/{lop.Id}/hoc-sinh")).Single().DaXacNhanDat);
        var hocDuoi = (await qlcs.Doc<List<HocDuoiDto>>($"/api/phan-lop/hoc-duoi?{Loc()}")).Single(x => x.XepLopId == xepLopId);
        Assert.Equal("giaovien1", hocDuoi.NguoiXacNhanDat);
        Assert.Equal(TrangThaiHocSinh.ChoXepLop, (await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}")).TrangThai);

        // Ngày vào lớp trùng ngày bắt đầu học đuổi thì hai khoảng ngày chồng nhau.
        Assert.Equal(["ngayChuyen"], await (await ChuyenLop(qlcs, xepLopId, lop.Id, HomNay.AddDays(-7))).CacOLoi());
        await (await ChuyenLop(qlcs, xepLopId, lop.Id, HomNay)).DocJson<KetQuaXepLopDto>();

        Assert.Equal(1, (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lop.Id}")).SiSo);
        Assert.Equal(TrangThaiHocSinh.DangHoc, (await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}")).TrangThai);
        var cacLan = await may.TruyVan(db => db.XepLop.Where(x => x.LopHocId == lop.Id).OrderBy(x => x.NgayBatDau).ToListAsync());
        Assert.Equal([HomNay.AddDays(-1), null], cacLan.Select(x => x.NgayKetThuc));
        Assert.Equal(HomNay, cacLan[1].NgayBatDau);
        Assert.Equal(HttpStatusCode.Conflict, (await ChuyenLop(qlcs, xepLopId, lop.Id, HomNay)).StatusCode);
    }

    [Fact]
    public async Task HocDuoiDat_LopDaDu_XepSangLopKhac()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-30), siSoToiDa: 1, thu: 7, gioBatDau: "07:30", gioKetThuc: "10:15"));
        var lopKhac = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-30)));
        (await PhanCong(qlcs, lop.Id, may.NhanSu["quansinh1"], "QuanSinh", HomNay)).EnsureSuccessStatusCode();
        var (_, xepLopId) = await ThemHocSinhHocDuoi(qlcs, lop.Id);
        // Em khác vào học từ đầu nên chiếm chỗ duy nhất.
        (await may.XepLop(qlcs, (await may.ThemHocSinhDaThi(qlcs)).DangKyToan, lop.Id, HomNay.AddDays(-30))).EnsureSuccessStatusCode();
        (await (await may.DangNhap("quansinh1")).PostAsync($"/api/lop-hoc/{lop.Id}/hoc-sinh/{xepLopId}/xac-nhan-dat", null))
            .EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Conflict, (await ChuyenLop(qlcs, xepLopId, lop.Id, HomNay)).StatusCode);
        // Báo lớp đủ thì dòng học đuổi phải còn nguyên.
        Assert.Contains(await qlcs.Doc<List<HocDuoiDto>>($"/api/phan-lop/hoc-duoi?{Loc()}"), x => x.XepLopId == xepLopId);

        await (await ChuyenLop(qlcs, xepLopId, lopKhac.Id, HomNay)).DocJson<KetQuaXepLopDto>();
        Assert.Equal(1, (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lopKhac.Id}")).SiSo);
        Assert.DoesNotContain(await qlcs.Doc<List<HocDuoiDto>>($"/api/phan-lop/hoc-duoi?{Loc()}"), x => x.XepLopId == xepLopId);
    }

    [Fact]
    public async Task ChuyenLop_KetThucLopCuHomTruoc_VaoLopMoi()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lopCu = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-10)));
        var lopMoi = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-30)));
        var lopAnh = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-10), mon: "ANH"));
        var lopTangCuong = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-10), hinhThuc: "TangCuong"));
        var (hocSinh, dangKy) = await may.ThemHocSinhDaThi(qlcs);
        var xep = await (await may.XepLop(qlcs, dangKy, lopCu.Id, HomNay.AddDays(-5))).DocJson<KetQuaXepLopDto>();

        Assert.Equal(HttpStatusCode.Conflict, (await ChuyenLop(qlcs, xep.XepLopId, lopCu.Id, HomNay)).StatusCode);
        Assert.Equal(["lopHocId"], await (await ChuyenLop(qlcs, xep.XepLopId, lopAnh.Id, HomNay)).CacOLoi());
        Assert.Equal(["lopHocId"], await (await ChuyenLop(qlcs, xep.XepLopId, lopTangCuong.Id, HomNay)).CacOLoi());
        Assert.Equal(["ngayChuyen"], await (await ChuyenLop(qlcs, xep.XepLopId, lopMoi.Id, HomNay.AddDays(2))).CacOLoi());

        // Lớp mới đã học hơn 2 tuần nhưng em đã học chính môn này nên không phải học đuổi.
        var ketQua = await (await ChuyenLop(qlcs, xep.XepLopId, lopMoi.Id, HomNay)).DocJson<KetQuaXepLopDto>();
        Assert.Equal(LoaiXepLop.HocChinh, ketQua.Loai);
        Assert.Equal(0, (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lopCu.Id}")).SiSo);
        Assert.Equal(1, (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lopMoi.Id}")).SiSo);
        var cacLop = (await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}")).MonDangKy.Single(x => x.Id == dangKy).Lop;
        Assert.Equal(HomNay.AddDays(-1), cacLop.Single(x => x.LopHocId == lopCu.Id).NgayKetThuc);
        Assert.Equal(HomNay, cacLop.Single(x => x.LopHocId == lopMoi.Id).NgayBatDau);
    }

    [Fact]
    public async Task ChuyenLop_CungLucVaoChoCuoi_ChiMotNguoiDuoc()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lopCu = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-10)));
        var lopMoi = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-10), siSoToiDa: 1));
        var cacLan = new List<int>();
        for (var i = 0; i < 5; i++)
            cacLan.Add((await (await may.XepLop(qlcs, (await may.ThemHocSinhDaThi(qlcs)).DangKyToan, lopCu.Id, HomNay.AddDays(-5)))
                .DocJson<KetQuaXepLopDto>()).XepLopId);

        var ketQua = await Task.WhenAll(cacLan.Select(x => ChuyenLop(qlcs, x, lopMoi.Id, HomNay)));
        Assert.Equal(1, ketQua.Count(x => x.IsSuccessStatusCode));
        Assert.Equal(4, (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lopCu.Id}")).SiSo);
    }

    [Fact]
    public async Task VaoLaiLopCu_PhaiTuNgayHomSau()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay));
        var (_, dangKy) = await may.ThemHocSinhDaThi(qlcs);
        var xep = await (await may.XepLop(qlcs, dangKy, lop.Id)).DocJson<KetQuaXepLopDto>();
        (await qlcs.PostAsJsonAsync($"/api/phan-lop/{xep.XepLopId}/roi-lop", new { ngay = HomNay })).EnsureSuccessStatusCode();

        var cungNgay = await may.XepLop(qlcs, dangKy, lop.Id, HomNay);
        Assert.Equal(["ngayBatDau"], await cungNgay.CacOLoi());
        (await may.XepLop(qlcs, dangKy, lop.Id, HomNay.AddDays(1))).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task RoiLopRoiVaoLopKhac_DaTungHocChinh_KhongPhaiHocDuoi()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lopMoi = await may.ThemLop(qlcs, may.LopMau(HomNay));
        var lopCu = await may.ThemLop(qlcs, may.LopMau(HomNay.AddDays(-30)));
        var (hocSinh, dangKy) = await may.ThemHocSinhDaThi(qlcs);

        var lan1 = await (await may.XepLop(qlcs, dangKy, lopMoi.Id)).DocJson<KetQuaXepLopDto>();
        (await qlcs.PostAsJsonAsync($"/api/phan-lop/{lan1.XepLopId}/roi-lop", new { ngay = HomNay })).EnsureSuccessStatusCode();
        Assert.Equal(TrangThaiHocSinh.ChoXepLop, (await qlcs.Doc<HocSinhChiTietDto>($"/api/hoc-sinh/{hocSinh.Id}")).TrangThai);

        var lan2 = await (await may.XepLop(qlcs, dangKy, lopCu.Id)).DocJson<KetQuaXepLopDto>();
        Assert.Equal(LoaiXepLop.HocChinh, lan2.Loai);
    }

    [Fact]
    public async Task MonLy_XepTheoDiemToan()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lopLy = await may.ThemLop(qlcs, may.LopMau(HomNay, mon: "LY"));
        var hocSinh = await may.ThemHocSinh(qlcs, may.HocSinhMau(mon: ["TOAN", "LY"]));
        var toan = hocSinh.MonDangKy.Single(x => x.MonHocId == may.Mon["TOAN"]).Id;
        var ly = hocSinh.MonDangKy.Single(x => x.MonHocId == may.Mon["LY"]).Id;

        Assert.Equal(HttpStatusCode.BadRequest, (await may.XepLop(qlcs, ly, lopLy.Id)).StatusCode);
        (await qlcs.PutAsJsonAsync("/api/phan-lop/diem-dau-vao", new[] { new { dangKyHocId = toan, diem = 6.25 } })).EnsureSuccessStatusCode();

        var cho = await qlcs.Doc<List<HocSinhChoLopDto>>($"/api/phan-lop/hoc-sinh-cho?{Loc("LY")}");
        var dong = cho.Single(x => x.HocSinhId == hocSinh.Id);
        Assert.Null(dong.DiemDauVao);
        Assert.Equal(6.25m, dong.DiemXepLop);
        Assert.Equal(HttpStatusCode.OK, (await may.XepLop(qlcs, ly, lopLy.Id)).StatusCode);
    }

    [Fact]
    public async Task SuaDiem_NgoaiKhoang_BaoLoi_VaGhiNhatKyKhiSua()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var (_, dangKy) = await may.ThemHocSinhDaThi(qlcs);

        var sai = await qlcs.PutAsJsonAsync("/api/phan-lop/diem-dau-vao", new[] { new { dangKyHocId = dangKy, diem = 11 } });
        Assert.Equal(HttpStatusCode.BadRequest, sai.StatusCode);
        Assert.Equal(["[0].diem"], await sai.CacOLoi());

        (await qlcs.PutAsJsonAsync("/api/phan-lop/diem-dau-vao", new[] { new { dangKyHocId = dangKy, diem = 8 } })).EnsureSuccessStatusCode();
        var nhatKy = await may.TruyVan(db => db.NhatKyThayDoi
            .Where(x => x.TenBang == "dang_ky_hoc" && x.BanGhiId == dangKy).OrderBy(x => x.Id).ToListAsync());
        Assert.Equal(2, nhatKy.Count);
        Assert.Contains("7.5", nhatKy[1].GiaTriCu);
        Assert.Contains("8", nhatKy[1].GiaTriMoi);
        Assert.Equal(may.NhanSu["qlcs1"], nhatKy[1].NguoiSuaId);
    }

    // ----- Lớp học -----

    [Fact]
    public async Task ThemLop_TaoMa_LayDonGiaTuBangGia_TrungThiBao()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay, tenLop: "9A3"));
        Assert.Equal("CS1-9A3-TOAN-2627", lop.MaLop);
        Assert.Equal(50_000, lop.DonGia);

        var trung = await qlcs.PostAsJsonAsync("/api/lop-hoc", may.LopMau(HomNay, tenLop: "9a3"));
        Assert.Equal(HttpStatusCode.Conflict, trung.StatusCode);
        Assert.Equal(["tenLop"], await trung.CacOLoi());
    }

    [Fact]
    public async Task LopPhanHoa_ToiDa15HocSinh_HocPhiToiThieu()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var quaDong = await qlcs.PostAsJsonAsync("/api/lop-hoc", may.LopMau(HomNay, siSoToiDa: 16, hinhThuc: "PhanHoa"));
        Assert.Equal(["siSoToiDa"], await quaDong.CacOLoi());
        var quaRe = await qlcs.PostAsJsonAsync("/api/lop-hoc", may.LopMau(HomNay, siSoToiDa: 15, hinhThuc: "PhanHoa", donGia: 100_000));
        Assert.Equal(["donGia"], await quaRe.CacOLoi());
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay, siSoToiDa: 15, hinhThuc: "PhanHoa"));
        Assert.Equal(120_000, lop.DonGia);
    }

    [Fact]
    public async Task TrungPhong_CungCoSoCungGio_BiChan()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: 3, phong: "A101"));
        var trung = await qlcs.PostAsJsonAsync("/api/lop-hoc",
            may.LopMau(HomNay, thu: 3, gioBatDau: "19:00", gioKetThuc: "21:00", phong: "a101"));
        Assert.Equal(HttpStatusCode.Conflict, trung.StatusCode);
        Assert.Contains(lop.MaLop, await trung.Content.ReadAsStringAsync());

        // Học nối tiếp nhau thì không trùng. Sửa chính lớp đó cũng không tự báo trùng với mình.
        var noiTiep = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: 3, gioBatDau: "19:45", gioKetThuc: "21:00", phong: "A101"));
        Task<HttpResponseMessage> Sua(string gioBatDau) => qlcs.PutAsJsonAsync($"/api/lop-hoc/{noiTiep.Id}", new
        {
            tenLop = noiTiep.TenLop, siSoToiDa = 30, diemChuan = 7, diemQuaKscl = 6, ngayKhaiGiang = HomNay,
            lichHoc = new[] { new { thu = 3, gioBatDau, gioKetThuc = "21:15", phong = "A101" } }
        });
        (await Sua("19:45")).EnsureSuccessStatusCode();
        Assert.Equal(["lichHoc"], await (await Sua("19:30")).CacOLoi());

        // Lớp cũ đóng rồi thì phòng trống trở lại.
        (await qlcs.PostAsync($"/api/lop-hoc/{lop.Id}/dong", null)).EnsureSuccessStatusCode();
        (await Sua("19:30")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task HaiLopCungLucGiuMotPhong_ChiMotLopDuoc()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var ketQua = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => qlcs.PostAsJsonAsync("/api/lop-hoc", may.LopMau(HomNay, phong: "B202"))));
        Assert.Equal(1, ketQua.Count(x => x.IsSuccessStatusCode));
        Assert.Equal(4, ketQua.Count(x => x.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task KhoangDiemDauVao_HienKhiPhanLop_TuPhaiNhoHonDen()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay, diemDauVaoTu: 5, diemDauVaoDen: 7.5m));
        var lopConCho = (await qlcs.Doc<List<LopConChoDto>>($"/api/phan-lop/lop-con-cho?{Loc()}")).Single(x => x.Id == lop.Id);
        Assert.Equal(5m, lopConCho.DiemDauVaoTu);
        Assert.Equal(7.5m, lopConCho.DiemDauVaoDen);

        var nguoc = await qlcs.PostAsJsonAsync("/api/lop-hoc", may.LopMau(HomNay, diemDauVaoTu: 8, diemDauVaoDen: 5));
        Assert.Equal(["diemDauVaoDen"], await nguoc.CacOLoi());
    }

    [Fact]
    public async Task DongLop_ConHocSinhThiKhongDuoc()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var giaoVien = await GiaoVienMoi();
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay));
        (await PhanCong(qlcs, lop.Id, giaoVien, "GiaoVienChinh", HomNay)).EnsureSuccessStatusCode();
        var (_, dangKy) = await may.ThemHocSinhDaThi(qlcs);
        var xep = await (await may.XepLop(qlcs, dangKy, lop.Id)).DocJson<KetQuaXepLopDto>();

        Assert.Equal(HttpStatusCode.Conflict, (await qlcs.PostAsync($"/api/lop-hoc/{lop.Id}/dong", null)).StatusCode);
        (await qlcs.PostAsJsonAsync($"/api/phan-lop/{xep.XepLopId}/roi-lop", new { ngay = HomNay })).EnsureSuccessStatusCode();
        (await qlcs.PostAsync($"/api/lop-hoc/{lop.Id}/dong", null)).EnsureSuccessStatusCode();

        var daDong = await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lop.Id}");
        Assert.Equal(TrangThaiLop.DaDong, daDong.TrangThai);
        Assert.Equal(HomNay, daDong.PhanCong.Single().DenNgay);
    }

    [Fact]
    public async Task PhanCong_TrungLich_BiChan()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var giaoVien = await GiaoVienMoi();
        var lopA = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: 3));
        var lopTrung = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: 3, gioBatDau: "19:00", gioKetThuc: "21:00"));
        var lopKhacThu = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: 4));

        Assert.Equal(HttpStatusCode.NoContent, (await PhanCong(qlcs, lopA.Id, giaoVien, "GiaoVienChinh", HomNay)).StatusCode);
        var trung = await PhanCong(qlcs, lopTrung.Id, giaoVien, "GiaoVienChinh", HomNay);
        Assert.Equal(HttpStatusCode.Conflict, trung.StatusCode);
        Assert.Contains(lopA.MaLop, await trung.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await PhanCong(qlcs, lopKhacThu.Id, giaoVien, "GiaoVienChinh", HomNay)).StatusCode);

        // Đổi lịch lớp khác thứ sang đúng giờ của lớp A thì cũng bị chặn.
        var doiLich = await qlcs.PutAsJsonAsync($"/api/lop-hoc/{lopKhacThu.Id}", new
        {
            tenLop = lopKhacThu.TenLop, siSoToiDa = 30, diemChuan = 7, diemQuaKscl = 6, ngayKhaiGiang = HomNay,
            lichHoc = new[] { new { thu = 3, gioBatDau = "17:00", gioKetThuc = "19:45" } }
        });
        Assert.Equal(HttpStatusCode.Conflict, doiLich.StatusCode);
        Assert.Equal(["lichHoc"], await doiLich.CacOLoi());
    }

    [Fact]
    public async Task DayThay_ChiXetNgayDayThay()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var chinh = await GiaoVienMoi();
        var thay = await GiaoVienMoi();
        var thu = (short)QuyDinh.LayThu(HomNay.AddDays(1));
        // Lớp học hai buổi: ngày mai và ngày kia. Người dạy thay bận buổi ngày kia ở lớp khác.
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: thu));
        var thuSau = (short)QuyDinh.LayThu(HomNay.AddDays(2));
        (await qlcs.PutAsJsonAsync($"/api/lop-hoc/{lop.Id}", new
        {
            tenLop = lop.TenLop, siSoToiDa = 30, diemChuan = 7, diemQuaKscl = 6, ngayKhaiGiang = HomNay,
            lichHoc = new[] { thu, thuSau }.Select(t => new { thu = t, gioBatDau = "17:00", gioKetThuc = "19:45" })
        })).EnsureSuccessStatusCode();
        var lopKhac = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: thuSau));
        (await PhanCong(qlcs, lop.Id, chinh, "GiaoVienChinh", HomNay)).EnsureSuccessStatusCode();
        (await PhanCong(qlcs, lopKhac.Id, thay, "GiaoVienChinh", HomNay)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.BadRequest, (await PhanCong(qlcs, lop.Id, thay, "GiaoVienDayThay", HomNay)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await PhanCong(qlcs, lop.Id, thay, "GiaoVienDayThay", HomNay.AddDays(2), HomNay.AddDays(2))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await PhanCong(qlcs, lop.Id, thay, "GiaoVienDayThay", HomNay.AddDays(1), HomNay.AddDays(1))).StatusCode);
    }

    [Fact]
    public async Task PhanCong_DungVaiTro_MotGiaoVienChinh()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: 5));
        // Quản sinh không có vai trò giáo viên.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await PhanCong(qlcs, lop.Id, may.NhanSu["quansinh1"], "GiaoVienChinh", HomNay)).StatusCode);

        (await PhanCong(qlcs, lop.Id, await GiaoVienMoi(), "GiaoVienChinh", HomNay)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict,
            (await PhanCong(qlcs, lop.Id, await GiaoVienMoi(), "GiaoVienChinh", HomNay)).StatusCode);

        // Kết thúc phân công cũ rồi đổi giáo viên chính.
        var cu = (await qlcs.Doc<LopHocChiTietDto>($"/api/lop-hoc/{lop.Id}")).PhanCong.Single();
        (await qlcs.PostAsJsonAsync($"/api/lop-hoc/{lop.Id}/phan-cong/{cu.Id}/ket-thuc", new { ngay = HomNay })).EnsureSuccessStatusCode();
        (await PhanCong(qlcs, lop.Id, await GiaoVienMoi("GV", "QS"), "GiaoVienChinh", HomNay.AddDays(1))).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task GiaoVien_ChiThayLopDuocPhanCong()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lopCuaMinh = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: 7));
        var lopKhac = await may.ThemLop(qlcs, may.LopMau(HomNay, thu: 7));
        (await PhanCong(qlcs, lopCuaMinh.Id, may.NhanSu["giaovien2"], "GiaoVienChinh", HomNay)).EnsureSuccessStatusCode();

        var giaoVien = await may.DangNhap("giaovien2");
        var danhSach = await giaoVien.Doc<TrangKetQua<LopHocDongDto>>("/api/lop-hoc");
        Assert.Equal(lopCuaMinh.Id, danhSach.DuLieu.Single().Id);
        Assert.Equal(HttpStatusCode.NotFound, (await giaoVien.GetAsync($"/api/lop-hoc/{lopKhac.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await giaoVien.GetAsync($"/api/lop-hoc/{lopCuaMinh.Id}/hoc-sinh")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await giaoVien.PostAsync($"/api/lop-hoc/{lopCuaMinh.Id}/dong", null)).StatusCode);
    }

    [Fact]
    public async Task SuaLop_KhongGiamSiSoDuoiSoDangHoc()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var lop = await may.ThemLop(qlcs, may.LopMau(HomNay, siSoToiDa: 2));
        for (var i = 0; i < 2; i++)
            (await may.XepLop(qlcs, (await may.ThemHocSinhDaThi(qlcs)).DangKyToan, lop.Id)).EnsureSuccessStatusCode();
        var phanHoi = await qlcs.PutAsJsonAsync($"/api/lop-hoc/{lop.Id}", new
        {
            tenLop = lop.TenLop, siSoToiDa = 1, diemChuan = 7, diemQuaKscl = 6, ngayKhaiGiang = HomNay,
            lichHoc = new[] { new { thu = 2, gioBatDau = "17:00", gioKetThuc = "19:45" } }
        });
        Assert.Equal(["siSoToiDa"], await phanHoi.CacOLoi());
    }
}
