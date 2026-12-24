using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC12: tìm dữ liệu nhập thiếu, tạo cảnh báo và tự đóng cảnh báo khi đã nhập đủ.</summary>
public class RaSoatService(AppDbContext db, NguoiDungHienTai nguoiDung, QuyenLopService quyenLop, BuoiHocService buoiHocService,
    KsclService ksclService)
{
    // ----- Xem cảnh báo -----

    /// <summary>
    /// Quản lý xem mọi cảnh báo của cơ sở. Giáo viên, quản sinh xem cảnh báo của lớp mình,
    /// không xem phần thiếu thông tin học sinh và nghỉ quá nhiều vì đó là việc của quản lý cơ sở.
    /// </summary>
    public async Task<TrangKetQua<CanhBaoDto>> LayDanhSach(int? coSoId, LoaiCanhBao? loai, TrangThaiCanhBao trangThai, int trang, int soDong)
    {
        var lopDuocXem = quyenLop.LocLopDuocXem(db.LopHoc, MaVaiTro.QuanLyCoSo)
            .Where(x => coSoId == null || x.CoSoId == coSoId).Select(x => x.Id);
        var laQuanLyTrungTam = nguoiDung.LaQuanLyTrungTam;
        var coSo = nguoiDung.CacCoSo(MaVaiTro.QuanLyCoSo);
        var truyVan = db.CanhBao.AsNoTracking().Where(x => x.TrangThai == trangThai && (loai == null || x.Loai == loai)
            && (lopDuocXem.Contains(x.BuoiHoc!.LopHocId) || lopDuocXem.Contains(x.BaiKscl!.LopHocId) || lopDuocXem.Contains(x.SoHocTap!.LopHocId)
                || (x.HocSinhId != null && (coSoId == null || x.HocSinh!.CoSoId == coSoId)
                    && (laQuanLyTrungTam || coSo.Contains(x.HocSinh!.CoSoId)))));

        var tongSo = await truyVan.CountAsync();
        var duLieu = await truyVan.OrderByDescending(x => x.NgayTao).ThenBy(x => x.Id).Skip((trang - 1) * soDong).Take(soDong)
            .Select(x => new CanhBaoDto(x.Id, x.Loai, x.NoiDung, x.TrangThai, x.NgayTao, x.NgayXuLy,
                x.BuoiHoc != null ? x.BuoiHoc.LopHocId : x.BaiKscl != null ? x.BaiKscl.LopHocId : x.SoHocTap != null ? x.SoHocTap.LopHocId : null,
                x.BuoiHoc != null ? x.BuoiHoc.LopHoc.TenLop : x.BaiKscl != null ? x.BaiKscl.LopHoc.TenLop : x.SoHocTap != null ? x.SoHocTap.LopHoc.TenLop : null,
                x.BuoiHocId, x.BaiKsclId, x.SoHocTap != null ? x.SoHocTap.Thang : null, x.SoHocTap != null ? x.SoHocTap.Nam : null, x.HocSinhId))
            .ToListAsync();
        return new TrangKetQua<CanhBaoDto>(duLieu, tongSo, trang, soDong);
    }

    /// <summary>Quản lý cơ sở đánh dấu đã xem xét em nghỉ quá nhiều. Các loại khác tự đóng khi dữ liệu nhập đủ.</summary>
    public async Task DanhDauDaXuLy(int id)
    {
        var canhBao = await db.CanhBao.Include(x => x.HocSinh).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy cảnh báo.");
        if (canhBao.Loai != LoaiCanhBao.NghiQuaNua)
            throw new LoiNghiepVu("Cảnh báo này tự đóng khi dữ liệu được nhập đủ.");
        nguoiDung.KiemTraQuyen(canhBao.HocSinh!.CoSoId, MaVaiTro.QuanLyCoSo);
        if (canhBao.TrangThai == TrangThaiCanhBao.DaXuLy) return;
        canhBao.TrangThai = TrangThaiCanhBao.DaXuLy;
        canhBao.NgayXuLy = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    // ----- Rà soát -----

    /// <summary>Quản lý cơ sở bấm Rà soát ngay.</summary>
    public Task<KetQuaRaSoatDto> RaSoatNgay(int coSoId)
    {
        nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo);
        return RaSoat(coSoId);
    }

    /// <summary>
    /// Rà soát một cơ sở. Tìm mọi chỗ đang thiếu rồi so với các cảnh báo chưa xử lý:
    /// chỗ mới thiếu thì thêm cảnh báo, chỗ không còn thiếu thì đóng cảnh báo.
    /// </summary>
    public async Task<KetQuaRaSoatDto> RaSoat(int coSoId)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        // Khóa dòng cơ sở để lần chạy hằng ngày và nút Rà soát ngay không tạo cảnh báo trùng nhau.
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM co_so WHERE id = {coSoId} FOR UPDATE");

        var homNay = NgayGio.HomNay();
        await TaoBuoiHocVaSo(coSoId, homNay);
        List<CanhBao> dangThieu =
        [
            .. await TimBuoiThieu(coSoId, homNay),
            .. await TimKsclThieu(coSoId, homNay),
            .. await TimSoChuaChot(coSoId, homNay),
            .. await TimHocSinhThieuThongTin(coSoId),
            .. await TimNghiQuaNua(coSoId, homNay)
        ];

        var dangMo = await db.CanhBao.Where(x => x.TrangThai == TrangThaiCanhBao.ChuaXuLy
            && (x.BuoiHoc!.LopHoc.CoSoId == coSoId || x.BaiKscl!.LopHoc.CoSoId == coSoId
                || x.SoHocTap!.LopHoc.CoSoId == coSoId || x.HocSinh!.CoSoId == coSoId)).ToListAsync();
        var soMoi = 0;
        foreach (var moi in dangThieu)
        {
            var cu = dangMo.FirstOrDefault(x => CungDoiTuong(x, moi));
            if (cu != null)
                cu.NoiDung = moi.NoiDung;
            else
            {
                moi.NgayTao = DateTime.UtcNow;
                db.CanhBao.Add(moi);
                soMoi++;
            }
        }
        var daDu = dangMo.Where(x => !dangThieu.Any(m => CungDoiTuong(x, m))).ToList();
        foreach (var x in daDu)
        {
            x.TrangThai = TrangThaiCanhBao.DaXuLy;
            x.NgayXuLy = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return new KetQuaRaSoatDto(soMoi, daDu.Count, dangThieu.Count);
    }

    private static bool CungDoiTuong(CanhBao a, CanhBao b) =>
        (a.Loai, a.BuoiHocId, a.BaiKsclId, a.SoHocTapId, a.HocSinhId) == (b.Loai, b.BuoiHocId, b.BaiKsclId, b.SoHocTapId, b.HocSinhId);

    /// <summary>Tạo sẵn buổi học đến hết tháng sau và sổ của tháng này, tháng trước để biết sổ nào chưa chốt.</summary>
    private async Task TaoBuoiHocVaSo(int coSoId, DateOnly homNay)
    {
        var thangNay = NgayGio.DauThang(homNay.Year, homNay.Month);
        await buoiHocService.TaoTheoLich(db.LopHoc.Where(x => x.CoSoId == coSoId), homNay, thangNay.AddMonths(2).AddDays(-1));

        foreach (var thang in new[] { thangNay.AddMonths(-1), thangNay })
        {
            var cuoi = thang.AddMonths(1).AddDays(-1);
            var lopChuaCoSo = await db.LopHoc.Where(x => x.CoSoId == coSoId
                    && (x.HinhThuc == HinhThucLop.ChinhKhoa || x.HinhThuc == HinhThucLop.PhanHoa)
                    && db.BuoiHoc.Any(b => b.LopHocId == x.Id && b.Ngay >= thang && b.Ngay <= cuoi && b.DiemDanh.Any())
                    && !db.SoHocTap.Any(s => s.LopHocId == x.Id && s.Thang == thang.Month && s.Nam == thang.Year))
                .Select(x => x.Id).ToListAsync();
            db.SoHocTap.AddRange(lopChuaCoSo.Select(id => new SoHocTap { LopHocId = id, Thang = (short)thang.Month, Nam = (short)thang.Year }));
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Buổi đã qua mà chưa điểm danh, hoặc có kiểm tra mà còn em chưa có điểm.</summary>
    private async Task<List<CanhBao>> TimBuoiThieu(int coSoId, DateOnly homNay)
    {
        var chuaDiemDanh = await db.BuoiHoc.AsNoTracking()
            .Where(x => x.LopHoc.CoSoId == coSoId && x.Ngay < homNay && x.TrangThai == TrangThaiBuoi.ChuaHoc
                && x.LopHoc.XepLop.Any(h => h.NgayBatDau <= x.Ngay && (h.NgayKetThuc == null || h.NgayKetThuc >= x.Ngay)
                    && (h.Loai == LoaiXepLop.HocChinh || x.LopHoc.HinhThuc == HinhThucLop.HocDuoi)
                    && h.DangKyHoc.HocSinh.TrangThai != TrangThaiHocSinh.TamNghi && h.DangKyHoc.HocSinh.TrangThai != TrangThaiHocSinh.DinhChi))
            .Select(x => new { x.Id, x.Ngay, x.LopHoc.TenLop, x.LopHoc.MonHoc.TenMon }).ToListAsync();
        var thieuDiem = await db.BuoiHoc.AsNoTracking()
            .Where(x => x.LopHoc.CoSoId == coSoId && x.TrangThai == TrangThaiBuoi.DaHoc && x.CoKiemTra && x.Ngay < homNay)
            .Select(x => new
            {
                x.Id, x.Ngay, x.LopHoc.TenLop, x.LopHoc.MonHoc.TenMon,
                SoEm = x.DiemDanh.Count(d => d.TrangThai != TrangThaiDiemDanh.Nghi
                    && (d.KetQua == null || (d.KetQua.DiemKiemTra == null && !d.KetQua.KhongKiemTra)))
            }).Where(x => x.SoEm > 0).ToListAsync();
        return
        [
            .. chuaDiemDanh.Select(x => new CanhBao
            {
                Loai = LoaiCanhBao.ThieuDiemDanh, BuoiHocId = x.Id,
                NoiDung = $"Lớp {x.TenLop} môn {x.TenMon} ngày {x.Ngay:dd/MM/yyyy} chưa điểm danh."
            }),
            .. thieuDiem.Select(x => new CanhBao
            {
                Loai = LoaiCanhBao.ThieuKetQua, BuoiHocId = x.Id,
                NoiDung = $"Lớp {x.TenLop} môn {x.TenMon} ngày {x.Ngay:dd/MM/yyyy} còn {x.SoEm} em chưa có điểm kiểm tra."
            })
        ];
    }

    private async Task<List<CanhBao>> TimKsclThieu(int coSoId, DateOnly homNay)
    {
        // Lọc trước các lần thi có vẻ thiếu, sau đó mới đếm chính xác từng lần.
        var coTheThieu = await db.BaiKscl.AsNoTracking().Include(x => x.LopHoc).ThenInclude(x => x.MonHoc).Include(x => x.Chuong)
            .Where(x => x.LopHoc.CoSoId == coSoId && x.NgayThi < homNay
                && x.LopHoc.XepLop.Any(h => h.Loai == LoaiXepLop.HocChinh && h.NgayBatDau <= x.NgayThi
                    && (h.NgayKetThuc == null || h.NgayKetThuc >= x.NgayThi) && x.Diem.All(d => d.HocSinhId != h.DangKyHoc.HocSinhId)))
            .ToListAsync();
        var ketQua = new List<CanhBao>();
        foreach (var bai in coTheThieu)
        {
            var soEm = await ksclService.DemEmChuaNhap(bai);
            if (soEm > 0)
                ketQua.Add(new CanhBao
                {
                    Loai = LoaiCanhBao.ThieuDiemKscl, BaiKsclId = bai.Id,
                    NoiDung = $"Lớp {bai.LopHoc.TenLop} môn {bai.LopHoc.MonHoc.TenMon}, chương {bai.Chuong.ThuTu}, lần {bai.LanThi} " +
                        $"thi ngày {bai.NgayThi:dd/MM/yyyy} còn {soEm} em chưa nhập điểm khảo sát."
                });
        }
        return ketQua;
    }

    /// <summary>Sổ của các tháng đã qua mà chưa chốt.</summary>
    private async Task<List<CanhBao>> TimSoChuaChot(int coSoId, DateOnly homNay) =>
        (await db.SoHocTap.AsNoTracking()
            .Where(x => x.LopHoc.CoSoId == coSoId && x.TrangThai == TrangThaiSo.DangLap
                && (x.Nam < homNay.Year || (x.Nam == homNay.Year && x.Thang < homNay.Month)))
            .Select(x => new { x.Id, x.Thang, x.Nam, x.LopHoc.TenLop, x.LopHoc.MonHoc.TenMon }).ToListAsync())
        .Select(x => new CanhBao
        {
            Loai = LoaiCanhBao.ChuaChotSo, SoHocTapId = x.Id,
            NoiDung = $"Lớp {x.TenLop} môn {x.TenMon} chưa chốt sổ học tập tháng {x.Thang}/{x.Nam}."
        }).ToList();

    private async Task<List<CanhBao>> TimHocSinhThieuThongTin(int coSoId)
    {
        var hocSinh = await db.HocSinh.AsNoTracking().Where(x => x.CoSoId == coSoId && x.TrangThai != TrangThaiHocSinh.NghiHan)
            .Select(x => new
            {
                x.Id, x.MaHs, x.HoTen,
                CoTruong = x.Truong != null, CoDiaChi = x.DiaChi != null, CoPhuHuynh = x.PhuHuynh.Any(),
                CoCoc = x.DatCoc.Any(d => d.NgayTra == null)
            }).Where(x => !x.CoTruong || !x.CoDiaChi || !x.CoPhuHuynh || !x.CoCoc).ToListAsync();
        return hocSinh.Select(x =>
        {
            var thieu = new List<string>();
            if (!x.CoTruong) thieu.Add("trường");
            if (!x.CoDiaChi) thieu.Add("địa chỉ");
            if (!x.CoPhuHuynh) thieu.Add("phụ huynh");
            if (!x.CoCoc) thieu.Add("tiền cọc");
            return new CanhBao
            {
                Loai = LoaiCanhBao.ThieuThongTin, HocSinhId = x.Id,
                NoiDung = $"{x.HoTen} ({x.MaHs}) còn thiếu: {string.Join(", ", thieu)}."
            };
        }).ToList();
    }

    /// <summary>
    /// Học sinh nghỉ quá 50% số buổi của một môn trong tháng, để quản lý cơ sở xem xét cho học đuổi.
    /// Đã đánh dấu xử lý trong tháng thì không nhắc lại.
    /// </summary>
    private async Task<List<CanhBao>> TimNghiQuaNua(int coSoId, DateOnly homNay)
    {
        var dau = NgayGio.DauThang(homNay.Year, homNay.Month);
        var cuoi = NgayGio.CuoiThang(homNay.Year, homNay.Month);
        var soBuoi = await db.BuoiHoc.Where(x => x.LopHoc.CoSoId == coSoId && x.Ngay >= dau && x.Ngay <= cuoi && x.TrangThai != TrangThaiBuoi.DaHuy)
            .GroupBy(x => x.LopHocId).Select(x => new { x.Key, So = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.So);
        var soNghi = await db.DiemDanh
            .Where(x => x.BuoiHoc.LopHoc.CoSoId == coSoId && x.HocSinh.CoSoId == coSoId && x.BuoiHoc.Ngay >= dau && x.BuoiHoc.Ngay <= cuoi
                && x.TrangThai == TrangThaiDiemDanh.Nghi && x.HocSinh.TrangThai == TrangThaiHocSinh.DangHoc)
            .GroupBy(x => new { x.HocSinhId, x.HocSinh.HoTen, x.HocSinh.MaHs, x.BuoiHoc.LopHocId, x.BuoiHoc.LopHoc.MonHoc.TenMon })
            .Select(x => new { x.Key.HocSinhId, x.Key.HoTen, x.Key.MaHs, x.Key.LopHocId, x.Key.TenMon, So = x.Count() }).ToListAsync();

        // Đầu tháng theo giờ Việt Nam, đổi sang UTC để so với thời điểm lưu trong CSDL.
        var dauThangUtc = dau.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-7);
        var daXuLy = await db.CanhBao.Where(x => x.Loai == LoaiCanhBao.NghiQuaNua && x.TrangThai == TrangThaiCanhBao.DaXuLy
            && x.NgayTao >= dauThangUtc).Select(x => x.HocSinhId).ToListAsync();

        return soNghi.Where(x => x.So * 2 > soBuoi.GetValueOrDefault(x.LopHocId) && !daXuLy.Contains(x.HocSinhId))
            .GroupBy(x => new { x.HocSinhId, x.HoTen, x.MaHs })
            .Select(x => new CanhBao
            {
                Loai = LoaiCanhBao.NghiQuaNua, HocSinhId = x.Key.HocSinhId,
                NoiDung = $"{x.Key.HoTen} ({x.Key.MaHs}) nghỉ quá nửa số buổi tháng {homNay.Month}: " +
                    string.Join(", ", x.Select(m => $"{m.TenMon} {m.So}/{soBuoi.GetValueOrDefault(m.LopHocId)} buổi")) + ". Xem xét cho học đuổi."
            }).ToList();
    }
}
