using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC13: báo cáo tình hình học tập theo trung tâm, cơ sở, lớp, học sinh. Chỉ đọc, không sửa dữ liệu.</summary>
public class BaoCaoService(AppDbContext db, NguoiDungHienTai nguoiDung, QuyenLopService quyenLop, SoHocTapService soHocTapService,
    KsclService ksclService)
{
    /// <summary>Điểm trung bình tháng dưới mức này thì coi là học yếu.</summary>
    private const decimal DiemYeu = 5;

    /// <summary>Một lượt điểm danh kèm điểm và số lỗi, đủ để tính mọi con số của báo cáo.</summary>
    private record Luot(int LopHocId, int HocSinhId, TrangThaiDiemDanh TrangThai, decimal? Diem, int SoLoi, int SoLoiDacBiet);

    private async Task<List<Luot>> LayLuot(IQueryable<int> lopIds, short thang, short nam)
    {
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        return await db.DiemDanh.AsNoTracking()
            .Where(x => lopIds.Contains(x.BuoiHoc.LopHocId) && x.BuoiHoc.Ngay >= dau && x.BuoiHoc.Ngay <= cuoi)
            .OrderBy(x => x.BuoiHoc.Ngay).ThenBy(x => x.BuoiHoc.GioBatDau)
            .Select(x => new Luot(x.BuoiHoc.LopHocId, x.HocSinhId, x.TrangThai, x.KetQua!.DiemKiemTra, x.Loi.Count,
                x.Loi.Count(l => l.LoaiLoi.LaLoiDacBiet)))
            .ToListAsync();
    }

    private static decimal? TyLeDiHoc(List<Luot> luot) =>
        luot.Count == 0 ? null : Math.Round(100m * luot.Count(x => x.TrangThai != TrangThaiDiemDanh.Nghi) / luot.Count, 1);

    private static int DemEmYeu(List<Luot> luot) =>
        luot.GroupBy(x => (x.LopHocId, x.HocSinhId)).Count(x => TinhDiem.TrungBinh(x.Select(l => l.Diem)) < DiemYeu);

    // ----- Trung tâm, cơ sở -----

    /// <summary>So sánh các cơ sở. Phần Lop của mỗi cơ sở để trống cho gọn.</summary>
    public async Task<List<BaoCaoCoSoDto>> LayTrungTam(short thang, short nam)
    {
        var ketQua = new List<BaoCaoCoSoDto>();
        foreach (var id in await db.CoSo.OrderBy(x => x.MaCoSo).Select(x => x.Id).ToListAsync())
            ketQua.Add(await LayCoSo(id, thang, nam) with { Lop = [] });
        return ketQua;
    }

    public async Task<BaoCaoCoSoDto> LayCoSo(int coSoId, short thang, short nam)
    {
        if (!nguoiDung.LaQuanLyTrungTam) nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo);
        var coSo = await db.CoSo.FindAsync(coSoId) ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy cơ sở.");
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        var luot = await LayLuot(db.LopHoc.Where(x => x.CoSoId == coSoId).Select(x => x.Id), thang, nam);
        var theoLop = luot.ToLookup(x => x.LopHocId);

        // Chỉ lấy các lớp có học trong tháng.
        var lopHoc = await db.LopHoc.AsNoTracking()
            .Where(x => x.CoSoId == coSoId && db.BuoiHoc.Any(b => b.LopHocId == x.Id && b.Ngay >= dau && b.Ngay <= cuoi && b.TrangThai != TrangThaiBuoi.DaHuy))
            .OrderBy(x => x.Khoi).ThenBy(x => x.TenLop).ThenBy(x => x.MonHocId)
            .Select(x => new
            {
                x.Id, x.TenLop, x.Khoi, x.MonHoc.TenMon,
                GiaoVien = x.PhanCong.Where(p => p.NhiemVu == NhiemVu.GiaoVienChinh && p.TuNgay <= cuoi && (p.DenNgay == null || p.DenNgay >= dau))
                    .Select(p => p.NhanSu.HoTen).ToList(),
                SoBuoi = db.BuoiHoc.Count(b => b.LopHocId == x.Id && b.Ngay >= dau && b.Ngay <= cuoi && b.TrangThai == TrangThaiBuoi.DaHoc),
                DaChot = db.SoHocTap.Any(s => s.LopHocId == x.Id && s.Thang == thang && s.Nam == nam && s.TrangThai == TrangThaiSo.DaChot)
            }).AsSplitQuery().ToListAsync();
        var cacLop = lopHoc.Select(x =>
        {
            var cuaLop = theoLop[x.Id].ToList();
            return new BaoCaoLopDto(x.Id, x.TenLop, x.Khoi, x.TenMon, x.GiaoVien, cuaLop.Select(l => l.HocSinhId).Distinct().Count(),
                x.SoBuoi, TyLeDiHoc(cuaLop), TinhDiem.TrungBinh(cuaLop.Select(l => l.Diem)), cuaLop.Sum(l => l.SoLoi),
                cuaLop.Sum(l => l.SoLoiDacBiet), DemEmYeu(cuaLop), x.DaChot ? TrangThaiSo.DaChot : TrangThaiSo.DangLap);
        }).ToList();

        var soCanhBao = await db.CanhBao.CountAsync(x => x.TrangThai == TrangThaiCanhBao.ChuaXuLy
            && (x.BuoiHoc!.LopHoc.CoSoId == coSoId || x.BaiKscl!.LopHoc.CoSoId == coSoId || x.SoHocTap!.LopHoc.CoSoId == coSoId || x.HocSinh!.CoSoId == coSoId));
        return new BaoCaoCoSoDto(coSoId, coSo.TenCoSo, thang, nam, cacLop.Count, luot.Select(x => x.HocSinhId).Distinct().Count(),
            TyLeDiHoc(luot), TinhDiem.TrungBinh(luot.Select(x => x.Diem)), luot.Sum(x => x.SoLoiDacBiet), DemEmYeu(luot),
            cacLop.Count(x => x.TrangThaiSo == TrangThaiSo.DangLap), soCanhBao, cacLop);
    }

    // ----- Lớp, học sinh -----

    public async Task<BaoCaoChiTietLopDto> LayLop(int lopHocId, short thang, short nam) =>
        new(await soHocTapService.Lay(lopHocId, nam, thang), await ksclService.LayTheoLop(lopHocId), await LayNhanXetAi(lopHocId, thang, nam));

    public async Task<List<NhanXetAiDto>> LayNhanXetAi(int lopHocId, short thang, short nam)
    {
        await quyenLop.LayLopDuocXem(lopHocId);
        return await db.NhanXetAi.AsNoTracking().Where(x => x.LopHocId == lopHocId && x.Thang == thang && x.Nam == nam)
            .OrderBy(x => x.HocSinhId != null).ThenByDescending(x => x.CanChuY).ThenBy(x => x.HocSinh!.MaHs)
            .Select(x => new NhanXetAiDto(x.HocSinhId, x.HocSinh!.MaHs, x.HocSinh.HoTen, x.NoiDung, x.CanChuY, x.ThoiGian)).ToListAsync();
    }

    /// <summary>Kết quả các môn của một học sinh trong tháng. Giáo viên chỉ thấy môn của lớp mình phụ trách.</summary>
    public async Task<BaoCaoHocSinhDto> LayHocSinh(int hocSinhId, short thang, short nam)
    {
        var hocSinh = await db.HocSinh.AsNoTracking().Include(x => x.CoSo).FirstOrDefaultAsync(x => x.Id == hocSinhId);
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        var duocXem = quyenLop.LocLopDuocXem(db.LopHoc.AsNoTracking(), MaVaiTro.QuanLyCoSo)
            .Where(x => x.XepLop.Any(h => h.DangKyHoc.HocSinhId == hocSinhId));
        var laQuanLy = hocSinh != null && (nguoiDung.LaQuanLyTrungTam || nguoiDung.CacCoSo(MaVaiTro.QuanLyCoSo).Contains(hocSinh.CoSoId));
        if (hocSinh == null || (!laQuanLy && !await duocXem.AnyAsync()))
            throw LoiNghiepVu.KhongTimThay("Không tìm thấy học sinh.");

        var lopTrongThang = await duocXem.Where(x => db.DiemDanh.Any(d => d.HocSinhId == hocSinhId && d.BuoiHoc.LopHocId == x.Id
            && d.BuoiHoc.Ngay >= dau && d.BuoiHoc.Ngay <= cuoi)).Include(x => x.MonHoc).OrderBy(x => x.MonHocId).ToListAsync();
        var cacMon = new List<HocTapMonDto>();
        foreach (var lop in lopTrongThang)
        {
            var so = await soHocTapService.Lay(lop.Id, nam, thang);
            var buoi = await db.DiemDanh.AsNoTracking().Where(x => x.HocSinhId == hocSinhId && x.BuoiHoc.LopHocId == lop.Id
                    && x.BuoiHoc.Ngay >= dau && x.BuoiHoc.Ngay <= cuoi).OrderBy(x => x.BuoiHoc.Ngay)
                .Select(x => new BuoiCuaHocSinhDto(x.BuoiHoc.Ngay, x.TrangThai, x.LyDoNghi, x.KetQua!.DiemKiemTra, x.KetQua.YThuc,
                    x.Loi.Select(l => l.LoaiLoi.TenLoi).ToList(), x.KetQua.GhiChu)).ToListAsync();
            var kscl = await db.DiemKscl.AsNoTracking().Where(x => x.HocSinhId == hocSinhId && x.BaiKscl.LopHocId == lop.Id && x.BaiKscl.NgayThi <= cuoi)
                .OrderBy(x => x.BaiKscl.Chuong.ThuTu).ThenBy(x => x.BaiKscl.LanThi)
                .Select(x => new KsclCuaHocSinhDto(x.BaiKscl.Chuong.TenChuong, x.BaiKscl.LanThi, x.BaiKscl.NgayThi, x.Diem, x.BaiKscl.DiemQua,
                    x.Diem >= x.BaiKscl.DiemQua)).ToListAsync();
            var nhanXet = await db.NhanXetAi.Where(x => x.LopHocId == lop.Id && x.HocSinhId == hocSinhId && x.Thang == thang && x.Nam == nam)
                .Select(x => x.NoiDung).FirstOrDefaultAsync();
            cacMon.Add(new HocTapMonDto(lop.Id, lop.TenLop, lop.MonHoc.TenMon, so.HocSinh.FirstOrDefault(x => x.HocSinhId == hocSinhId),
                buoi, kscl, nhanXet));
        }
        return new BaoCaoHocSinhDto(hocSinh.Id, hocSinh.MaHs, hocSinh.HoTen, hocSinh.Khoi, hocSinh.CoSo.TenCoSo, hocSinh.TrangThai, thang, nam, cacMon);
    }

    /// <summary>Kết quả tháng của các em được xem, mỗi em mỗi lớp một dòng. Em cần chú ý xếp trước.</summary>
    public Task<List<KetQuaThangDto>> LayKetQuaThang(int? coSoId, short thang, short nam) =>
        TinhKetQuaThang(quyenLop.LocLopDuocXem(db.LopHoc.AsNoTracking(), MaVaiTro.QuanLyCoSo).Where(x => coSoId == null || x.CoSoId == coSoId), thang, nam);

    /// <summary>Các em cần quan tâm trong tháng, mỗi em kèm lý do.</summary>
    public async Task<List<KetQuaThangDto>> LayCanChuY(int? coSoId, short thang, short nam) =>
        (await LayKetQuaThang(coSoId, thang, nam)).Where(x => x.LyDo.Count > 0).ToList();

    /// <summary>Điểm trung bình và tỷ lệ đi học của một lớp, cùng cách tính với báo cáo cơ sở.</summary>
    public async Task<(decimal? Diem, decimal? TyLeDiHoc)> TinhChungMotLop(IQueryable<LopHoc> lop, short thang, short nam)
    {
        var luot = await LayLuot(lop.Select(x => x.Id), thang, nam);
        return (TinhDiem.TrungBinh(luot.Select(x => x.Diem)), TyLeDiHoc(luot));
    }

    /// <summary>Tính kết quả tháng cho các lớp đã chọn, không kiểm tra quyền.</summary>
    public async Task<List<KetQuaThangDto>> TinhKetQuaThang(IQueryable<LopHoc> lop, short thang, short nam)
    {
        var luot = await LayLuot(lop.Select(x => x.Id), thang, nam);
        var hocSinhIds = luot.Select(x => x.HocSinhId).Distinct().ToList();
        var hocSinh = await db.HocSinh.AsNoTracking().Where(x => hocSinhIds.Contains(x.Id) && x.TrangThai != TrangThaiHocSinh.NghiHan)
            .Select(x => new { x.Id, x.MaHs, x.HoTen }).ToDictionaryAsync(x => x.Id);
        var cacLop = await lop.Select(x => new { x.Id, x.CoSoId, x.TenLop, x.MonHoc.TenMon }).ToDictionaryAsync(x => x.Id);

        var ketQua = new List<KetQuaThangDto>();
        foreach (var nhom in luot.Where(x => hocSinh.ContainsKey(x.HocSinhId)).GroupBy(x => (x.LopHocId, x.HocSinhId)))
        {
            var diem = nhom.Select(x => x.Diem).ToList();
            var trungBinh = TinhDiem.TrungBinh(diem);
            var soNghi = nhom.Count(x => x.TrangThai == TrangThaiDiemDanh.Nghi);
            var buoiLoiDacBiet = nhom.Count(x => x.SoLoiDacBiet > 0);
            var lyDo = new List<string>();
            if (trungBinh < DiemYeu) lyDo.Add($"Điểm trung bình {trungBinh:0.##}");
            if (TinhDiem.CanTangCuong(diem)) lyDo.Add("Nhiều bài điểm thấp liên tục");
            if (soNghi >= 3) lyDo.Add($"Nghỉ {soNghi} buổi");
            if (buoiLoiDacBiet >= 2) lyDo.Add($"{buoiLoiDacBiet} buổi có lỗi đặc biệt");

            var hs = hocSinh[nhom.Key.HocSinhId];
            var cuaLop = cacLop[nhom.Key.LopHocId];
            ketQua.Add(new KetQuaThangDto(hs.Id, hs.MaHs, hs.HoTen, cuaLop.CoSoId, cuaLop.Id, cuaLop.TenLop, cuaLop.TenMon, trungBinh,
                nhom.Count(), soNghi, nhom.Sum(x => x.SoLoi), nhom.Sum(x => x.SoLoiDacBiet), lyDo));
        }
        return ketQua.OrderByDescending(x => x.LyDo.Count).ThenBy(x => x.DiemTrungBinh).ThenBy(x => x.MaHs).ToList();
    }

    /// <summary>Mã, họ tên và lớp của các em được xem. Trợ lý AI dùng để đổi họ tên thành mã và ngược lại.</summary>
    public async Task<List<DanhBaHocSinhDto>> LayDanhBa(int? coSoId)
    {
        var lop = quyenLop.LocLopDuocXem(db.LopHoc.AsNoTracking(), MaVaiTro.QuanLyCoSo).Select(x => x.Id);
        var laQuanLyTrungTam = nguoiDung.LaQuanLyTrungTam;
        var coSo = nguoiDung.CacCoSo(MaVaiTro.QuanLyCoSo);
        return await db.HocSinh.AsNoTracking()
            .Where(x => (coSoId == null || x.CoSoId == coSoId) && (laQuanLyTrungTam || coSo.Contains(x.CoSoId)
                || x.DangKyHoc.Any(d => d.XepLop.Any(l => lop.Contains(l.LopHocId)))))
            .OrderBy(x => x.MaHs)
            .Select(x => new DanhBaHocSinhDto(x.Id, x.MaHs, x.HoTen,
                x.DangKyHoc.SelectMany(d => d.XepLop).Where(l => l.NgayKetThuc == null && lop.Contains(l.LopHocId))
                    .Select(l => l.LopHoc.TenLop + " " + l.LopHoc.MonHoc.TenMon).ToList()))
            .ToListAsync();
    }

    // ----- Việc quản lý cơ sở cần biết -----

    /// <summary>
    /// Các việc hệ thống phải báo cho quản lý cơ sở: sổ bị mở lại, em mắc lỗi đặc biệt từ lần thứ 2 trong tháng,
    /// em hết đình chỉ, em nợ học phí quá 2 tháng. Tính từ dữ liệu có sẵn nên không cần bảng riêng.
    /// </summary>
    public async Task<List<ViecCanXemDto>> LayViecCanXem(int coSoId)
    {
        nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo);
        var homNay = NgayGio.HomNay();
        var bayGio = DateTime.UtcNow;
        var tuLuc = bayGio.AddDays(-30);
        var ketQua = new List<ViecCanXemDto>();

        var moLai = await db.NhatKyThayDoi.AsNoTracking()
            .Where(x => x.TenBang == "so_hoc_tap" && x.ThoiGian >= tuLuc && EF.Functions.JsonExists(x.GiaTriMoi!, "ly_do_sua"))
            .Join(db.SoHocTap.Where(s => s.LopHoc.CoSoId == coSoId), x => x.BanGhiId, s => s.Id,
                (x, s) => new { x.ThoiGian, x.GiaTriMoi, x.NguoiSua!.HoTen, s.Thang, s.Nam, s.LopHocId, s.LopHoc.TenLop, s.LopHoc.MonHoc.TenMon })
            .ToListAsync();
        ketQua.AddRange(moLai.Select(x => new ViecCanXemDto(x.ThoiGian,
            $"{x.HoTen} mở lại sổ tháng {x.Thang}/{x.Nam} lớp {x.TenLop} môn {x.TenMon}. Lý do: " +
            JsonDocument.Parse(x.GiaTriMoi!).RootElement.GetProperty("ly_do_sua").GetString(), null, x.LopHocId)));

        var dau = NgayGio.DauThang(homNay.Year, homNay.Month);
        var loiDacBiet = await db.DiemDanh.AsNoTracking()
            .Where(x => x.BuoiHoc.LopHoc.CoSoId == coSoId && x.BuoiHoc.Ngay >= dau && x.Loi.Any(l => l.LoaiLoi.LaLoiDacBiet))
            .GroupBy(x => new { x.HocSinhId, x.HocSinh.HoTen, x.HocSinh.MaHs, x.BuoiHoc.LopHocId, x.BuoiHoc.LopHoc.TenLop, x.BuoiHoc.LopHoc.MonHoc.TenMon })
            .Where(x => x.Count() >= 2)
            .Select(x => new { x.Key, SoBuoi = x.Count(), NgayCuoi = x.Max(d => d.BuoiHoc.Ngay) }).ToListAsync();
        ketQua.AddRange(loiDacBiet.Select(x => new ViecCanXemDto(x.NgayCuoi.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
            $"{x.Key.HoTen} ({x.Key.MaHs}) lớp {x.Key.TenLop} môn {x.Key.TenMon} có {x.SoBuoi} buổi mắc lỗi đặc biệt trong tháng. Cần mời phụ huynh.",
            x.Key.HocSinhId, x.Key.LopHocId)));

        var hetDinhChi = await db.LichSuTrangThai.AsNoTracking()
            .Where(x => x.CoSoId == coSoId && x.LyDo == ThuHocPhiService.LyDoHetNo && x.NgayApDung >= homNay.AddDays(-30))
            .Select(x => new { x.HocSinhId, x.HocSinh.HoTen, x.HocSinh.MaHs, x.NgayApDung }).ToListAsync();
        ketQua.AddRange(hetDinhChi.Select(x => new ViecCanXemDto(x.NgayApDung.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
            $"{x.HoTen} ({x.MaHs}) đã nộp đủ nợ học phí, được học lại.", x.HocSinhId, null)));

        var mocHaiThang = homNay.AddMonths(-2);
        var noLau = await db.HocSinh.AsNoTracking()
            .Where(x => x.TrangThai != TrangThaiHocSinh.DinhChi && x.TrangThai != TrangThaiHocSinh.NghiHan
                && x.PhieuHocPhi.Any(p => p.CoSoId == coSoId && p.TrangThai != TrangThaiPhieu.DaNop && p.HanNop < mocHaiThang))
            .Select(x => new { x.Id, x.HoTen, x.MaHs }).ToListAsync();
        ketQua.AddRange(noLau.Select(x => new ViecCanXemDto(bayGio, $"{x.HoTen} ({x.MaHs}) nợ học phí quá 2 tháng. Xem xét đình chỉ.", x.Id, null)));

        return ketQua.OrderByDescending(x => x.ThoiGian).ToList();
    }
}
