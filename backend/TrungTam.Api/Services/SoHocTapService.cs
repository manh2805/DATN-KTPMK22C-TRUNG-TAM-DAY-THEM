using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC9: lập, chốt và mở lại sổ học tập tháng.</summary>
public class SoHocTapService(AppDbContext db, NguoiDungHienTai nguoiDung, QuyenLopService quyenLop, DanhSachLopService danhSachLop)
{
    /// <summary>Số liệu một tháng của một học sinh, tính từ điểm danh và kết quả từng buổi.</summary>
    private record SoLieu(HocSinh HocSinh, decimal? DiemTrungBinh, short SoBuoiNghi, short SoLoi, short SoLoiDacBiet,
        short? XepHang, bool GoiYYeu);

    public async Task<SoHocTapDto> Lay(int lopHocId, short nam, short thang)
    {
        var lop = await quyenLop.LayLopDuocXem(lopHocId, NgayGio.CuoiThang(nam, thang));
        var so = await db.SoHocTap.AsNoTracking().Include(x => x.NguoiChot)
            .Include(x => x.ChiTiet).ThenInclude(x => x.HocSinh).ThenInclude(x => x.PhuHuynh).ThenInclude(x => x.PhuHuynh)
            .AsSplitQuery().FirstOrDefaultAsync(x => x.LopHocId == lopHocId && x.Nam == nam && x.Thang == thang);
        var soLieu = await TinhSoLieu(lopHocId, nam, thang);
        var chiTiet = so?.ChiTiet.ToDictionary(x => x.HocSinhId) ?? [];

        // Sổ đang lập thì hiện số liệu mới nhất. Sổ đã chốt thì hiện đúng số liệu lúc chốt.
        var hocSinh = so?.TrangThai == TrangThaiSo.DaChot
            ? so.ChiTiet.OrderBy(x => x.HocSinh.MaHs).Select(x => SangDto(x.HocSinh, x.DiemTrungBinh, x.SoBuoiNghi, x.SoLoi,
                x.SoLoiDacBiet, x.XepHang, soLieu.Any(s => s.HocSinh.Id == x.HocSinhId && s.GoiYYeu), x))
            : soLieu.Select(x => SangDto(x.HocSinh, x.DiemTrungBinh, x.SoBuoiNghi, x.SoLoi, x.SoLoiDacBiet, x.XepHang,
                x.GoiYYeu, chiTiet.GetValueOrDefault(x.HocSinh.Id)));

        var homNay = NgayGio.HomNay();
        var trangThai = so?.TrangThai ?? TrangThaiSo.DangLap;
        return new SoHocTapDto(lopHocId, lop.TenLop, lop.MonHoc.TenMon, thang, nam, trangThai, so?.NguoiChot?.HoTen, so?.NgayChot,
            trangThai == TrangThaiSo.DangLap && await quyenLop.LaNguoiPhuTrach(lopHocId, NgayNhap(nam, thang)),
            (await LayBuoiThieu(lopHocId, nam, thang)).Where(x => x.Ngay <= homNay).ToList(), hocSinh.ToList());
    }

    private static ChiTietSoDto SangDto(HocSinh h, decimal? diem, int nghi, int loi, int loiDacBiet, short? hang, bool goiYYeu,
        ChiTietSoHocTap? x) =>
        new(h.Id, h.MaHs, h.HoTen, DiemDanhService.LienHe(h), diem, nghi, loi, loiDacBiet, hang, goiYYeu,
            x?.MucTiepThu, x?.TangCuong ?? false, x?.NhanXet, x?.GiaiPhap, x?.NguoiTraoDoi, x?.NgayTraoDoi, x?.NoiDungTraoDoi,
            x?.MucQuanTam, x?.YKienPhuHuynh, x?.LyDoKhongLienLac);

    /// <summary>Lưu đánh giá của người dùng. Có thể lưu nhiều lần, mỗi lần một số học sinh.</summary>
    public async Task Luu(int lopHocId, short nam, short thang, List<ChiTietSoNhapDto> danhSach)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var so = await LaySoDeNhap(lopHocId, nam, thang);
        var hocSinhIds = (await TinhSoLieu(lopHocId, nam, thang)).Select(x => x.HocSinh.Id).ToHashSet();
        foreach (var dto in danhSach)
        {
            if (!hocSinhIds.Contains(dto.HocSinhId))
                throw new LoiNghiepVu("Có học sinh không học lớp này trong tháng.");
            if (dto.NgayTraoDoi > NgayGio.HomNay())
                throw new LoiNghiepVu("Ngày trao đổi không được sau hôm nay.", "ngayTraoDoi");

            var x = LayChiTiet(so, dto.HocSinhId);
            x.MucTiepThu = dto.MucTiepThu;
            x.TangCuong = dto.TangCuong;
            x.NhanXet = CatKhoangTrang(dto.NhanXet);
            x.GiaiPhap = CatKhoangTrang(dto.GiaiPhap);
            x.NguoiTraoDoi = CatKhoangTrang(dto.NguoiTraoDoi);
            x.NgayTraoDoi = dto.NgayTraoDoi;
            x.NoiDungTraoDoi = CatKhoangTrang(dto.NoiDungTraoDoi);
            x.MucQuanTam = dto.MucQuanTam;
            x.YKienPhuHuynh = CatKhoangTrang(dto.YKienPhuHuynh);
            x.LyDoKhongLienLac = CatKhoangTrang(dto.LyDoKhongLienLac);
        }
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Chốt sổ: kiểm tra đủ dữ liệu rồi lưu lại các con số của tháng.</summary>
    public async Task Chot(int lopHocId, short nam, short thang)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var so = await LaySoDeNhap(lopHocId, nam, thang);

        var buoiThieu = await LayBuoiThieu(lopHocId, nam, thang);
        if (buoiThieu.Count > 0)
            throw new LoiNghiepVu("Còn buổi chưa học hoặc chưa nhập đủ điểm: " +
                $"{string.Join(", ", buoiThieu.Select(x => x.Ngay.ToString("dd/MM")))}.");
        var soLieu = await TinhSoLieu(lopHocId, nam, thang);
        if (soLieu.Count == 0)
            throw new LoiNghiepVu("Tháng này lớp chưa có buổi học nào.");

        foreach (var x in soLieu)
        {
            var chiTiet = LayChiTiet(so, x.HocSinh.Id);
            KiemTraDuDanhGia(chiTiet, x.HocSinh.HoTen);
            chiTiet.DiemTrungBinh = x.DiemTrungBinh;
            chiTiet.SoBuoiNghi = x.SoBuoiNghi;
            chiTiet.SoLoi = x.SoLoi;
            chiTiet.SoLoiDacBiet = x.SoLoiDacBiet;
            chiTiet.XepHang = x.XepHang;
        }
        // Đánh giá đã lưu của em không còn học lớp này trong tháng thì bỏ đi.
        db.ChiTietSoHocTap.RemoveRange(so.ChiTiet.Where(x => soLieu.All(s => s.HocSinh.Id != x.HocSinhId)).ToList());

        so.TrangThai = TrangThaiSo.DaChot;
        so.NguoiChotId = nguoiDung.Id;
        so.NgayChot = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Mở lại sổ đã chốt để sửa. Lý do được ghi vào nhật ký thay đổi.</summary>
    public async Task MoLai(int lopHocId, short nam, short thang, string lyDo)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        await quyenLop.KhoaLopDeNhap(lopHocId, NgayNhap(nam, thang));
        var so = await db.SoHocTap.FirstOrDefaultAsync(x => x.LopHocId == lopHocId && x.Nam == nam && x.Thang == thang);
        if (so?.TrangThai != TrangThaiSo.DaChot)
            throw new LoiNghiepVu("Sổ này chưa chốt nên không cần mở lại.");
        so.TrangThai = TrangThaiSo.DangLap;
        so.NguoiChotId = null;
        so.NgayChot = null;
        so.LyDoSua = lyDo.Trim();
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Học sinh yếu, kém phải có nhận xét, giải pháp và đã trao đổi hoặc ghi lý do không liên lạc được.</summary>
    private static void KiemTraDuDanhGia(ChiTietSoHocTap x, string hoTen)
    {
        if (x.MucTiepThu == null)
            throw new LoiNghiepVu($"Chưa chọn mức tiếp thu của {hoTen}.");
        if (x.MucTiepThu is not (MucTiepThu.Cham or MucTiepThu.RatCham)) return;
        if (x.NhanXet == null || x.GiaiPhap == null)
            throw new LoiNghiepVu($"{hoTen} tiếp thu chậm nên phải có nhận xét và giải pháp.");
        if ((x.NgayTraoDoi == null || x.NoiDungTraoDoi == null) && x.LyDoKhongLienLac == null)
            throw new LoiNghiepVu($"{hoTen} tiếp thu chậm nên phải ghi ngày và nội dung trao đổi với phụ huynh, " +
                "hoặc lý do không liên lạc được.");
    }

    private async Task<SoHocTap> LaySoDeNhap(int lopHocId, short nam, short thang)
    {
        var ngay = NgayNhap(nam, thang);
        await quyenLop.KhoaLopDeNhap(lopHocId, ngay);
        await quyenLop.KiemTraChuaChotSo(lopHocId, NgayGio.DauThang(nam, thang));
        var so = await db.SoHocTap.Include(x => x.ChiTiet)
            .FirstOrDefaultAsync(x => x.LopHocId == lopHocId && x.Nam == nam && x.Thang == thang);
        if (so == null)
        {
            so = new SoHocTap { LopHocId = lopHocId, Nam = nam, Thang = thang };
            db.SoHocTap.Add(so);
        }
        return so;
    }

    private static ChiTietSoHocTap LayChiTiet(SoHocTap so, int hocSinhId)
    {
        var x = so.ChiTiet.FirstOrDefault(x => x.HocSinhId == hocSinhId);
        if (x == null)
        {
            x = new ChiTietSoHocTap { HocSinhId = hocSinhId };
            so.ChiTiet.Add(x);
        }
        return x;
    }

    /// <summary>Người phụ trách lớp ở cuối tháng đó (hoặc hôm nay nếu tháng chưa hết) được lập sổ.</summary>
    private static DateOnly NgayNhap(short nam, short thang)
    {
        var cuoiThang = NgayGio.CuoiThang(nam, thang);
        var homNay = NgayGio.HomNay();
        return cuoiThang < homNay ? cuoiThang : homNay;
    }

    /// <summary>Các buổi trong tháng chưa điểm danh hoặc còn thiếu điểm.</summary>
    private async Task<List<BuoiHocDto>> LayBuoiThieu(int lopHocId, short nam, short thang)
    {
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        var buoi = await db.BuoiHoc.AsNoTracking()
            .Where(x => x.LopHocId == lopHocId && x.Ngay >= dau && x.Ngay <= cuoi && x.TrangThai != TrangThaiBuoi.DaHuy)
            .OrderBy(x => x.Ngay).ThenBy(x => x.GioBatDau).Select(BuoiHocService.SangDto).ToListAsync();
        return buoi.Where(x => x.TrangThai == TrangThaiBuoi.ChuaHoc || x.ThieuKetQua).ToList();
    }

    private async Task<List<SoLieu>> TinhSoLieu(int lopHocId, short nam, short thang)
    {
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        var ngayHoc = await db.BuoiHoc
            .Where(x => x.LopHocId == lopHocId && x.Ngay >= dau && x.Ngay <= cuoi && x.TrangThai != TrangThaiBuoi.DaHuy)
            .Select(x => x.Ngay).Distinct().ToListAsync();
        var hocSinh = (await danhSachLop.Lay(lopHocId, dau, cuoi)).Where(h => ngayHoc.Any(h.CoHoc)).Select(x => x.HocSinh).ToList();

        // Lấy thêm tháng trước để nhận ra các bài điểm thấp liên tục kéo dài qua hai tháng.
        var tuNgay = dau.AddMonths(-1);
        var diemDanh = (await db.DiemDanh.AsNoTracking()
            .Where(x => x.BuoiHoc.LopHocId == lopHocId && x.BuoiHoc.Ngay >= tuNgay && x.BuoiHoc.Ngay <= cuoi)
            .OrderBy(x => x.BuoiHoc.Ngay).ThenBy(x => x.BuoiHoc.GioBatDau)
            .Select(x => new
            {
                x.HocSinhId,
                x.BuoiHoc.Ngay,
                x.TrangThai,
                Diem = x.KetQua!.DiemKiemTra,
                SoLoi = x.Loi.Count,
                SoLoiDacBiet = x.Loi.Count(l => l.LoaiLoi.LaLoiDacBiet)
            }).ToListAsync()).ToLookup(x => x.HocSinhId);

        var tam = hocSinh.Select(h =>
        {
            var trongThang = diemDanh[h.Id].Where(x => x.Ngay >= dau).ToList();
            return new SoLieu(h, TinhDiem.TrungBinh(trongThang.Select(x => x.Diem)),
                (short)trongThang.Count(x => x.TrangThai == TrangThaiDiemDanh.Nghi),
                (short)trongThang.Sum(x => x.SoLoi), (short)trongThang.Sum(x => x.SoLoiDacBiet), null,
                TinhDiem.CanTangCuong(diemDanh[h.Id].Select(x => x.Diem)));
        }).ToList();
        var diemCaLop = tam.Select(x => x.DiemTrungBinh).ToList();
        return tam.Select(x => x with { XepHang = TinhDiem.XepHang(x.DiemTrungBinh, diemCaLop) }).ToList();
    }

    private static string? CatKhoangTrang(string? chu) => string.IsNullOrWhiteSpace(chu) ? null : chu.Trim();
}
