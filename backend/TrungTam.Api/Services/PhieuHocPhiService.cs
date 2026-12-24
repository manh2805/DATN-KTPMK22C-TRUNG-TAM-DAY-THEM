using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC10: lập phiếu học phí tháng, phiếu học đuổi và xem phiếu.</summary>
public class PhieuHocPhiService(AppDbContext db, NguoiDungHienTai nguoiDung, DanhSachLopService danhSachLop,
    BuoiHocService buoiHocService)
{
    // ----- Xem phiếu -----

    public async Task<TrangKetQua<PhieuHocPhiDto>> LayDanhSach(int coSoId, short? thang, short? nam, LoaiPhieu? loai,
        TrangThaiPhieu? trangThai, string? tuKhoa, int trang, int soDong)
    {
        KiemTraXem(coSoId);
        await XetQuaHan(x => x.CoSoId == coSoId);
        var truyVan = DayDu().AsNoTracking().Where(x => x.CoSoId == coSoId
            && (thang == null || x.Thang == thang) && (nam == null || x.Nam == nam)
            && (loai == null || x.Loai == loai) && (trangThai == null || x.TrangThai == trangThai));
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var chuoi = $"%{tuKhoa.Trim()}%";
            truyVan = truyVan.Where(x => EF.Functions.ILike(x.HocSinh.HoTen, chuoi) || EF.Functions.ILike(x.HocSinh.MaHs, chuoi)
                || EF.Functions.ILike(x.SoPhieu, chuoi));
        }
        var tongSo = await truyVan.CountAsync();
        var phieu = await truyVan.OrderByDescending(x => x.Nam).ThenByDescending(x => x.Thang)
            .ThenBy(x => x.HocSinh.MaHs).ThenBy(x => x.Id).Skip((trang - 1) * soDong).Take(soDong).ToListAsync();
        return new TrangKetQua<PhieuHocPhiDto>(await SangDto(phieu), tongSo, trang, soDong);
    }

    public async Task<PhieuHocPhiDto> Lay(int id)
    {
        await XetQuaHan(x => x.Id == id);
        var phieu = await DayDu().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy phiếu học phí.");
        KiemTraXem(phieu.CoSoId);
        return (await SangDto([phieu]))[0];
    }

    /// <summary>Tổng phải thu, đã thu, còn nợ của một tháng.</summary>
    public async Task<TongHopHocPhiDto> LayTongHop(int coSoId, short thang, short nam)
    {
        KiemTraXem(coSoId);
        await XetQuaHan(x => x.CoSoId == coSoId);
        var phieu = await DayDu().AsNoTracking().Where(x => x.CoSoId == coSoId && x.Thang == thang && x.Nam == nam).ToListAsync();
        return new TongHopHocPhiDto(phieu.Count, phieu.Count(x => x.TrangThai == TrangThaiPhieu.DaNop),
            phieu.Sum(x => x.TongTien), phieu.Sum(x => x.TongTien - x.ConNo), phieu.Sum(x => x.ConNo));
    }

    /// <summary>Quản lý trung tâm, quản lý cơ sở, kế toán được xem học phí.</summary>
    public void KiemTraXem(int coSoId)
    {
        if (!nguoiDung.LaQuanLyTrungTam) nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo, MaVaiTro.KeToan);
    }

    /// <summary>Phiếu kèm mọi dữ liệu để tính tổng tiền, đã nộp, còn nợ.</summary>
    public IQueryable<PhieuHocPhi> DayDu() =>
        db.PhieuHocPhi.Include(x => x.HocSinh)
            .Include(x => x.ChiTiet).ThenInclude(x => x.LopHoc).ThenInclude(x => x.MonHoc)
            .Include(x => x.ChiTiet).ThenInclude(x => x.GiamHocPhi)
            .Include(x => x.ThanhToan).ThenInclude(x => x.NguoiThu)
            .Include(x => x.HoanHocPhi)
            .AsSplitQuery();

    /// <summary>
    /// Bỏ khuyến học của các phiếu đã quá hạn mà chưa nộp đủ. Chạy mỗi khi xem nợ
    /// nên số còn nợ luôn đúng, không phải chờ đến lần nộp sau.
    /// </summary>
    public async Task XetQuaHan(System.Linq.Expressions.Expression<Func<PhieuHocPhi, bool>> loc)
    {
        var homNay = NgayGio.HomNay();
        var quaHan = await DayDu().Where(loc)
            .Where(x => !x.MatKhuyenHoc && x.HanNop < homNay && x.TrangThai != TrangThaiPhieu.DaNop
                && x.ChiTiet.Any(c => c.GiamHocPhi!.Loai == LoaiGiam.KhuyenHoc)).ToListAsync();
        quaHan.ForEach(x => x.CapNhat(homNay));
        if (quaHan.Count > 0) await db.SaveChangesAsync();
    }

    public async Task<List<PhieuHocPhiDto>> SangDto(List<PhieuHocPhi> phieu)
    {
        var hocSinhIds = phieu.Select(x => x.HocSinhId).Distinct().ToList();
        var conNo = (await DayDu().AsNoTracking()
            .Where(x => hocSinhIds.Contains(x.HocSinhId) && x.TrangThai != TrangThaiPhieu.DaNop).ToListAsync())
            .ToLookup(x => x.HocSinhId);
        return phieu.Select(x => new PhieuHocPhiDto(x.Id, x.SoPhieu, x.Loai, x.HocSinhId, x.HocSinh.MaHs, x.HocSinh.HoTen,
            x.HocSinh.Khoi, x.CoSoId, x.Thang, x.Nam, x.NgayPhatHanh, x.HanNop,
            x.ChiTiet.OrderBy(c => c.LopHoc.MonHocId).ThenByDescending(c => c.DonGia).Select(c => new ChiTietHocPhiDto(c.LopHocId,
                c.LopHoc.TenLop, c.LopHoc.MonHoc.TenMon, c.SoBuoi, c.DonGia, c.GiamHocPhi?.Loai, c.PhanTramGiam,
                c.TienGiayKiemTra, c.ThanhTien(x.MatKhuyenHoc))).ToList(),
            x.DieuChinh, x.LyDoDieuChinh, x.MatKhuyenHoc, x.TongTien, x.DaNop, x.ConNo, x.TrangThai,
            conNo[x.HocSinhId].Where(p => p.Id != x.Id && (p.Nam, p.Thang).CompareTo((x.Nam, x.Thang)) < 0).Sum(p => p.ConNo),
            x.ThanhToan.OrderBy(t => t.NgayNop).ThenBy(t => t.Id)
                .Select(t => new ThanhToanDto(t.Id, t.SoTien, t.NgayNop, t.HinhThuc, t.NguoiThu.HoTen, t.GhiChu)).ToList())).ToList();
    }

    // ----- Phiếu tháng -----

    /// <summary>Tính thử các phiếu còn phải phát hành trong tháng, chưa lưu.</summary>
    public async Task<List<PhieuHocPhiDto>> XemTruoc(LapPhieuThangDto dto)
    {
        nguoiDung.KiemTraQuyen(dto.CoSoId, MaVaiTro.KeToan);
        return await SangDto(await LapPhieuThang(dto.CoSoId, dto.Thang, dto.Nam, null));
    }

    /// <summary>Phát hành phiếu, trả về số phiếu. Chạy lại chỉ thêm em mới hoặc môn mới, không tính tiền hai lần.</summary>
    public async Task<int> PhatHanh(PhatHanhPhieuDto dto)
    {
        nguoiDung.KiemTraQuyen(dto.CoSoId, MaVaiTro.KeToan);
        if (NgayGio.DauThang(dto.Nam, dto.Thang) > NgayGio.HomNay())
            throw new LoiNghiepVu("Chưa đến tháng này nên chỉ xem trước, chưa phát hành được.", "thang");

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        // Khóa học sinh của cơ sở để hai kế toán không cùng lúc lập hai phiếu cho một em.
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM hoc_sinh WHERE co_so_id = {dto.CoSoId} ORDER BY id FOR UPDATE");
        var phieu = await LapPhieuThang(dto.CoSoId, dto.Thang, dto.Nam, dto.HocSinhIds);
        db.PhieuHocPhi.AddRange(phieu.Where(x => x.Id == 0));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return phieu.Count;
    }

    private async Task<List<PhieuHocPhi>> LapPhieuThang(int coSoId, short thang, short nam, List<int>? hocSinhIds)
    {
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        var homNay = NgayGio.HomNay();

        // Lớp học đuổi có phiếu riêng, lớp tăng cường miễn phí.
        var lopHoc = await db.LopHoc.Include(x => x.MonHoc).Where(x => x.CoSoId == coSoId && x.NgayKhaiGiang <= cuoi
            && x.HinhThuc != HinhThucLop.HocDuoi && x.DonGia > 0).ToListAsync();
        var lopIds = lopHoc.Select(x => x.Id).ToList();
        await buoiHocService.TaoTheoLich(db.LopHoc.Where(x => lopIds.Contains(x.Id)), dau, cuoi);

        var buoiHoc = (await db.BuoiHoc.AsNoTracking().Where(x => lopIds.Contains(x.LopHocId) && x.Ngay >= dau && x.Ngay <= cuoi
            && x.TrangThai != TrangThaiBuoi.DaHuy).ToListAsync()).ToLookup(x => x.LopHocId);
        var hocSinhTheoLop = await danhSachLop.Lay(lopIds, dau, cuoi);
        var giam = (await db.GiamHocPhi.Where(x => x.DangKyHoc.HocSinh.DangKyHoc.Any(d => d.XepLop.Any(l => lopIds.Contains(l.LopHocId)))
            && x.TuNgay <= cuoi && (x.DenNgay == null || x.DenNgay >= dau)).Include(x => x.DangKyHoc).ToListAsync())
            .ToLookup(x => (x.DangKyHoc.HocSinhId, x.DangKyHoc.MonHocId));
        var giaGiay = await db.BangGia.Where(x => x.LoaiPhi == LoaiPhi.GiayKiemTra && x.ApDungTu <= cuoi)
            .OrderByDescending(x => x.ApDungTu).Select(x => x.DonGia).FirstOrDefaultAsync();
        var daCo = await DayDu().Where(x => x.CoSoId == coSoId && x.Thang == thang && x.Nam == nam && x.Loai == LoaiPhieu.HangThang)
            .ToDictionaryAsync(x => x.HocSinhId);

        var ketQua = new Dictionary<int, PhieuHocPhi>();
        foreach (var lop in lopHoc.OrderBy(x => x.MonHocId).ThenBy(x => x.Id))
            foreach (var h in hocSinhTheoLop[lop.Id])
            {
                if (hocSinhIds != null && !hocSinhIds.Contains(h.HocSinh.Id)) continue;
                // Vào lớp giữa tháng thì chỉ tính các buổi từ hôm vào lớp.
                var cacBuoi = buoiHoc[lop.Id].Where(x => h.CoHoc(x.Ngay)).ToList();
                if (cacBuoi.Count == 0) continue;

                var phieu = daCo.GetValueOrDefault(h.HocSinh.Id) ?? ketQua.GetValueOrDefault(h.HocSinh.Id);
                // Môn này đã tính tiền ở phiếu đã phát hành thì bỏ qua, kể cả khi em chuyển sang lớp khác.
                if (phieu != null && phieu.ChiTiet.Any(x => x.Id != 0 && x.LopHoc.MonHocId == lop.MonHocId)) continue;

                phieu ??= new PhieuHocPhi
                {
                    SoPhieu = TaoSoPhieu(LoaiPhieu.HangThang, nam, thang, coSoId, h.HocSinh.MaHs),
                    HocSinhId = h.HocSinh.Id,
                    CoSoId = coSoId,
                    Thang = thang,
                    Nam = nam,
                    NgayPhatHanh = homNay,
                    NguoiLapId = nguoiDung.Id
                };
                ketQua[h.HocSinh.Id] = phieu;

                var khoanGiam = giam[(h.HocSinh.Id, lop.MonHocId)].OrderByDescending(x => x.PhanTram).ThenByDescending(x => x.Loai).FirstOrDefault();
                // Giấy kiểm tra tính một lần cho mỗi môn trong tháng, miễn học phí thì không thu.
                var thuTienGiay = khoanGiam?.Loai != LoaiGiam.MienHocPhi && cacBuoi.Any(x => x.CoKiemTra)
                    && phieu.ChiTiet.All(x => x.LopHoc.MonHocId != lop.MonHocId || x.TienGiayKiemTra == 0);
                phieu.ChiTiet.Add(new ChiTietHocPhi
                {
                    LopHocId = lop.Id,
                    LopHoc = lop,
                    SoBuoi = (short)cacBuoi.Count,
                    DonGia = lop.DonGia!.Value,
                    GiamHocPhi = khoanGiam,
                    PhanTramGiam = khoanGiam?.PhanTram ?? 0,
                    TienGiayKiemTra = thuTienGiay ? giaGiay : 0
                });
            }

        // Gắn học sinh từ CSDL để hiện tên, không dùng bản đọc kèm danh sách lớp vì bản đó chỉ để xem.
        var idCanLay = ketQua.Keys.ToList();
        var hocSinh = await db.HocSinh.Where(x => idCanLay.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        foreach (var phieu in ketQua.Values)
        {
            phieu.HocSinh = hocSinh[phieu.HocSinhId];
            phieu.HanNop = TinhHocPhi.HanNop(nam, thang, homNay);
            phieu.CapNhat(homNay);
        }
        return ketQua.Values.OrderBy(x => x.HocSinh.MaHs).ToList();
    }

    /// <summary>Ví dụ HP2612-1-HS00005: học phí tháng 12/2026, cơ sở 1, học sinh HS00005. HD là phiếu học đuổi.</summary>
    public static string TaoSoPhieu(LoaiPhieu loai, short nam, short thang, int coSoId, string maHs) =>
        $"{(loai == LoaiPhieu.HangThang ? "HP" : "HD")}{nam % 100:00}{thang:00}-{coSoId}-{maHs}";

    /// <summary>Kế toán sửa số tiền của phiếu, phải ghi lý do.</summary>
    public async Task DieuChinh(int id, DieuChinhPhieuDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var phieu = await LayDeSua(id);
        if (dto.SoTien != Math.Truncate(dto.SoTien))
            throw new LoiNghiepVu("Số tiền phải là số nguyên đồng.", "soTien");
        phieu.DieuChinh = dto.SoTien;
        phieu.LyDoDieuChinh = dto.SoTien == 0 ? null : dto.LyDo.Trim();
        if (phieu.TongTien < 0 || phieu.ConNo < 0)
            throw new LoiNghiepVu($"Phụ huynh đã nộp {phieu.DaNop:N0}đ, số tiền của phiếu không được nhỏ hơn số này.", "soTien");
        phieu.CapNhat(NgayGio.HomNay());
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Lấy phiếu để kế toán sửa. Khóa dòng học sinh để việc thu tiền, sửa phiếu của em đó làm lần lượt.</summary>
    public async Task<PhieuHocPhi> LayDeSua(int id)
    {
        var tam = await db.PhieuHocPhi.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy phiếu học phí.");
        nguoiDung.KiemTraQuyen(tam.CoSoId, MaVaiTro.KeToan);
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM hoc_sinh WHERE id = {tam.HocSinhId} FOR UPDATE");
        return await DayDu().SingleAsync(x => x.Id == id);
    }

    // ----- Phiếu học đuổi -----

    /// <summary>Học sinh ở các lớp học đuổi của cơ sở, cả em đã học xong trong 2 tháng gần đây.</summary>
    public async Task<List<HocDuoiHocPhiDto>> LayHocDuoi(int coSoId)
    {
        KiemTraXem(coSoId);
        var tuNgay = NgayGio.HomNay().AddMonths(-2);
        return await db.XepLop.AsNoTracking()
            .Where(x => x.LopHoc.CoSoId == coSoId && x.LopHoc.HinhThuc == HinhThucLop.HocDuoi
                && (x.NgayKetThuc == null || x.NgayKetThuc >= tuNgay))
            .OrderBy(x => x.LopHoc.TenLop).ThenBy(x => x.DangKyHoc.HocSinh.MaHs)
            .Select(x => new HocDuoiHocPhiDto(x.DangKyHoc.HocSinhId, x.DangKyHoc.HocSinh.MaHs, x.DangKyHoc.HocSinh.HoTen,
                x.LopHocId, x.LopHoc.TenLop, x.LopHoc.MonHoc.TenMon, x.NgayBatDau,
                x.NgayKetThuc != null || x.NguoiXacNhanDatId != null,
                db.DiemDanh.Count(d => d.BuoiHoc.LopHocId == x.LopHocId && d.HocSinhId == x.DangKyHoc.HocSinhId
                    && d.TrangThai != TrangThaiDiemDanh.Nghi),
                db.ChiTietHocPhi.Where(c => c.LopHocId == x.LopHocId && c.PhieuHocPhi.HocSinhId == x.DangKyHoc.HocSinhId)
                    .Select(c => (int?)c.PhieuHocPhiId).FirstOrDefault()))
            .ToListAsync();
    }

    /// <summary>Thu trước theo số buổi ước lượng, giá tính theo số em đang ở lớp học đuổi.</summary>
    public async Task<int> LapPhieuHocDuoi(PhieuHocDuoiNhapDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM hoc_sinh WHERE id = {dto.HocSinhId} FOR UPDATE");
        var lop = await db.LopHoc.FirstOrDefaultAsync(x => x.Id == dto.LopHocId && x.HinhThuc == HinhThucLop.HocDuoi)
            ?? throw new LoiNghiepVu("Lớp này không phải lớp học đuổi.", "lopHocId");
        nguoiDung.KiemTraQuyen(lop.CoSoId, MaVaiTro.KeToan);
        var hocSinh = await db.HocSinh.FirstOrDefaultAsync(x => x.Id == dto.HocSinhId
            && x.DangKyHoc.Any(d => d.XepLop.Any(l => l.LopHocId == lop.Id)))
            ?? throw new LoiNghiepVu("Học sinh chưa được xếp vào lớp học đuổi này.", "hocSinhId");
        if (await db.ChiTietHocPhi.AnyAsync(x => x.LopHocId == lop.Id && x.PhieuHocPhi.HocSinhId == hocSinh.Id))
            throw LoiNghiepVu.XungDot("Học sinh đã có phiếu học đuổi của lớp này.");

        var homNay = NgayGio.HomNay();
        var soEm = await db.XepLop.CountAsync(x => x.LopHocId == lop.Id && x.NgayKetThuc == null);
        var donGia = TinhHocPhi.GiaHocDuoi(await db.BangGia.AsNoTracking().ToListAsync(), Math.Max(soEm, 1), homNay);

        // Học đuổi hai môn trong cùng tháng thì chung một phiếu.
        var phieu = await DayDu().FirstOrDefaultAsync(x => x.HocSinhId == hocSinh.Id && x.CoSoId == lop.CoSoId
            && x.Thang == homNay.Month && x.Nam == homNay.Year && x.Loai == LoaiPhieu.HocDuoi);
        if (phieu == null)
        {
            phieu = new PhieuHocPhi
            {
                SoPhieu = TaoSoPhieu(LoaiPhieu.HocDuoi, (short)homNay.Year, (short)homNay.Month, lop.CoSoId, hocSinh.MaHs),
                Loai = LoaiPhieu.HocDuoi,
                HocSinhId = hocSinh.Id,
                CoSoId = lop.CoSoId,
                Thang = (short)homNay.Month,
                Nam = (short)homNay.Year,
                NgayPhatHanh = homNay,
                HanNop = homNay, // thu trước khi học
                NguoiLapId = nguoiDung.Id
            };
            db.PhieuHocPhi.Add(phieu);
        }
        phieu.ChiTiet.Add(new ChiTietHocPhi { LopHocId = lop.Id, SoBuoi = dto.SoBuoi, DonGia = donGia });
        phieu.CapNhat(homNay);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return phieu.Id;
    }

    /// <summary>Các mức giá của từng buổi em đã học: buổi có bao nhiêu em có mặt thì lấy giá của mức đó, buổi vắng không tính.</summary>
    public async Task<Dictionary<decimal, short>> DemBuoiHocDuoi(int hocSinhId, int lopHocId)
    {
        var bangGia = await db.BangGia.AsNoTracking().ToListAsync();
        var cacBuoi = await db.DiemDanh.Where(x => x.HocSinhId == hocSinhId && x.BuoiHoc.LopHocId == lopHocId
                && x.TrangThai != TrangThaiDiemDanh.Nghi)
            .Select(x => new { x.BuoiHoc.Ngay, SoEm = x.BuoiHoc.DiemDanh.Count(d => d.TrangThai != TrangThaiDiemDanh.Nghi) })
            .ToListAsync();
        return cacBuoi.GroupBy(x => TinhHocPhi.GiaHocDuoi(bangGia, x.SoEm, x.Ngay)).ToDictionary(x => x.Key, x => (short)x.Count());
    }
}
