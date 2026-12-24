using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>Kiểm thử chấm công (UC15), tính lương và chốt kỳ lương (UC16).</summary>
[Collection("luong")]
public class LuongTests(MayChuThuLuong may)
{
    // Dùng tháng trước vì tháng chưa kết thúc thì không duyệt công được.
    private static readonly DateOnly Thang = NgayGio.DauThang(NgayGio.HomNay().Year, NgayGio.HomNay().Month).AddMonths(-1);

    private static DateOnly Ngay(int ngay) => Thang.AddDays(ngay - 1);

    /// <summary>Một cơ sở mới có đủ người làm việc, để các ca kiểm thử không dùng chung kỳ lương.</summary>
    private record CoSoThu(int Id, Dictionary<string, int> NhanSu, HttpClient QuanLy, HttpClient KeToan)
    {
        public string Loc => $"coSoId={Id}&thang={Thang.Month}&nam={Thang.Year}";
        public object Ky(string? lyDo = null) => new { coSoId = Id, thang = Thang.Month, nam = Thang.Year, lyDo };
        public Task<BangCongDto> Cong() => QuanLy.Doc<BangCongDto>($"/api/cham-cong?{Loc}");
        public Task<BangLuongThangDto> Bang() => KeToan.Doc<BangLuongThangDto>($"/api/luong/bang?{Loc}");
        public Task<HttpResponseMessage> Duyet() => QuanLy.PostAsJsonAsync("/api/cham-cong/duyet", Ky());
        public Task<HttpResponseMessage> Chot() => KeToan.PostAsJsonAsync("/api/luong/chot", Ky());
    }

    private async Task<CoSoThu> TaoCoSo()
    {
        var so = may.SoMoi();
        var (coSoId, nhanSu) = await may.TruyVan(async db =>
        {
            var vaiTro = await db.VaiTro.ToDictionaryAsync(x => x.MaVaiTro);
            var matKhau = BCrypt.Net.BCrypt.HashPassword(MayChuThu.MatKhau, workFactor: 4);
            var coSo = new CoSo { MaCoSo = $"L{so}", TenCoSo = $"Cơ sở lương {so}" };
            db.CoSo.Add(coSo);
            foreach (var (ten, ma) in new[] { ("ql", MaVaiTro.QuanLyCoSo), ("kt", MaVaiTro.KeToan), ("gva", MaVaiTro.GiaoVien),
                ("gvb", MaVaiTro.GiaoVien), ("qs", MaVaiTro.QuanSinh) })
                db.NhanSu.Add(new NhanSu
                {
                    HoTen = $"{ten}{so}", TenDangNhap = $"{ten}{so}", MatKhau = matKhau, PhaiDoiMatKhau = false,
                    VaiTro = [new NhanSuVaiTro { VaiTro = vaiTro[ma], CoSo = coSo }]
                });
            await db.SaveChangesAsync();
            return (coSo.Id, await db.NhanSu.Where(x => x.VaiTro.Any(v => v.CoSoId == coSo.Id))
                .ToDictionaryAsync(x => x.TenDangNhap[..^so.ToString().Length], x => x.Id));
        });
        return new CoSoThu(coSoId, nhanSu, await may.DangNhap($"ql{so}"), await may.DangNhap($"kt{so}"));
    }

    private Task<HttpClient> DangNhap(CoSoThu coSo, string vai) => may.TruyVan(db =>
        db.NhanSu.Where(x => x.Id == coSo.NhanSu[vai]).Select(x => x.TenDangNhap).SingleAsync()).ContinueWith(x => may.DangNhap(x.Result)).Unwrap();

    /// <summary>Lớp có gva dạy, qs quản sinh từ đầu tháng và các buổi đã điểm danh vào những ngày này.</summary>
    private Task<int> TaoLop(CoSoThu coSo, params int[] cacNgay) => may.TruyVan(async db =>
    {
        var so = may.SoMoi();
        var lop = new LopHoc
        {
            MaLop = $"LL{so}", TenLop = $"9L{so}", CoSoId = coSo.Id, MonHocId = may.Mon["TOAN"], Khoi = 9, NamHoc = "2026-2027",
            SiSoToiDa = 20, DiemChuan = 7, DiemQuaKscl = 6, DonGia = 50_000, NgayKhaiGiang = Thang,
            PhanCong =
            [
                new PhanCong { NhanSuId = coSo.NhanSu["gva"], NhiemVu = NhiemVu.GiaoVienChinh, TuNgay = Thang },
                new PhanCong { NhanSuId = coSo.NhanSu["qs"], NhiemVu = NhiemVu.QuanSinh, TuNgay = Thang }
            ]
        };
        db.LopHoc.Add(lop);
        await db.SaveChangesAsync();
        db.BuoiHoc.AddRange(cacNgay.Select(x => Buoi(lop.Id, x)));
        await db.SaveChangesAsync();
        return lop.Id;
    });

    private static BuoiHoc Buoi(int lopId, int ngay, TrangThaiBuoi trangThai = TrangThaiBuoi.DaHoc) =>
        new() { LopHocId = lopId, Ngay = Ngay(ngay), GioBatDau = new(8, 0), GioKetThuc = new(10, 0), TrangThai = trangThai };

    private Task<int> Them(object dong) => may.TruyVan(db =>
    {
        db.Add(dong);
        return db.SaveChangesAsync();
    });

    private Task<HttpResponseMessage> DatMuc(CoSoThu coSo, int lopId, string vai, LoaiCong loai, decimal donGia, int tuNgay = 1) =>
        coSo.QuanLy.PutAsJsonAsync("/api/luong/muc", new[]
        {
            new { nhanSuId = coSo.NhanSu[vai], lopHocId = lopId, loai = loai.ToString(), donGia, apDungTu = Ngay(tuNgay) }
        });

    private async Task DatMucCaLop(CoSoThu coSo, int lopId)
    {
        (await DatMuc(coSo, lopId, "gva", LoaiCong.DayChinh, 500_000)).EnsureSuccessStatusCode();
        (await DatMuc(coSo, lopId, "qs", LoaiCong.QuanSinh, 120_000)).EnsureSuccessStatusCode();
    }

    // ----- UC15 -----

    [Fact]
    public async Task TaoCong_TheoBuoiDaDiemDanh_VaPhanCong()
    {
        var coSo = await TaoCoSo();
        var lopId = await TaoLop(coSo, 2, 9, 16);
        await Them(Buoi(lopId, 23, TrangThaiBuoi.ChuaHoc));

        var bang = await coSo.Cong();
        Assert.Equal(TrangThaiKyLuong.DangChamCong, bang.Ky.TrangThai);
        Assert.Equal(6, bang.Cong.Count);
        Assert.Equal(3, bang.Cong.Count(x => x.NhanSuId == coSo.NhanSu["gva"] && x.Loai == LoaiCong.DayChinh));
        Assert.Equal(3, bang.Cong.Count(x => x.NhanSuId == coSo.NhanSu["qs"] && x.Loai == LoaiCong.QuanSinh));

        // Mở lại nhiều lần không tạo trùng, đổi phân công thì công đổi theo.
        await may.TruyVan(db => db.PhanCong.Where(x => x.LopHocId == lopId && x.NhiemVu == NhiemVu.QuanSinh)
            .ExecuteUpdateAsync(x => x.SetProperty(p => p.DenNgay, Ngay(10))));
        bang = await coSo.Cong();
        Assert.Equal(3 + 2, bang.Cong.Count);
    }

    [Fact]
    public async Task TaoCong_DayThay_KhongTinhChoGiaoVienChinh()
    {
        var coSo = await TaoCoSo();
        var lopId = await TaoLop(coSo, 2, 9);
        await Them(new PhanCong
        {
            LopHocId = lopId, NhanSuId = coSo.NhanSu["gvb"], NhiemVu = NhiemVu.GiaoVienDayThay, TuNgay = Ngay(9), DenNgay = Ngay(9)
        });

        var giaoVien = (await coSo.Cong()).Cong.Where(x => x.Loai != LoaiCong.QuanSinh).ToList();
        Assert.Equal([(Ngay(2), coSo.NhanSu["gva"], LoaiCong.DayChinh), (Ngay(9), coSo.NhanSu["gvb"], LoaiCong.DayThay)],
            giaoVien.Select(x => (x.Ngay, x.NhanSuId, x.Loai)));
    }

    [Fact]
    public async Task TaoCong_DayBu_MotBuoiMotCong_DuNhieuEm()
    {
        var coSo = await TaoCoSo();
        var lopId = await TaoLop(coSo, 2);
        var quanLy = await may.DangNhap("qlcs1");
        var (hs1, hs2) = ((await may.ThemHocSinh(quanLy)).Id, (await may.ThemHocSinh(quanLy)).Id);
        await may.TruyVan(async db =>
        {
            var buoi = await db.BuoiHoc.SingleAsync(x => x.LopHocId == lopId);
            foreach (var hs in new[] { hs1, hs2 })
                db.DiemDanh.Add(new DiemDanh
                {
                    BuoiHocId = buoi.Id, HocSinhId = hs, TrangThai = TrangThaiDiemDanh.HocBu, LyDoNghi = "Ốm", NgayHocBu = Ngay(5),
                    NguoiDayBuId = coSo.NhanSu["gvb"]
                });
            return await db.SaveChangesAsync();
        });

        var dayBu = Assert.Single((await coSo.Cong()).Cong, x => x.Loai == LoaiCong.DayBu);
        Assert.Equal((coSo.NhanSu["gvb"], Ngay(5), Ngay(2)), (dayBu.NhanSuId, dayBu.Ngay, dayBu.NgayBuoiHoc));
    }

    [Fact]
    public async Task BaoSai_QuanLySua_ThiKhongTinhLuong()
    {
        var coSo = await TaoCoSo();
        await TaoLop(coSo, 2, 9);
        var gv = await DangNhap(coSo, "gva");
        var cuaToi = Assert.Single(await gv.Doc<List<CongCuaToiDto>>($"/api/cham-cong/cua-toi?thang={Thang.Month}&nam={Thang.Year}"));
        Assert.Equal(2, cuaToi.Cong.Count);
        Assert.Null(cuaToi.Luong);
        var congId = cuaToi.Cong[0].Id;

        // Chỉ báo sai được công của mình, không tự sửa được.
        await (await DangNhap(coSo, "qs")).PostAsJsonAsync($"/api/cham-cong/{congId}/bao-sai", new { noiDung = "Sai" }).PhaiLoi(HttpStatusCode.NotFound);
        await gv.PutAsJsonAsync($"/api/cham-cong/{congId}", new { duocTinh = true, ghiChu = "x" }).PhaiLoi(HttpStatusCode.Forbidden);
        (await gv.PostAsJsonAsync($"/api/cham-cong/{congId}/bao-sai", new { noiDung = "Hôm đó em nghỉ" })).EnsureSuccessStatusCode();
        await coSo.Duyet().PhaiLoi(HttpStatusCode.BadRequest, "báo sai");

        // Quản lý cơ sở khác không sửa được.
        await (await may.DangNhap("qlcs1")).PutAsJsonAsync($"/api/cham-cong/{congId}", new { duocTinh = false, ghiChu = "x" }).PhaiLoi(HttpStatusCode.NotFound);
        (await coSo.QuanLy.PutAsJsonAsync($"/api/cham-cong/{congId}", new { duocTinh = false, ghiChu = "Đúng là nghỉ" })).EnsureSuccessStatusCode();
        var dong = (await coSo.Cong()).Cong.Single(x => x.Id == congId);
        Assert.Equal((false, false, "Đúng là nghỉ", "Hôm đó em nghỉ"), (dong.DuocTinh, dong.ChoXuLy, dong.GhiChu, dong.BaoSai));
        Assert.Equal(1, (await coSo.Bang()).NhanSu.Single(x => x.NhanSuId == coSo.NhanSu["gva"]).SoBuoi);
    }

    [Fact]
    public async Task ThemCongDayThay_BoCongGiaoVienChinh()
    {
        var coSo = await TaoCoSo();
        var lopId = await TaoLop(coSo, 2);
        var buoiId = await may.TruyVan(db => db.BuoiHoc.Where(x => x.LopHocId == lopId).Select(x => x.Id).SingleAsync());
        object Cong(string vai, string loai) => new { buoiHocId = buoiId, nhanSuId = coSo.NhanSu[vai], loai, ghiChu = "Dạy hộ đột xuất" };

        await coSo.QuanLy.PostAsJsonAsync("/api/cham-cong", Cong("gvb", "DayBu")).PhaiLoi(HttpStatusCode.BadRequest);
        await coSo.QuanLy.PostAsJsonAsync("/api/cham-cong", Cong("qs", "DayThay")).PhaiLoi(HttpStatusCode.BadRequest, "vai trò");
        (await coSo.QuanLy.PostAsJsonAsync("/api/cham-cong", Cong("gvb", "DayThay"))).EnsureSuccessStatusCode();
        await coSo.QuanLy.PostAsJsonAsync("/api/cham-cong", Cong("gvb", "DayThay")).PhaiLoi(HttpStatusCode.Conflict);

        var cong = (await coSo.Cong()).Cong;
        Assert.False(cong.Single(x => x.NhanSuId == coSo.NhanSu["gva"]).DuocTinh);
        Assert.True(cong.Single(x => x.NhanSuId == coSo.NhanSu["gvb"]).DuocTinh);
    }

    // ----- UC16 -----

    [Fact]
    public async Task TinhLuong_DuyetCong_Chot_MoLai()
    {
        var coSo = await TaoCoSo();
        var lopId = await TaoLop(coSo, 2, 9, 16);
        await Them(Buoi(lopId, 23, TrangThaiBuoi.ChuaHoc));
        // Lớp phải có học sinh, vì buổi của lớp chưa có ai học thì không cần điểm danh.
        var (_, dangKyHocId) = await may.ThemHocSinhDaThi(await may.DangNhap("qlcs1"));
        await Them(new XepLop { DangKyHocId = dangKyHocId, LopHocId = lopId, NgayBatDau = Thang });
        var dieuChinh = new { coSoId = coSo.Id, thang = Thang.Month, nam = Thang.Year, nhanSuId = coSo.NhanSu["qs"], soTien = -50_000, lyDo = "Tạm ứng" };

        await coSo.Chot().PhaiLoi(HttpStatusCode.Conflict, "chưa duyệt");
        await coSo.Duyet().PhaiLoi(HttpStatusCode.BadRequest, "chưa điểm danh");
        await may.TruyVan(db => db.BuoiHoc.Where(x => x.LopHocId == lopId).ExecuteUpdateAsync(x => x.SetProperty(b => b.TrangThai, TrangThaiBuoi.DaHoc)));
        (await coSo.Duyet()).EnsureSuccessStatusCode();
        await coSo.Chot().PhaiLoi(HttpStatusCode.BadRequest, "2 người chưa có mức lương");
        await DatMucCaLop(coSo, lopId);
        (await DatMuc(coSo, lopId, "qs", LoaiCong.QuanSinh, 150_000, tuNgay: 10)).EnsureSuccessStatusCode();
        (await coSo.KeToan.PutAsJsonAsync("/api/luong/dieu-chinh", dieuChinh)).EnsureSuccessStatusCode();
        (await coSo.Chot()).EnsureSuccessStatusCode();

        // Giáo viên 4 × 500.000. Quản sinh 2 × 120.000 + 2 × 150.000 - 50.000.
        var bang = await coSo.Bang();
        Assert.Equal(TrangThaiKyLuong.DaChot, bang.Ky.TrangThai);
        Assert.Equal(2_000_000, bang.NhanSu.Single(x => x.NhanSuId == coSo.NhanSu["gva"]).TongTien);
        Assert.Equal((540_000m, -50_000m, 490_000m), bang.NhanSu.Where(x => x.NhanSuId == coSo.NhanSu["qs"])
            .Select(x => (x.TienCong, x.DieuChinh, x.TongTien)).Single());
        Assert.Equal(2_490_000, bang.TongTien);

        // Đã chốt thì không sửa được gì của tháng đó.
        await DatMuc(coSo, lopId, "qs", LoaiCong.QuanSinh, 1_000).PhaiLoi(HttpStatusCode.BadRequest, "đã chốt");
        await coSo.KeToan.PutAsJsonAsync("/api/luong/dieu-chinh", dieuChinh).PhaiLoi(HttpStatusCode.Conflict);
        await coSo.KeToan.PostAsJsonAsync("/api/cham-cong/tra-lai", coSo.Ky("Sai")).PhaiLoi(HttpStatusCode.Conflict);

        // Người dạy thấy lương của mình sau khi chốt.
        var cuaToi = Assert.Single(await (await DangNhap(coSo, "qs")).Doc<List<CongCuaToiDto>>($"/api/cham-cong/cua-toi?thang={Thang.Month}&nam={Thang.Year}"));
        Assert.Equal(490_000, cuaToi.Luong!.TongTien);

        // Chỉ quản lý trung tâm mở lại được. Khoản điều chỉnh còn nguyên, chốt lại ra số cũ.
        await coSo.KeToan.PostAsJsonAsync("/api/luong/mo-lai", coSo.Ky("Sai")).PhaiLoi(HttpStatusCode.Forbidden);
        var quanLy = await may.DangNhap("quanly");
        await quanLy.PostAsJsonAsync("/api/luong/mo-lai", coSo.Ky("")).PhaiLoi(HttpStatusCode.BadRequest);
        (await quanLy.PostAsJsonAsync("/api/luong/mo-lai", coSo.Ky("Nhập nhầm"))).EnsureSuccessStatusCode();
        bang = await coSo.Bang();
        Assert.Equal((TrangThaiKyLuong.DaDuyetCong, "Nhập nhầm", 2_490_000m), (bang.Ky.TrangThai, bang.Ky.LyDoMoLai, bang.TongTien));
        (await coSo.Chot()).EnsureSuccessStatusCode();
        Assert.Equal(2_490_000, (await coSo.Bang()).TongTien);
    }

    [Fact]
    public async Task DaChot_CoCongMoi_ThiCanhBao_KhongDoiSoLieu()
    {
        var coSo = await TaoCoSo();
        var lopId = await TaoLop(coSo, 2);
        await DatMucCaLop(coSo, lopId);
        (await coSo.Duyet()).EnsureSuccessStatusCode();
        (await coSo.Chot()).EnsureSuccessStatusCode();
        Assert.Equal(0, (await coSo.Bang()).Ky.SoCongPhatSinh);

        await Them(Buoi(lopId, 9));
        var bang = await coSo.Bang();
        Assert.Equal((2, 620_000m), (bang.Ky.SoCongPhatSinh, bang.TongTien));

        // Mở lại rồi trả công về thì buổi mới được tính.
        (await (await may.DangNhap("quanly")).PostAsJsonAsync("/api/luong/mo-lai", coSo.Ky("Sót buổi"))).EnsureSuccessStatusCode();
        (await coSo.KeToan.PostAsJsonAsync("/api/cham-cong/tra-lai", coSo.Ky("Sót buổi"))).EnsureSuccessStatusCode();
        bang = await coSo.Bang();
        Assert.Equal((0, 1_240_000m), (bang.Ky.SoCongPhatSinh, bang.TongTien));
    }

    [Fact]
    public async Task DieuChinhAm_KhongChotDuoc()
    {
        var coSo = await TaoCoSo();
        await DatMucCaLop(coSo, await TaoLop(coSo, 2));
        (await coSo.Duyet()).EnsureSuccessStatusCode();
        (await coSo.KeToan.PutAsJsonAsync("/api/luong/dieu-chinh", new
        {
            coSoId = coSo.Id, thang = Thang.Month, nam = Thang.Year, nhanSuId = coSo.NhanSu["qs"], soTien = -200_000, lyDo = "Tạm ứng"
        })).EnsureSuccessStatusCode();
        await coSo.Chot().PhaiLoi(HttpStatusCode.BadRequest, "đang âm");
    }

    [Fact]
    public async Task TongHop_CongLuongMotNguoiOHaiCoSo()
    {
        var (a, b) = (await TaoCoSo(), await TaoCoSo());
        await DatMucCaLop(a, await TaoLop(a, 2, 9));
        var lopB = await TaoLop(b, 3);
        await DatMucCaLop(b, lopB);

        // gva của cơ sở a dạy thay một buổi ở cơ sở b.
        var nguoi = a.NhanSu["gva"];
        await Them(new PhanCong { LopHocId = lopB, NhanSuId = nguoi, NhiemVu = NhiemVu.GiaoVienDayThay, TuNgay = Ngay(3), DenNgay = Ngay(3) });
        var muc = (await b.QuanLy.Doc<List<MucLuongDto>>($"/api/luong/muc?{b.Loc}")).Single(x => x.NhanSuId == nguoi);
        Assert.Equal((LoaiCong.DayThay, 1, null, 1), (muc.Loai, muc.SoBuoi, muc.DonGia, muc.SoBuoiThieuMuc));
        (await b.QuanLy.PutAsJsonAsync("/api/luong/muc", new[] { new { nhanSuId = nguoi, lopHocId = lopB, loai = "DayThay", donGia = 400_000, apDungTu = Ngay(1) } }))
            .EnsureSuccessStatusCode();

        var tongHop = await (await may.DangNhap("quanly")).Doc<TongHopLuongDto>($"/api/luong/tong-hop?thang={Thang.Month}&nam={Thang.Year}");
        var dong = tongHop.NhanSu.Single(x => x.NhanSuId == nguoi);
        Assert.Equal((3, 1_400_000m, false), (dong.SoBuoi, dong.TongTien, dong.ThieuMucLuong));
        Assert.Equal([(a.Id, 1_000_000m), (b.Id, 400_000m)], dong.CoSo.Select(x => (x.CoSoId, x.TongTien)).OrderBy(x => x.CoSoId));
    }

    [Fact]
    public async Task PhanQuyen_LuongCuaCoSo()
    {
        var coSo = await TaoCoSo();
        var lopId = await TaoLop(coSo, 2);
        foreach (var ten in new[] { "gva", "qs" })
        {
            var client = await DangNhap(coSo, ten);
            await client.GetAsync($"/api/cham-cong?{coSo.Loc}").PhaiLoi(HttpStatusCode.Forbidden);
            await client.GetAsync($"/api/luong/bang?{coSo.Loc}").PhaiLoi(HttpStatusCode.Forbidden);
            await client.GetAsync($"/api/luong/muc?{coSo.Loc}").PhaiLoi(HttpStatusCode.Forbidden);
        }
        var keToanKhac = await may.DangNhap("ketoan1");
        await keToanKhac.GetAsync($"/api/luong/bang?{coSo.Loc}").PhaiLoi(HttpStatusCode.Forbidden);
        await keToanKhac.PostAsJsonAsync("/api/luong/chot", coSo.Ky()).PhaiLoi(HttpStatusCode.Forbidden);
        await coSo.KeToan.GetAsync($"/api/luong/tong-hop?thang={Thang.Month}&nam={Thang.Year}").PhaiLoi(HttpStatusCode.Forbidden);
        await coSo.KeToan.PostAsJsonAsync("/api/cham-cong/duyet", coSo.Ky()).PhaiLoi(HttpStatusCode.Forbidden);
        await coSo.QuanLy.PostAsJsonAsync("/api/luong/chot", coSo.Ky()).PhaiLoi(HttpStatusCode.Forbidden);

        // Mức lương chỉ quản lý của cơ sở đặt được, cho người có làm ở lớp.
        await DatMuc(coSo, lopId, "gvb", LoaiCong.DayChinh, 500_000).PhaiLoi(HttpStatusCode.BadRequest, "không làm việc ở lớp");
        await (await may.DangNhap("qlcs1")).PutAsJsonAsync("/api/luong/muc", new[]
        {
            new { nhanSuId = coSo.NhanSu["gva"], lopHocId = lopId, loai = "DayChinh", donGia = 1, apDungTu = Ngay(1) }
        }).PhaiLoi(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ThangChuaKetThuc_KhongDuyet_ThangSau_ChuaCoCong()
    {
        var coSo = await TaoCoSo();
        var thangNay = Thang.AddMonths(1);
        var thangSau = Thang.AddMonths(2);
        await coSo.QuanLy.PostAsJsonAsync("/api/cham-cong/duyet", new { coSoId = coSo.Id, thang = thangNay.Month, nam = thangNay.Year })
            .PhaiLoi(HttpStatusCode.BadRequest, "chưa kết thúc");
        await coSo.QuanLy.GetAsync($"/api/cham-cong?coSoId={coSo.Id}&thang={thangSau.Month}&nam={thangSau.Year}")
            .PhaiLoi(HttpStatusCode.BadRequest, "Chưa đến tháng này");
        await coSo.Duyet().PhaiLoi(HttpStatusCode.BadRequest, "chưa có buổi công");
    }
}
