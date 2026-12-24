using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Tests;

/// <summary>Kiểm thử rà soát (UC12), báo cáo (UC13) và phần API phục vụ trợ lý AI (UC14).</summary>
[Collection("api")]
public class BaoCaoTests(MayChuThu may)
{
    private static readonly DateOnly HomNay = NgayGio.HomNay();
    private static readonly DateOnly DauThangTruoc = NgayGio.DauThang(HomNay.Year, HomNay.Month).AddMonths(-1);
    private static string Thang(DateOnly ngay) => $"thang={ngay.Month}&nam={ngay.Year}";

    private async Task<KetQuaRaSoatDto> RaSoat(HttpClient qlcs) =>
        await (await qlcs.PostAsJsonAsync("/api/canh-bao/ra-soat", new { coSoId = may.CoSo1 })).DocJson<KetQuaRaSoatDto>();

    private static async Task<List<CanhBaoDto>> CanhBaoCuaLop(HttpClient client, int lopId, string trangThai = "ChuaXuLy")
    {
        var ketQua = new List<CanhBaoDto>();
        for (var trang = 1; ; trang++)
        {
            var mot = await client.Doc<TrangKetQua<CanhBaoDto>>($"/api/canh-bao?trangThai={trangThai}&trang={trang}&soDong=100");
            ketQua.AddRange(mot.DuLieu.Where(x => x.LopHocId == lopId));
            if (trang * 100 >= mot.TongSo) return ketQua;
        }
    }

    /// <summary>Lớp đã học một buổi ở tháng trước, có điểm danh và điểm của từng em.</summary>
    private async Task<(int LopId, List<int> Hs, int BuoiId)> LopCoDiem(params double[] diem)
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(DauThangTruoc, diem.Length);
        var gv = await may.DangNhap("giaovien1");
        var buoiId = await may.ThemBuoi(gv, lopId, DauThangTruoc.AddDays(2));
        await DiemDanhCoMat(gv, buoiId, hs);
        await NhapDiem(gv, buoiId, hs, diem);
        return (lopId, hs, buoiId);
    }

    private static async Task DiemDanhCoMat(HttpClient gv, int buoiId, List<int> hs) =>
        (await gv.PutAsJsonAsync($"/api/buoi-hoc/{buoiId}/diem-danh", hs.Select(x => new { hocSinhId = x, trangThai = "CoMat" }))).EnsureSuccessStatusCode();

    private static async Task NhapDiem(HttpClient gv, int buoiId, List<int> hs, double[] diem) =>
        (await gv.PutAsJsonAsync($"/api/buoi-hoc/{buoiId}/ket-qua", hs.Zip(diem, (x, d) => new { hocSinhId = x, diemKiemTra = d }))).EnsureSuccessStatusCode();

    // ----- UC12 -----

    [Fact]
    public async Task RaSoat_BaoThieu_NhapDuThiTuDong()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(DauThangTruoc, 2);
        var gv = await may.DangNhap("giaovien1");
        var qlcs = await may.DangNhap("qlcs1");
        var buoiId = await may.ThemBuoi(gv, lopId, DauThangTruoc.AddDays(2));

        await RaSoat(qlcs);
        Assert.Contains(await CanhBaoCuaLop(gv, lopId), x => x.Loai == LoaiCanhBao.ThieuDiemDanh && x.BuoiHocId == buoiId);
        Assert.Equal(0, (await RaSoat(qlcs)).SoMoi); // Chạy lại không tạo trùng.

        await DiemDanhCoMat(gv, buoiId, hs);
        await RaSoat(qlcs);
        var sauDiemDanh = (await CanhBaoCuaLop(gv, lopId)).Where(x => x.BuoiHocId == buoiId || x.Loai == LoaiCanhBao.ChuaChotSo).ToList();
        Assert.Contains(sauDiemDanh, x => x.Loai == LoaiCanhBao.ThieuKetQua && x.NoiDung.Contains("còn 2 em"));
        Assert.Contains(sauDiemDanh, x => x.Loai == LoaiCanhBao.ChuaChotSo && x.Thang == DauThangTruoc.Month);
        Assert.DoesNotContain(sauDiemDanh, x => x.Loai == LoaiCanhBao.ThieuDiemDanh);

        await NhapDiem(gv, buoiId, hs, [8, 6]);
        Assert.True((await RaSoat(qlcs)).SoDaDong >= 1);
        Assert.DoesNotContain(await CanhBaoCuaLop(gv, lopId), x => x.BuoiHocId == buoiId);
        Assert.Contains(await CanhBaoCuaLop(gv, lopId, "DaXuLy"), x => x.BuoiHocId == buoiId && x.NgayXuLy != null);
    }

    [Fact]
    public async Task RaSoat_ThieuDiemKscl()
    {
        var (lopId, hs) = await may.TaoLopCoHocSinh(DauThangTruoc, 2);
        var gv = await may.DangNhap("giaovien1");
        var baiId = await may.TruyVan(async db =>
        {
            var chuong = new Chuong { MonHocId = may.Mon["TOAN"], Khoi = 9, ThuTu = (short)(100 + may.SoMoi()), TenChuong = "Chương thử rà soát" };
            var bai = new BaiKscl { LopHocId = lopId, Chuong = chuong, LanThi = 1, NgayThi = DauThangTruoc.AddDays(5), DiemQua = 6 };
            bai.Diem.Add(new DiemKscl { HocSinhId = hs[0], Diem = 7 });
            db.BaiKscl.Add(bai);
            await db.SaveChangesAsync();
            return bai.Id;
        });
        var qlcs = await may.DangNhap("qlcs1");
        await RaSoat(qlcs);
        Assert.Contains("còn 1 em", (await CanhBaoCuaLop(gv, lopId)).Single(x => x.BaiKsclId == baiId).NoiDung);
    }

    [Fact]
    public async Task RaSoat_ThieuThongTin_VaNghiQuaNua_ChiQuanLyThay()
    {
        var qlcs = await may.DangNhap("qlcs1");
        var (lopId, hs) = await may.TaoLopCoHocSinh(HomNay, 1);
        var gv = await may.DangNhap("giaovien1");
        var buoiId = await may.ThemBuoi(gv, lopId, HomNay);
        // Chỉ để lại một buổi trong tháng, em nghỉ buổi đó là nghỉ quá nửa.
        await may.TruyVan(db => db.BuoiHoc.Where(x => x.LopHocId == lopId && x.Id != buoiId).ExecuteUpdateAsync(x => x.SetProperty(b => b.TrangThai, TrangThaiBuoi.DaHuy)));
        (await gv.PutAsJsonAsync($"/api/buoi-hoc/{buoiId}/diem-danh", new[] { new { hocSinhId = hs[0], trangThai = "Nghi", lyDoNghi = "Ốm" } })).EnsureSuccessStatusCode();
        await may.TruyVan(db => db.HocSinh.Where(x => x.Id == hs[0]).ExecuteUpdateAsync(x => x.SetProperty(h => h.Truong, (string?)null)));

        await RaSoat(qlcs);
        var canhBao = await may.TruyVan(db => db.CanhBao.AsNoTracking().Where(x => x.HocSinhId == hs[0]).ToListAsync());
        Assert.Contains("còn thiếu: trường", canhBao.Single(x => x.Loai == LoaiCanhBao.ThieuThongTin).NoiDung);
        var nghi = canhBao.Single(x => x.Loai == LoaiCanhBao.NghiQuaNua);
        Assert.Contains("1/1 buổi", nghi.NoiDung);
        Assert.DoesNotContain((await gv.Doc<TrangKetQua<CanhBaoDto>>("/api/canh-bao?soDong=100")).DuLieu, x => x.HocSinhId != null);

        // Giáo viên và cơ sở khác không được đánh dấu. Đánh dấu rồi thì trong tháng không nhắc lại.
        await gv.PostAsync($"/api/canh-bao/{nghi.Id}/da-xu-ly", null).PhaiLoi(HttpStatusCode.Forbidden);
        await (await may.DangNhap("qlcs2")).PostAsync($"/api/canh-bao/{nghi.Id}/da-xu-ly", null).PhaiLoi(HttpStatusCode.Forbidden);
        await qlcs.PostAsync($"/api/canh-bao/{canhBao.Single(x => x.Loai == LoaiCanhBao.ThieuThongTin).Id}/da-xu-ly", null)
            .PhaiLoi(HttpStatusCode.BadRequest, "tự đóng");
        (await qlcs.PostAsync($"/api/canh-bao/{nghi.Id}/da-xu-ly", null)).EnsureSuccessStatusCode();
        await RaSoat(qlcs);
        Assert.Equal(1, await may.TruyVan(db => db.CanhBao.CountAsync(x => x.HocSinhId == hs[0] && x.Loai == LoaiCanhBao.NghiQuaNua)));
    }

    [Fact]
    public async Task RaSoat_KhongPhaiQuanLyCoSo_BiChan()
    {
        foreach (var ten in new[] { "giaovien1", "qlcs2", "ketoan1", "quanly" })
            await (await may.DangNhap(ten)).PostAsJsonAsync("/api/canh-bao/ra-soat", new { coSoId = may.CoSo1 }).PhaiLoi(HttpStatusCode.Forbidden);
    }

    // ----- UC13 -----

    [Fact]
    public async Task BaoCaoLop_TinhDungTyLeVaDiem()
    {
        var (lopId, hs, _) = await LopCoDiem(8, 4);
        var gv = await may.DangNhap("giaovien1");
        var buoi2 = await may.ThemBuoi(gv, lopId, DauThangTruoc.AddDays(3));
        (await gv.PutAsJsonAsync($"/api/buoi-hoc/{buoi2}/diem-danh", new object[]
        {
            new { hocSinhId = hs[0], trangThai = "CoMat" }, new { hocSinhId = hs[1], trangThai = "Nghi", lyDoNghi = "Ốm" }
        })).EnsureSuccessStatusCode();
        await NhapDiem(gv, buoi2, [hs[0]], [9]);

        var qlcs = await may.DangNhap("qlcs1");
        var coSo = await qlcs.Doc<BaoCaoCoSoDto>($"/api/bao-cao/co-so/{may.CoSo1}?{Thang(DauThangTruoc)}");
        var lop = coSo.Lop.Single(x => x.LopHocId == lopId);
        Assert.Equal((2, 2, 75m, 7m, 1), (lop.SoHocSinh, lop.SoBuoi, lop.TyLeDiHoc, lop.DiemTrungBinh, lop.SoEmYeu)); // (8 + 4 + 9) / 3
        Assert.Contains("giaovien1", lop.GiaoVien);

        // Số liệu gửi cho trợ lý AI viết nhận xét phải khớp với báo cáo.
        var dichVu = may.CreateClient();
        dichVu.DefaultRequestHeaders.Add(KhoaDichVuAttribute.TenHeader, MayChuThu.KhoaDichVu);
        var soLieu = await dichVu.Doc<SoLieuLopDto>($"/api/noi-bo/lop/{lopId}/so-lieu?{Thang(DauThangTruoc)}");
        Assert.Equal((lop.DiemTrungBinh, lop.TyLeDiHoc), (soLieu.DiemTrungBinh, soLieu.TyLeDiHoc));

        var em = await gv.Doc<BaoCaoHocSinhDto>($"/api/bao-cao/hoc-sinh/{hs[0]}?{Thang(DauThangTruoc)}");
        var mon = Assert.Single(em.Mon);
        Assert.Equal((2, 8.5m, (short?)1), (mon.Buoi.Count, mon.TongKet!.DiemTrungBinh, mon.TongKet.XepHang));

        var canChuY = await gv.Doc<List<KetQuaThangDto>>($"/api/bao-cao/can-chu-y?{Thang(DauThangTruoc)}");
        Assert.Contains("Điểm trung bình 4", canChuY.Single(x => x.HocSinhId == hs[1]).LyDo);
        Assert.DoesNotContain(canChuY, x => x.HocSinhId == hs[0]);
    }

    [Fact]
    public async Task BaoCao_DungPhanQuyen()
    {
        var (lopId, hs, _) = await LopCoDiem(8);
        var thang = Thang(DauThangTruoc);
        var gv2 = await may.DangNhap("giaovien2");
        await gv2.GetAsync($"/api/bao-cao/lop/{lopId}?{thang}").PhaiLoi(HttpStatusCode.NotFound);
        await gv2.GetAsync($"/api/bao-cao/hoc-sinh/{hs[0]}?{thang}").PhaiLoi(HttpStatusCode.NotFound);
        await gv2.GetAsync($"/api/bao-cao/co-so/{may.CoSo1}?{thang}").PhaiLoi(HttpStatusCode.Forbidden);
        Assert.DoesNotContain(await gv2.Doc<List<DanhBaHocSinhDto>>("/api/bao-cao/danh-ba"), x => x.HocSinhId == hs[0]);

        var qlcs2 = await may.DangNhap("qlcs2");
        await qlcs2.GetAsync($"/api/bao-cao/co-so/{may.CoSo1}?{thang}").PhaiLoi(HttpStatusCode.Forbidden);
        await qlcs2.GetAsync($"/api/bao-cao/hoc-sinh/{hs[0]}?{thang}").PhaiLoi(HttpStatusCode.NotFound);
        await qlcs2.GetAsync($"/api/bao-cao/trung-tam?{thang}").PhaiLoi(HttpStatusCode.Forbidden);
        await (await may.DangNhap("ketoan1")).GetAsync($"/api/bao-cao/can-chu-y?{thang}").PhaiLoi(HttpStatusCode.Forbidden);

        var quanLy = await may.DangNhap("quanly");
        Assert.Equal(2, (await quanLy.Doc<List<BaoCaoCoSoDto>>($"/api/bao-cao/trung-tam?{thang}")).Count);
        Assert.Contains(await quanLy.Doc<List<DanhBaHocSinhDto>>("/api/bao-cao/danh-ba"), x => x.HocSinhId == hs[0] && x.Lop.Count == 1);
        await quanLy.GetAsync("/api/bao-cao/trung-tam").PhaiLoi(HttpStatusCode.BadRequest); // Thiếu tháng, năm.
    }

    [Fact]
    public async Task ViecCanXem_CoLyDoMoLaiSo()
    {
        var (lopId, hs, _) = await LopCoDiem(8);
        var gv = await may.DangNhap("giaovien1");
        var so = $"/api/lop-hoc/{lopId}/so-hoc-tap/{DauThangTruoc.Year}/{DauThangTruoc.Month}";
        (await gv.PutAsJsonAsync(so, new[]
        {
            new { hocSinhId = hs[0], mucTiepThu = "Nhanh" }
        })).EnsureSuccessStatusCode();
        (await gv.PostAsync($"{so}/chot", null)).EnsureSuccessStatusCode();
        (await gv.PostAsJsonAsync($"{so}/mo-lai", new { lyDo = "Nhập nhầm điểm" })).EnsureSuccessStatusCode();

        var viec = await (await may.DangNhap("qlcs1")).Doc<List<ViecCanXemDto>>($"/api/bao-cao/viec-can-xem?coSoId={may.CoSo1}");
        Assert.Contains("Nhập nhầm điểm", viec.Single(x => x.LopHocId == lopId).NoiDung);
        await gv.GetAsync($"/api/bao-cao/viec-can-xem?coSoId={may.CoSo1}").PhaiLoi(HttpStatusCode.Forbidden);
    }

    // ----- UC14 -----

    [Fact]
    public async Task HoiDapAi_ChiXemLichSuCuaMinh()
    {
        var qlcs = await may.DangNhap("qlcs1");
        (await qlcs.PostAsJsonAsync("/api/hoi-dap-ai", new { cauHoi = "Lớp nào nghỉ nhiều nhất?", cauTraLoi = "Lớp 9A1." })).EnsureSuccessStatusCode();
        Assert.Contains((await qlcs.Doc<TrangKetQua<HoiDapAiDto>>("/api/hoi-dap-ai")).DuLieu, x => x.CauTraLoi == "Lớp 9A1.");
        Assert.Empty((await (await may.DangNhap("qlcs2")).Doc<TrangKetQua<HoiDapAiDto>>("/api/hoi-dap-ai")).DuLieu);
        await (await may.DangNhap("giaovien1")).GetAsync("/api/hoi-dap-ai").PhaiLoi(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task NoiBo_CanKhoaDichVu_SoLieuKhongCoHoTen()
    {
        var (lopId, hs, _) = await LopCoDiem(8, 3);
        var thang = Thang(DauThangTruoc);
        var url = $"/api/noi-bo/lop/{lopId}/so-lieu?{thang}";
        await (await may.DangNhap("quanly")).GetAsync(url).PhaiLoi(HttpStatusCode.Unauthorized);
        var saiKhoa = may.CreateClient();
        saiKhoa.DefaultRequestHeaders.Add(KhoaDichVuAttribute.TenHeader, "sai");
        await saiKhoa.GetAsync(url).PhaiLoi(HttpStatusCode.Unauthorized);

        var dichVu = may.CreateClient();
        dichVu.DefaultRequestHeaders.Add(KhoaDichVuAttribute.TenHeader, MayChuThu.KhoaDichVu);
        var ten = await may.TruyVan(db => db.HocSinh.Where(x => hs.Contains(x.Id)).Select(x => new { x.HoTen, x.MaHs }).ToListAsync());
        var noiDung = await dichVu.GetStringAsync(url);
        Assert.All(ten, x => { Assert.Contains(x.MaHs, noiDung); Assert.DoesNotContain(x.HoTen, noiDung); });
        Assert.Contains(await dichVu.Doc<List<LopCanNhanXetDto>>($"/api/noi-bo/lop-can-nhan-xet?{thang}"), x => x.LopHocId == lopId);

        // Lưu hai lần thì bản sau thay bản trước, mã học sinh lạ bị bỏ qua.
        foreach (var noi in new[] { "Bản cũ", "Lớp học ổn" })
            (await dichVu.PostAsJsonAsync("/api/noi-bo/nhan-xet", new
            {
                lopHocId = lopId, thang = DauThangTruoc.Month, nam = DauThangTruoc.Year, noiDung = noi,
                hocSinh = new[] { new { maHs = ten[1].MaHs, noiDung = "Cần kèm thêm", canChuY = true }, new { maHs = "HS99999", noiDung = "Mã sai", canChuY = false } }
            })).EnsureSuccessStatusCode();
        var baoCao = await (await may.DangNhap("giaovien1")).Doc<BaoCaoChiTietLopDto>($"/api/bao-cao/lop/{lopId}?{thang}");
        Assert.Equal(["Lớp học ổn", "Cần kèm thêm"], baoCao.NhanXetAi.Select(x => x.NoiDung));
        Assert.DoesNotContain(await dichVu.Doc<List<LopCanNhanXetDto>>($"/api/noi-bo/lop-can-nhan-xet?{thang}"), x => x.LopHocId == lopId);
    }

    [Fact]
    public async Task NoiBo_RaSoatMoiCoSo()
    {
        var dichVu = may.CreateClient();
        dichVu.DefaultRequestHeaders.Add(KhoaDichVuAttribute.TenHeader, MayChuThu.KhoaDichVu);
        var ketQua = await (await dichVu.PostAsync("/api/noi-bo/ra-soat", null)).DocJson<Dictionary<string, KetQuaRaSoatDto>>();
        Assert.Equal(["CS1", "CS2"], ketQua.Keys);
    }
}
