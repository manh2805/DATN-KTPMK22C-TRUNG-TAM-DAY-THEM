using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC11: thu tiền, theo dõi nợ, tính lại học đuổi, quyết toán khi nghỉ hẳn.</summary>
public class ThuHocPhiService(AppDbContext db, NguoiDungHienTai nguoiDung, PhieuHocPhiService phieuService,
    HocSinhService hocSinhService)
{
    /// <summary>Lý do ghi vào lịch sử khi học sinh hết đình chỉ, báo cáo cho quản lý cơ sở cũng tìm theo câu này.</summary>
    public const string LyDoHetNo = "Đã nộp đủ nợ học phí";

    // ----- Công nợ -----

    /// <summary>Tìm học sinh theo mã hoặc họ tên, kèm số còn nợ ở cơ sở này.</summary>
    public async Task<TrangKetQua<CongNoDto>> LayCongNo(int coSoId, string? tuKhoa, bool chiConNo, bool noQuaHaiThang,
        int trang, int soDong)
    {
        phieuService.KiemTraXem(coSoId);
        await phieuService.XetQuaHan(x => x.CoSoId == coSoId);
        var homNay = NgayGio.HomNay();
        var mocHaiThang = homNay.AddMonths(-2);

        var truyVan = db.HocSinh.AsNoTracking().Where(x => x.CoSoId == coSoId || x.PhieuHocPhi.Any(p => p.CoSoId == coSoId));
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var chuoi = $"%{tuKhoa.Trim()}%";
            truyVan = truyVan.Where(x => EF.Functions.ILike(x.HoTen, chuoi) || EF.Functions.ILike(x.MaHs, chuoi));
        }
        if (chiConNo)
            truyVan = truyVan.Where(x => x.PhieuHocPhi.Any(p => p.CoSoId == coSoId && p.TrangThai != TrangThaiPhieu.DaNop));
        if (noQuaHaiThang)
            truyVan = truyVan.Where(x => x.PhieuHocPhi.Any(p => p.CoSoId == coSoId && p.TrangThai != TrangThaiPhieu.DaNop
                && p.HanNop < mocHaiThang));

        var tongSo = await truyVan.CountAsync();
        var hocSinh = await truyVan.OrderBy(x => x.MaHs).Skip((trang - 1) * soDong).Take(soDong).ToListAsync();
        var ids = hocSinh.Select(x => x.Id).ToList();
        var phieuNo = (await phieuService.DayDu().AsNoTracking()
            .Where(x => ids.Contains(x.HocSinhId) && x.CoSoId == coSoId && x.TrangThai != TrangThaiPhieu.DaNop).ToListAsync())
            .ToLookup(x => x.HocSinhId);
        var duLieu = hocSinh.Select(h =>
        {
            var no = phieuNo[h.Id].ToList();
            DateOnly? hanCuNhat = no.Count == 0 ? null : no.Min(x => x.HanNop);
            return new CongNoDto(h.Id, h.MaHs, h.HoTen, h.Khoi, h.TrangThai, no.Count, no.Sum(x => x.ConNo), hanCuNhat,
                hanCuNhat != null && TinhHocPhi.NoQuaHaiThang(hanCuNhat.Value, homNay));
        }).ToList();
        return new TrangKetQua<CongNoDto>(duLieu, tongSo, trang, soDong);
    }

    /// <summary>Mọi phiếu của một học sinh và tiền cọc đang giữ.</summary>
    public async Task<HocPhiHocSinhDto> LayHocSinh(int hocSinhId)
    {
        await phieuService.XetQuaHan(x => x.HocSinhId == hocSinhId);
        var hocSinh = await db.HocSinh.AsNoTracking().Include(x => x.DatCoc)
            .Include(x => x.PhuHuynh).ThenInclude(x => x.PhuHuynh).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == hocSinhId)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy học sinh.");
        var phieu = await phieuService.DayDu().AsNoTracking().Where(x => x.HocSinhId == hocSinhId)
            .OrderByDescending(x => x.Nam).ThenByDescending(x => x.Thang).ThenBy(x => x.Loai).ToListAsync();
        // Kế toán cơ sở cũ vẫn xem được các phiếu cơ sở mình đã lập cho em đã chuyển đi.
        if (!nguoiDung.LaQuanLyTrungTam)
        {
            var coSo = nguoiDung.CacCoSo(MaVaiTro.QuanLyCoSo, MaVaiTro.KeToan);
            if (!coSo.Contains(hocSinh.CoSoId)) phieu = phieu.Where(x => coSo.Contains(x.CoSoId)).ToList();
            if (!coSo.Contains(hocSinh.CoSoId) && phieu.Count == 0)
                throw LoiNghiepVu.KhongTimThay("Không tìm thấy học sinh.");
        }
        return new HocPhiHocSinhDto(hocSinh.Id, hocSinh.MaHs, hocSinh.HoTen, hocSinh.TrangThai, DiemDanhService.LienHe(hocSinh),
            phieu.Sum(x => x.ConNo), hocSinh.DatCoc.FirstOrDefault(x => x.NgayTra == null)?.SoTien, await phieuService.SangDto(phieu));
    }

    // ----- Thu tiền -----

    public async Task<bool> ThuTien(int phieuId, ThuTienDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var phieu = await phieuService.LayDeSua(phieuId);
        var homNay = NgayGio.HomNay();
        if (dto.SoTien <= 0 || dto.SoTien != Math.Truncate(dto.SoTien))
            throw new LoiNghiepVu("Số tiền phải là số nguyên lớn hơn 0.", "soTien");
        if (dto.NgayNop < phieu.NgayPhatHanh || dto.NgayNop > homNay)
            throw new LoiNghiepVu($"Ngày nộp phải từ ngày phát hành {phieu.NgayPhatHanh:dd/MM/yyyy} đến hôm nay.", "ngayNop");

        var phieuCuHon = await db.PhieuHocPhi.Where(x => x.HocSinhId == phieu.HocSinhId && x.CoSoId == phieu.CoSoId
                && x.Loai == phieu.Loai && x.TrangThai != TrangThaiPhieu.DaNop
                && (x.Nam < phieu.Nam || (x.Nam == phieu.Nam && x.Thang < phieu.Thang)))
            .OrderBy(x => x.Nam).ThenBy(x => x.Thang).FirstOrDefaultAsync();
        if (phieuCuHon != null)
            throw LoiNghiepVu.XungDot($"Học sinh còn nợ phiếu tháng {phieuCuHon.Thang}/{phieuCuHon.Nam}, hãy thu phiếu đó trước.");

        // Nộp trong hạn nhưng hôm nay mới nhập thì xét lại khuyến học của phiếu.
        if (dto.NgayNop <= phieu.HanNop) phieu.MatKhuyenHoc = false;
        phieu.ThanhToan.Add(new ThanhToan
        {
            SoTien = dto.SoTien,
            NgayNop = dto.NgayNop,
            HinhThuc = dto.HinhThuc == HinhThucNop.TienMat ? HinhThucThanhToan.TienMat : HinhThucThanhToan.ChuyenKhoan,
            NguoiThuId = nguoiDung.Id,
            GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim()
        });
        phieu.CapNhat(homNay);
        if (phieu.ConNo < 0)
            throw new LoiNghiepVu($"Số tiền lớn hơn số còn nợ {phieu.ConNo + dto.SoTien:N0}đ.", "soTien");
        await db.SaveChangesAsync();

        var daMoDinhChi = await MoDinhChiNeuHetNo(phieu.HocSinh);
        await giaoDich.CommitAsync();
        return daMoDinhChi;
    }

    /// <summary>Học sinh bị đình chỉ vì nợ mà không còn phiếu nào quá hạn thì được học lại.</summary>
    private async Task<bool> MoDinhChiNeuHetNo(HocSinh hocSinh)
    {
        var homNay = NgayGio.HomNay();
        if (hocSinh.TrangThai != TrangThaiHocSinh.DinhChi || await db.PhieuHocPhi.AnyAsync(x => x.HocSinhId == hocSinh.Id
                && x.TrangThai != TrangThaiPhieu.DaNop && x.HanNop < homNay))
            return false;
        var conLop = await db.XepLop.AnyAsync(x => x.DangKyHoc.HocSinhId == hocSinh.Id && x.NgayKetThuc == null
            && x.Loai == LoaiXepLop.HocChinh);
        hocSinhService.GhiLichSu(hocSinh, conLop ? TrangThaiHocSinh.DangHoc : TrangThaiHocSinh.ChoXepLop, homNay, LyDoHetNo);
        await db.SaveChangesAsync();
        return true;
    }

    // ----- Tính lại phiếu học đuổi -----

    /// <summary>
    /// Học đuổi xong thì thay số buổi ước lượng bằng số buổi thật ở từng mức giá.
    /// Nộp thừa thì trừ vào nợ khác rồi trả lại, nộp thiếu thì phiếu còn nợ. luu = false là chỉ xem trước.
    /// </summary>
    public async Task<TinhLaiHocDuoiDto> TinhLaiHocDuoi(int phieuId, int lopHocId, bool luu)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var phieu = await phieuService.LayDeSua(phieuId);
        var dongCu = phieu.ChiTiet.Where(x => x.LopHocId == lopHocId).ToList();
        if (phieu.Loai != LoaiPhieu.HocDuoi || dongCu.Count == 0)
            throw new LoiNghiepVu("Phiếu này không có lớp học đuổi đã chọn.");
        if (phieu.HoanHocPhi.Any(x => x.LopHocId == lopHocId))
            throw LoiNghiepVu.XungDot("Phiếu này đã tính lại và hoàn tiền rồi.");
        if (luu && await db.XepLop.AnyAsync(x => x.LopHocId == lopHocId && x.DangKyHoc.HocSinhId == phieu.HocSinhId
                && x.NgayKetThuc == null && x.NguoiXacNhanDatId == null))
            throw new LoiNghiepVu("Học sinh chưa học đuổi xong nên chưa tính lại được.");

        var soBuoi = await phieuService.DemBuoiHocDuoi(phieu.HocSinhId, lopHocId);
        if (soBuoi.Count == 0) soBuoi[dongCu[0].DonGia] = 0; // chưa đi buổi nào
        foreach (var dong in dongCu.Where(x => !soBuoi.ContainsKey(x.DonGia)).ToList())
        {
            phieu.ChiTiet.Remove(dong);
            db.ChiTietHocPhi.Remove(dong);
        }
        foreach (var (donGia, so) in soBuoi)
        {
            var dong = dongCu.FirstOrDefault(x => x.DonGia == donGia);
            if (dong == null)
                phieu.ChiTiet.Add(new ChiTietHocPhi { LopHocId = lopHocId, LopHoc = dongCu[0].LopHoc, SoBuoi = so, DonGia = donGia });
            else
                dong.SoBuoi = so;
        }

        var homNay = NgayGio.HomNay();
        decimal truVaoNo = 0, traLai = 0;
        if (phieu.ConNo < 0)
        {
            var hoan = TaoKhoanHoan(phieu, dongCu[0].LopHoc, LyDoHoan.HocDuoi, 1, -phieu.ConNo);
            var phieuNo = await LayPhieuNo(phieu.HocSinhId, phieu.Id);
            traLai = hoan.SoTienTra = TruVaoNo(phieuNo, hoan.SoTien, HinhThucThanhToan.TruHoanPhi, x => x.HoanHocPhi = hoan);
            truVaoNo = hoan.SoTien - traLai;
        }
        phieu.CapNhat(homNay);
        if (luu)
        {
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
        }
        return new TinhLaiHocDuoiDto((await phieuService.SangDto([phieu]))[0], truVaoNo, traLai, phieu.ConNo);
    }

    // ----- Quyết toán khi nghỉ hẳn -----

    /// <summary>Học sinh đã nghỉ hẳn mà còn cọc chưa trả, còn nợ hoặc còn học phí được hoàn.</summary>
    public async Task<List<QuyetToanDto>> LayChoQuyetToan(int coSoId)
    {
        phieuService.KiemTraXem(coSoId);
        await phieuService.XetQuaHan(x => x.CoSoId == coSoId);
        var ids = await db.HocSinh.Where(x => x.CoSoId == coSoId && x.TrangThai == TrangThaiHocSinh.NghiHan
                && (x.DatCoc.Any(d => d.NgayTra == null) || x.PhieuHocPhi.Any(p => p.TrangThai != TrangThaiPhieu.DaNop
                    || (p.Loai == LoaiPhieu.HangThang && p.HoanHocPhi.Count == 0 && x.LichSuTrangThai.Any(l =>
                        l.TrangThai == TrangThaiHocSinh.NghiHan && l.NgayApDung.Month == p.Thang && l.NgayApDung.Year == p.Nam)))))
            .OrderBy(x => x.MaHs).Select(x => x.Id).ToListAsync();
        var ketQua = new List<QuyetToanDto>();
        foreach (var id in ids)
        {
            var x = await TinhQuyetToan(id, luu: false);
            if (ConViecPhaiLam(x)) ketQua.Add(x);
        }
        return ketQua;
    }

    private static bool ConViecPhaiLam(QuyetToanDto x) => x.TongHoan > 0 || x.TienCoc > 0 || x.TongNo > 0;

    /// <summary>
    /// Tiền hoàn bằng số buổi chưa học nhân đơn giá sau giảm. Nợ trừ vào tiền hoàn trước, thiếu mới trừ vào cọc.
    /// Xem trước chạy đúng các bước như khi quyết toán thật, chỉ khác là không lưu.
    /// </summary>
    public async Task<QuyetToanDto> QuyetToan(int hocSinhId, bool luu)
    {
        await phieuService.XetQuaHan(x => x.HocSinhId == hocSinhId);
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM hoc_sinh WHERE id = {hocSinhId} FOR UPDATE");
        var coSoId = await db.HocSinh.Where(x => x.Id == hocSinhId).Select(x => (int?)x.CoSoId).FirstOrDefaultAsync()
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy học sinh.");
        if (luu) nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.KeToan);
        else phieuService.KiemTraXem(coSoId);

        var ketQua = await TinhQuyetToan(hocSinhId, luu);
        if (luu)
        {
            if (!ConViecPhaiLam(ketQua))
                throw new LoiNghiepVu("Học sinh không còn khoản nào để quyết toán.");
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
        }
        return ketQua;
    }

    private async Task<QuyetToanDto> TinhQuyetToan(int hocSinhId, bool luu)
    {
        db.ChangeTracker.Clear();
        var homNay = NgayGio.HomNay();
        var hocSinh = await db.HocSinh.Include(x => x.DatCoc).Include(x => x.LichSuTrangThai).AsSplitQuery().SingleAsync(x => x.Id == hocSinhId);
        if (hocSinh.TrangThai != TrangThaiHocSinh.NghiHan)
            throw new LoiNghiepVu("Chỉ quyết toán khi học sinh đã nghỉ hẳn. Quản lý cơ sở chuyển trạng thái trước.");
        var ngayNghi = hocSinh.LichSuTrangThai.Where(x => x.TrangThai == TrangThaiHocSinh.NghiHan)
            .OrderBy(x => x.NgayApDung).ThenBy(x => x.Id).Last().NgayApDung;

        var phieuThang = await phieuService.DayDu().FirstOrDefaultAsync(x => x.HocSinhId == hocSinhId && x.CoSoId == hocSinh.CoSoId
            && x.Loai == LoaiPhieu.HangThang && x.Thang == ngayNghi.Month && x.Nam == ngayNghi.Year);
        var khoanHoan = phieuThang == null ? [] : await TinhKhoanHoan(phieuThang, ngayNghi);
        var datCoc = hocSinh.DatCoc.FirstOrDefault(x => x.NgayTra == null);
        var tienCoc = datCoc?.SoTien ?? 0;
        var phieuNo = await LayPhieuNo(hocSinhId, null);
        var tongNo = phieuNo.Sum(x => x.ConNo);
        var tongHoan = khoanHoan.Sum(x => x.SoTien);

        foreach (var hoan in khoanHoan)
            hoan.SoTienTra = TruVaoNo(phieuNo, hoan.SoTien, HinhThucThanhToan.TruHoanPhi, x => x.HoanHocPhi = hoan);
        if (datCoc != null)
        {
            datCoc.SoTienTra = TruVaoNo(phieuNo, datCoc.SoTien, HinhThucThanhToan.TruCoc, x => x.DatCoc = datCoc);
            datCoc.NgayTra = homNay;
        }

        var luuY = phieuThang?.DieuChinh < 0 && khoanHoan.Count > 0
            ? $"Phiếu {phieuThang.SoPhieu} đã được bớt {-phieuThang.DieuChinh:N0}đ ({phieuThang.LyDoDieuChinh}). Hãy xem lại số tiền hoàn."
            : null;
        var ketQua = new QuyetToanDto(hocSinh.Id, hocSinh.MaHs, hocSinh.HoTen, ngayNghi,
            khoanHoan.Select(x => new KhoanHoanDto(phieuThang!.SoPhieu, x.LopHoc.TenLop, x.LopHoc.MonHoc.TenMon, x.SoBuoi, x.DonGia, x.SoTien)).ToList(),
            tongHoan, tienCoc, tongNo, khoanHoan.Sum(x => x.SoTienTra) + (datCoc?.SoTienTra ?? 0), phieuNo.Sum(x => x.ConNo), luuY);
        if (!luu) db.ChangeTracker.Clear(); // chỉ xem trước thì bỏ hết thay đổi
        return ketQua;
    }

    /// <summary>
    /// Số buổi chưa học là các buổi của lớp sau ngày nghỉ trong tháng đã phát hành phiếu.
    /// Môn đã dừng từ trước ngày nghỉ hẳn thì không hoàn, vì không nghỉ hẳn thì không hoàn học phí.
    /// </summary>
    private async Task<List<HoanHocPhi>> TinhKhoanHoan(PhieuHocPhi phieu, DateOnly ngayNghi)
    {
        var cuoiThang = NgayGio.CuoiThang(phieu.Nam, phieu.Thang);
        var ketQua = new List<HoanHocPhi>();
        foreach (var mon in phieu.ChiTiet.GroupBy(x => x.LopHoc.MonHocId))
        {
            var lopCuoi = await db.XepLop.Where(x => x.DangKyHoc.HocSinhId == phieu.HocSinhId && x.DangKyHoc.MonHocId == mon.Key
                    && x.Loai == LoaiXepLop.HocChinh && x.LopHoc.DonGia > 0)
                .OrderByDescending(x => x.NgayKetThuc).ThenByDescending(x => x.Id).FirstOrDefaultAsync();
            if (lopCuoi?.NgayKetThuc != ngayNghi) continue;

            var dong = mon.FirstOrDefault(x => x.LopHocId == lopCuoi.LopHocId) ?? mon.First();
            var chuaHoc = await db.BuoiHoc.CountAsync(x => x.LopHocId == lopCuoi.LopHocId && x.Ngay > ngayNghi && x.Ngay <= cuoiThang
                && x.TrangThai != TrangThaiBuoi.DaHuy);
            var soBuoi = (short)Math.Min(chuaHoc, dong.SoBuoi);
            var donGia = dong.DonGiaSauGiam(phieu.MatKhuyenHoc);
            if (soBuoi == 0 || donGia == 0 || phieu.HoanHocPhi.Any(x => x.LopHocId == dong.LopHocId)) continue;
            ketQua.Add(TaoKhoanHoan(phieu, dong.LopHoc, LyDoHoan.NghiHan, soBuoi, donGia));
        }
        return ketQua;
    }

    private HoanHocPhi TaoKhoanHoan(PhieuHocPhi phieu, LopHoc lop, LyDoHoan lyDo, short soBuoi, decimal donGia)
    {
        var hoan = new HoanHocPhi
        {
            LopHocId = lop.Id,
            LopHoc = lop,
            LyDo = lyDo,
            SoBuoi = soBuoi,
            DonGia = donGia,
            SoTien = soBuoi * donGia,
            NgayHoan = NgayGio.HomNay(),
            NguoiHoanId = nguoiDung.IdHoacNull ?? 0
        };
        phieu.HoanHocPhi.Add(hoan);
        return hoan;
    }

    /// <summary>Các phiếu còn nợ của học sinh, phiếu cũ nhất đứng trước.</summary>
    private Task<List<PhieuHocPhi>> LayPhieuNo(int hocSinhId, int? truPhieuId) =>
        phieuService.DayDu().Where(x => x.HocSinhId == hocSinhId && x.TrangThai != TrangThaiPhieu.DaNop && x.Id != truPhieuId)
            .OrderBy(x => x.Nam).ThenBy(x => x.Thang).ThenBy(x => x.Loai).ToListAsync();

    /// <summary>Dùng một khoản tiền trả cho các phiếu còn nợ, trả về số tiền còn lại.</summary>
    private decimal TruVaoNo(List<PhieuHocPhi> phieuNo, decimal soTien, HinhThucThanhToan hinhThuc, Action<ThanhToan> ganNguon)
    {
        var homNay = NgayGio.HomNay();
        foreach (var phieu in phieuNo)
        {
            var tra = Math.Min(soTien, phieu.ConNo);
            if (tra <= 0) continue;
            var thanhToan = new ThanhToan { SoTien = tra, NgayNop = homNay, HinhThuc = hinhThuc, NguoiThuId = nguoiDung.IdHoacNull ?? 0 };
            ganNguon(thanhToan);
            phieu.ThanhToan.Add(thanhToan);
            phieu.CapNhat(homNay);
            soTien -= tra;
        }
        return soTien;
    }
}
