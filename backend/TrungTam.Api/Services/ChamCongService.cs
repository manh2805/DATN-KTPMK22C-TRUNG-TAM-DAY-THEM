using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC15: chấm công giáo viên, quản sinh từ buổi học đã điểm danh.</summary>
public class ChamCongService(AppDbContext db, NguoiDungHienTai nguoiDung, BuoiHocService buoiHocService)
{
    /// <summary>Một buổi công cần có, tính từ điểm danh và phân công.</summary>
    private record CongCanCo(int BuoiHocId, int NhanSuId, LoaiCong Loai, DateOnly Ngay);

    private static readonly Expression<Func<ChamCong, ChamCongDto>> SangDto = x => new ChamCongDto(x.Id, x.NhanSuId, x.NhanSu.HoTen,
        x.BuoiHocId, x.BuoiHoc.LopHocId, x.BuoiHoc.LopHoc.TenLop, x.BuoiHoc.LopHoc.MonHoc.TenMon, x.BuoiHoc.LopHoc.CoSo.TenCoSo,
        x.Loai, x.Ngay, x.BuoiHoc.Ngay, x.BuoiHoc.GioBatDau, x.BuoiHoc.GioKetThuc, x.DuocTinh, x.BaoSai, x.ChoXuLy, x.GhiChu,
        x.NguoiSua!.HoTen);

    // ----- Xem công -----

    public async Task<BangCongDto> LayTheoThang(int coSoId, short thang, short nam)
    {
        KiemTraXem(coSoId);
        var ky = await CapNhatCong(coSoId, thang, nam);
        var cong = await CongCuaKy(ky).AsNoTracking().OrderBy(x => x.Ngay).ThenBy(x => x.BuoiHoc.GioBatDau)
            .ThenBy(x => x.BuoiHoc.LopHoc.TenLop).ThenBy(x => x.Loai).ThenBy(x => x.Id).Select(SangDto).ToListAsync();
        return new BangCongDto(await SangKyDto(ky), await ChuaDiemDanh(ky).CountAsync(), cong);
    }

    /// <summary>Quản lý trung tâm, quản lý cơ sở, kế toán được xem công và lương của cơ sở.</summary>
    public void KiemTraXem(int coSoId)
    {
        if (!nguoiDung.LaQuanLyTrungTam) nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo, MaVaiTro.KeToan);
    }

    public async Task<List<ChamCongDto>> LayCuaToi(KyLuong ky)
    {
        var nhanSuId = nguoiDung.Id;
        return await CongCuaKy(ky).AsNoTracking().Where(x => x.NhanSuId == nhanSuId)
            .OrderBy(x => x.Ngay).ThenBy(x => x.BuoiHoc.GioBatDau).Select(SangDto).ToListAsync();
    }

    /// <summary>Các buổi công làm trong tháng ở các lớp của cơ sở.</summary>
    public IQueryable<ChamCong> CongCuaKy(KyLuong ky)
    {
        var dau = NgayGio.DauThang(ky.Nam, ky.Thang);
        var cuoi = NgayGio.CuoiThang(ky.Nam, ky.Thang);
        return db.ChamCong.Where(x => x.BuoiHoc.LopHoc.CoSoId == ky.CoSoId && x.Ngay >= dau && x.Ngay <= cuoi);
    }

    public async Task<KyLuongDto> SangKyDto(KyLuong ky)
    {
        // Kỳ đang chấm công thì công vừa được cập nhật nên không có phần phát sinh.
        var soPhatSinh = 0;
        if (ky.TrangThai != TrangThaiKyLuong.DangChamCong)
        {
            var daCo = (await CongCuaKy(ky).Select(x => new CongCanCo(x.BuoiHocId, x.NhanSuId, x.Loai, x.Ngay)).ToListAsync()).ToHashSet();
            soPhatSinh = (await TinhCong(ky)).Count(x => !daCo.Contains(x));
        }
        var ten = await db.KyLuong.Where(x => x.Id == ky.Id)
            .Select(x => new { x.CoSo.TenCoSo, NguoiDuyet = x.NguoiDuyet!.HoTen, NguoiChot = x.NguoiChot!.HoTen }).SingleAsync();
        return new KyLuongDto(ky.CoSoId, ten.TenCoSo, ky.Thang, ky.Nam, ky.TrangThai, ten.NguoiDuyet, ky.NgayDuyet, ten.NguoiChot,
            ky.NgayChot, ky.LyDoMoLai, soPhatSinh);
    }

    // ----- Tạo công từ điểm danh -----

    /// <summary>Lấy kỳ lương, kỳ chưa duyệt thì cập nhật công theo điểm danh và phân công mới nhất.</summary>
    public async Task<KyLuong> CapNhatCong(int coSoId, short thang, short nam)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var ky = await KhoaKy(coSoId, thang, nam);
        await TaoCong(ky);
        await giaoDich.CommitAsync();
        return ky;
    }

    /// <summary>Lấy kỳ lương để sửa, chưa có thì tạo. Khóa dòng để hai người không cùng lúc duyệt hoặc chốt.</summary>
    public async Task<KyLuong> KhoaKy(int coSoId, short thang, short nam)
    {
        if (NgayGio.DauThang(nam, thang) > NgayGio.HomNay())
            throw new LoiNghiepVu("Chưa đến tháng này nên chưa có công.", "thang");
        if (!await db.CoSo.AnyAsync(x => x.Id == coSoId))
            throw LoiNghiepVu.KhongTimThay("Không tìm thấy cơ sở.");
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO ky_luong (co_so_id, thang, nam) VALUES ({coSoId}, {thang}, {nam}) ON CONFLICT DO NOTHING");
        return await db.KyLuong.FromSql(
            $"SELECT * FROM ky_luong WHERE co_so_id = {coSoId} AND thang = {thang} AND nam = {nam} FOR UPDATE").SingleAsync();
    }

    /// <summary>
    /// So công đã có với công cần có: thiếu thì thêm, thừa thì bỏ.
    /// Dòng quản lý cơ sở đã sửa hoặc thêm tay thì giữ nguyên.
    /// </summary>
    public async Task TaoCong(KyLuong ky)
    {
        if (ky.TrangThai != TrangThaiKyLuong.DangChamCong) return;
        var canCo = await TinhCong(ky);
        var daCo = await CongCuaKy(ky).ToListAsync();
        var khoaDaCo = daCo.Select(x => new CongCanCo(x.BuoiHocId, x.NhanSuId, x.Loai, x.Ngay)).ToHashSet();

        db.ChamCong.RemoveRange(daCo.Where(x => x.NguoiSuaId == null
            && !canCo.Contains(new CongCanCo(x.BuoiHocId, x.NhanSuId, x.Loai, x.Ngay))));
        db.ChamCong.AddRange(canCo.Where(x => !khoaDaCo.Contains(x)).Select(x => new ChamCong
        {
            BuoiHocId = x.BuoiHocId, NhanSuId = x.NhanSuId, Loai = x.Loai, Ngay = x.Ngay
        }));
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Buổi đã điểm danh thì người được phân công hôm đó có một công. Hôm có người dạy thay thì tính cho người dạy thay,
    /// không tính cho giáo viên chính. Học bù thì tính cho người dạy bù, mỗi buổi đã nghỉ trong một ngày bù là một công.
    /// </summary>
    private async Task<HashSet<CongCanCo>> TinhCong(KyLuong ky)
    {
        var dau = NgayGio.DauThang(ky.Nam, ky.Thang);
        var cuoi = NgayGio.CuoiThang(ky.Nam, ky.Thang);
        var buoiHoc = await db.BuoiHoc.Where(x => x.LopHoc.CoSoId == ky.CoSoId && x.Ngay >= dau && x.Ngay <= cuoi
            && x.TrangThai == TrangThaiBuoi.DaHoc).Select(x => new { x.Id, x.LopHocId, x.Ngay }).ToListAsync();
        var phanCong = (await db.PhanCong.AsNoTracking().Where(x => x.LopHoc.CoSoId == ky.CoSoId && x.TuNgay <= cuoi
            && (x.DenNgay == null || x.DenNgay >= dau)).ToListAsync()).ToLookup(x => x.LopHocId);

        var ketQua = new HashSet<CongCanCo>();
        foreach (var buoi in buoiHoc)
        {
            var homDo = phanCong[buoi.LopHocId].Where(x => x.TuNgay <= buoi.Ngay && (x.DenNgay == null || x.DenNgay >= buoi.Ngay)).ToList();
            var coDayThay = homDo.Any(x => x.NhiemVu == NhiemVu.GiaoVienDayThay);
            foreach (var x in homDo.Where(x => x.NhiemVu != NhiemVu.GiaoVienChinh || !coDayThay))
                ketQua.Add(new CongCanCo(buoi.Id, x.NhanSuId, SangLoaiCong(x.NhiemVu), buoi.Ngay));
        }

        var dayBu = await db.DiemDanh.Where(x => x.BuoiHoc.LopHoc.CoSoId == ky.CoSoId && x.TrangThai == TrangThaiDiemDanh.HocBu
                && x.NguoiDayBuId != null && x.NgayHocBu >= dau && x.NgayHocBu <= cuoi)
            .Select(x => new { x.BuoiHocId, NhanSuId = x.NguoiDayBuId!.Value, Ngay = x.NgayHocBu!.Value }).Distinct().ToListAsync();
        ketQua.UnionWith(dayBu.Select(x => new CongCanCo(x.BuoiHocId, x.NhanSuId, LoaiCong.DayBu, x.Ngay)));
        return ketQua;
    }

    public static LoaiCong SangLoaiCong(NhiemVu nhiemVu) => nhiemVu switch
    {
        NhiemVu.GiaoVienChinh => LoaiCong.DayChinh,
        NhiemVu.GiaoVienDayThay => LoaiCong.DayThay,
        _ => LoaiCong.QuanSinh
    };

    private IQueryable<BuoiHoc> ChuaDiemDanh(KyLuong ky)
    {
        var dau = NgayGio.DauThang(ky.Nam, ky.Thang);
        var homNay = NgayGio.HomNay();
        var sauThang = dau.AddMonths(1);
        return buoiHocService.ChuaDiemDanh(ky.CoSoId, sauThang < homNay ? sauThang : homNay).Where(x => x.Ngay >= dau);
    }

    // ----- Kiểm tra và sửa công -----

    /// <summary>Giáo viên, quản sinh báo một buổi công của mình bị sai.</summary>
    public async Task BaoSai(int id, string noiDung)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var cong = await LayDeSua(id, x => x.NhanSuId == nguoiDung.Id);
        cong.BaoSai = noiDung.Trim();
        cong.ChoXuLy = true;
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Quản lý cơ sở sửa một buổi công hoặc trả lời lần báo sai.</summary>
    public async Task Sua(int id, ChamCongSuaDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var coSo = nguoiDung.CacCoSo(MaVaiTro.QuanLyCoSo);
        var cong = await LayDeSua(id, x => coSo.Contains(x.BuoiHoc.LopHoc.CoSoId));
        cong.DuocTinh = dto.DuocTinh;
        cong.GhiChu = dto.GhiChu.Trim();
        cong.ChoXuLy = false;
        cong.NguoiSuaId = nguoiDung.Id;
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Quản lý cơ sở thêm công cho người làm đột xuất, không có trong phân công của lớp.</summary>
    public async Task Them(ChamCongThemDto dto)
    {
        if (dto.Loai is not (LoaiCong.DayThay or LoaiCong.QuanSinh))
            throw new LoiNghiepVu("Chỉ thêm tay công dạy thay hoặc quản sinh.", "loai");
        var buoi = await db.BuoiHoc.AsNoTracking().Include(x => x.LopHoc).FirstOrDefaultAsync(x => x.Id == dto.BuoiHocId)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy buổi học.");
        nguoiDung.KiemTraQuyen(buoi.LopHoc.CoSoId, MaVaiTro.QuanLyCoSo);
        if (buoi.TrangThai != TrangThaiBuoi.DaHoc)
            throw new LoiNghiepVu("Buổi học chưa điểm danh nên chưa có công.", "buoiHocId");
        var maVaiTro = dto.Loai == LoaiCong.QuanSinh ? MaVaiTro.QuanSinh : MaVaiTro.GiaoVien;
        if (!await db.NhanSuVaiTro.AnyAsync(x => x.NhanSuId == dto.NhanSuId && x.CoSoId == buoi.LopHoc.CoSoId && x.VaiTro.MaVaiTro == maVaiTro))
            throw new LoiNghiepVu("Người này không có vai trò phù hợp ở cơ sở của lớp.", "nhanSuId");

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var ky = await KhoaKy(buoi.LopHoc.CoSoId, (short)buoi.Ngay.Month, (short)buoi.Ngay.Year);
        KiemTraDangChamCong(ky);
        await TaoCong(ky);
        var cuaBuoi = await db.ChamCong.Where(x => x.BuoiHocId == buoi.Id && x.Loai != LoaiCong.DayBu).ToListAsync();
        if (cuaBuoi.Any(x => x.NhanSuId == dto.NhanSuId && x.DuocTinh))
            throw LoiNghiepVu.XungDot("Người này đã có công ở buổi học này.", "nhanSuId");

        // Mỗi buổi chỉ tính công một giáo viên, nên thêm người dạy thay thì bỏ công của giáo viên kia.
        if (dto.Loai == LoaiCong.DayThay)
            foreach (var x in cuaBuoi.Where(x => x.Loai != LoaiCong.QuanSinh && x.DuocTinh))
            {
                x.DuocTinh = false;
                x.ChoXuLy = false;
                x.GhiChu = "Có người dạy thay";
                x.NguoiSuaId = nguoiDung.Id;
            }

        var cong = cuaBuoi.FirstOrDefault(x => x.NhanSuId == dto.NhanSuId && x.Loai == dto.Loai);
        if (cong == null)
        {
            cong = new ChamCong { BuoiHocId = buoi.Id, NhanSuId = dto.NhanSuId, Loai = dto.Loai, Ngay = buoi.Ngay };
            db.ChamCong.Add(cong);
        }
        cong.DuocTinh = true;
        cong.ChoXuLy = false;
        cong.GhiChu = dto.GhiChu.Trim();
        cong.NguoiSuaId = nguoiDung.Id;
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Lấy một dòng công để sửa khi kỳ còn đang chấm công. Dòng không thuộc quyền thì báo không tìm thấy.</summary>
    private async Task<ChamCong> LayDeSua(int id, Expression<Func<ChamCong, bool>> duocPhep)
    {
        var tam = await db.ChamCong.AsNoTracking().Where(duocPhep).Where(x => x.Id == id)
            .Select(x => new { x.Ngay, x.BuoiHoc.LopHoc.CoSoId }).FirstOrDefaultAsync()
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy buổi công.");
        KiemTraDangChamCong(await KhoaKy(tam.CoSoId, (short)tam.Ngay.Month, (short)tam.Ngay.Year));
        return await db.ChamCong.SingleAsync(x => x.Id == id);
    }

    private static void KiemTraDangChamCong(KyLuong ky)
    {
        if (ky.TrangThai != TrangThaiKyLuong.DangChamCong)
            throw LoiNghiepVu.XungDot($"Công tháng {ky.Thang}/{ky.Nam} đã duyệt nên không sửa được nữa.");
    }

    // ----- Duyệt công -----

    /// <summary>Quản lý cơ sở duyệt công cả tháng để kế toán tính lương.</summary>
    public async Task Duyet(int coSoId, short thang, short nam)
    {
        nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo);
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var ky = await KhoaKy(coSoId, thang, nam);
        KiemTraDangChamCong(ky);
        if (NgayGio.CuoiThang(nam, thang) >= NgayGio.HomNay())
            throw new LoiNghiepVu("Tháng này chưa kết thúc nên chưa duyệt công được.");
        await TaoCong(ky);

        var thieu = await ChuaDiemDanh(ky).OrderBy(x => x.Ngay).Select(x => new { x.LopHoc.TenLop, x.Ngay }).ToListAsync();
        if (thieu.Count > 0)
            throw new LoiNghiepVu($"Còn {thieu.Count} buổi chưa điểm danh: " +
                string.Join(", ", thieu.Take(5).Select(x => $"{x.TenLop} ngày {x.Ngay:dd/MM}")) + (thieu.Count > 5 ? "..." : "."));
        var choXuLy = await CongCuaKy(ky).CountAsync(x => x.ChoXuLy);
        if (choXuLy > 0)
            throw new LoiNghiepVu($"Còn {choXuLy} buổi công bị báo sai chưa xem.");
        if (!await CongCuaKy(ky).AnyAsync())
            throw new LoiNghiepVu("Tháng này chưa có buổi công nào.");

        ky.TrangThai = TrangThaiKyLuong.DaDuyetCong;
        ky.NguoiDuyetId = nguoiDung.Id;
        ky.NgayDuyet = DateTime.UtcNow;
        ky.LyDoMoLai = null;
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Công đã duyệt mà còn sai: quản lý cơ sở bỏ duyệt hoặc kế toán trả lại, phải có lý do.</summary>
    public async Task TraLai(MoLaiKyLuongDto dto)
    {
        nguoiDung.KiemTraQuyen(dto.CoSoId, MaVaiTro.QuanLyCoSo, MaVaiTro.KeToan);
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var ky = await KhoaKy(dto.CoSoId, dto.Thang, dto.Nam);
        if (ky.TrangThai != TrangThaiKyLuong.DaDuyetCong)
            throw LoiNghiepVu.XungDot(ky.TrangThai == TrangThaiKyLuong.DaChot
                ? "Kỳ lương đã chốt. Quản lý trung tâm mở lại kỳ lương thì mới trả công về được."
                : "Công tháng này chưa duyệt.");
        ky.TrangThai = TrangThaiKyLuong.DangChamCong;
        ky.NguoiDuyetId = null;
        ky.NgayDuyet = null;
        ky.LyDoMoLai = dto.LyDo.Trim();
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }
}
