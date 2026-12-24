using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC4: nhập điểm thi đầu vào và phân lớp.</summary>
public class PhanLopService(AppDbContext db, NguoiDungHienTai nguoiDung, HocSinhService hocSinhService,
    QuyenLopService quyenLop)
{
    /// <summary>Lớp chính của môn. Lớp tăng cường, học đuổi chỉ là học thêm nên không tính là đã có lớp.</summary>
    private static readonly HinhThucLop[] LopChinh = [HinhThucLop.ChinhKhoa, HinhThucLop.PhanHoa];

    /// <summary>Học sinh ở các trạng thái này thì chưa xếp lớp.</summary>
    private static readonly TrangThaiHocSinh[] KhongXepLop =
        [TrangThaiHocSinh.TamNghi, TrangThaiHocSinh.DinhChi, TrangThaiHocSinh.NghiHan];

    /// <summary>Học sinh đã đăng ký môn mà chưa có lớp, điểm cao xếp trước.</summary>
    public async Task<List<HocSinhChoLopDto>> LayHocSinhCho(LocPhanLopDto loc)
    {
        nguoiDung.KiemTraQuyen(loc.CoSoId, MaVaiTro.QuanLyCoSo);
        var danhSach = await db.DangKyHoc.AsNoTracking()
            .Where(x => x.HocSinh.CoSoId == loc.CoSoId && x.HocSinh.Khoi == loc.Khoi && x.MonHocId == loc.MonHocId
                && x.TrangThai == TrangThaiDangKy.DangKy
                && !KhongXepLop.Contains(x.HocSinh.TrangThai)
                && !x.XepLop.Any(l => l.NgayKetThuc == null && LopChinh.Contains(l.LopHoc.HinhThuc)))
            .Select(x => new HocSinhChoLopDto(x.Id, x.HocSinhId, x.HocSinh.MaHs, x.HocSinh.HoTen, x.HocSinh.Truong,
                x.HocSinh.TrangThai, x.DiemDauVao,
                x.DiemDauVao ?? (x.MonHoc.MaMon == MaMonHoc.Ly
                    ? x.HocSinh.DangKyHoc.Where(t => t.MonHoc.MaMon == MaMonHoc.Toan)
                        .Select(t => t.DiemDauVao).FirstOrDefault()
                    : null)))
            .ToListAsync();
        return danhSach.OrderByDescending(x => x.DiemXepLop ?? -1).ThenBy(x => x.HocSinhId).ToList();
    }

    /// <summary>Các lớp đang mở cùng khối, cùng môn và số chỗ còn trống. Lớp học đuổi lấy riêng.</summary>
    public async Task<List<LopConChoDto>> LayLopConCho(LocPhanLopDto loc, bool hocDuoi)
    {
        nguoiDung.KiemTraQuyen(loc.CoSoId, MaVaiTro.QuanLyCoSo);
        var mocHaiTuan = NgayGio.HomNay().AddDays(-QuyDinh.SoNgayDuocVaoThang);
        return await db.LopHoc.AsNoTracking()
            .Where(x => x.CoSoId == loc.CoSoId && x.Khoi == loc.Khoi && x.MonHocId == loc.MonHocId
                && x.TrangThai == TrangThaiLop.DangMo && (x.HinhThuc == HinhThucLop.HocDuoi) == hocDuoi)
            .OrderBy(x => x.TenLop)
            .Select(x => new LopConChoDto(x.Id, x.MaLop, x.TenLop, x.HinhThuc,
                x.XepLop.Count(h => h.NgayKetThuc == null && (h.Loai == LoaiXepLop.HocChinh || hocDuoi)), x.SiSoToiDa,
                x.DiemDauVaoTu, x.DiemDauVaoDen, x.NgayKhaiGiang, x.NgayKhaiGiang < mocHaiTuan,
                x.LichHoc.OrderBy(l => l.Thu).ThenBy(l => l.GioBatDau)
                    .Select(l => new LichHocDto(l.Thu, l.GioBatDau, l.GioKetThuc, l.Phong)).ToList()))
            .ToListAsync();
    }

    /// <summary>Học sinh đang học đuổi. Em đã được xác nhận đạt thì xếp vào lớp bằng chức năng chuyển lớp.</summary>
    public async Task<List<HocDuoiDto>> LayHocSinhHocDuoi(LocPhanLopDto loc)
    {
        nguoiDung.KiemTraQuyen(loc.CoSoId, MaVaiTro.QuanLyCoSo);
        return await db.XepLop.AsNoTracking()
            .Where(x => x.LopHoc.CoSoId == loc.CoSoId && x.LopHoc.Khoi == loc.Khoi && x.LopHoc.MonHocId == loc.MonHocId
                && x.Loai == LoaiXepLop.HocDuoi && x.NgayKetThuc == null && LopChinh.Contains(x.LopHoc.HinhThuc))
            .OrderBy(x => x.NgayBatDau).ThenBy(x => x.Id)
            .Select(x => new HocDuoiDto(x.Id, x.DangKyHoc.HocSinhId, x.DangKyHoc.HocSinh.MaHs, x.DangKyHoc.HocSinh.HoTen,
                x.LopHocId, x.LopHoc.TenLop, x.NgayBatDau,
                x.NguoiXacNhanDat!.HoTen,
                x.DangKyHoc.XepLop.Where(l => l.NgayKetThuc == null && l.LopHoc.HinhThuc == HinhThucLop.HocDuoi)
                    .Select(l => l.LopHoc.TenLop).FirstOrDefault(), x.DangKyHocId))
            .ToListAsync();
    }

    public async Task NhapDiem(List<NhapDiemDto> danhSach)
    {
        var ids = danhSach.Select(x => x.DangKyHocId).ToList();
        var dangKyHoc = await db.DangKyHoc.Include(x => x.HocSinh).Where(x => ids.Contains(x.Id)).ToListAsync();
        foreach (var dong in danhSach)
        {
            var dangKy = dangKyHoc.FirstOrDefault(x => x.Id == dong.DangKyHocId)
                ?? throw LoiNghiepVu.KhongTimThay("Có học sinh không đăng ký môn này.");
            nguoiDung.KiemTraQuyen(dangKy.HocSinh.CoSoId, MaVaiTro.QuanLyCoSo);
            dangKy.DiemDauVao = dong.Diem;
        }
        await db.SaveChangesAsync();
    }

    public async Task<KetQuaXepLopDto> XepLop(XepLopDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var lop = await KhoaLop(dto.LopHocId);
        var dangKy = await LayDangKy(dto.DangKyHocId);
        var hocSinh = dangKy.HocSinh;
        nguoiDung.KiemTraQuyen(hocSinh.CoSoId, MaVaiTro.QuanLyCoSo);

        KiemTraXepDuoc(dangKy, lop, dto.NgayBatDau, "ngayBatDau");
        var laLopChinh = LopChinh.Contains(lop.HinhThuc);
        if (laLopChinh)
        {
            if (dangKy.XepLop.Any(x => x.NgayKetThuc == null && LopChinh.Contains(x.LopHoc.HinhThuc)))
                throw LoiNghiepVu.XungDot("Học sinh đã có lớp ở môn này.");
            await KiemTraDaThi(dangKy);
        }

        // Lớp học đuổi chỉ nhận em đang phải học đuổi một lớp chính của môn này.
        var laLopHocDuoi = lop.HinhThuc == HinhThucLop.HocDuoi;
        if (laLopHocDuoi)
        {
            if (!dangKy.XepLop.Any(LaLanHocDuoiCanDat))
                throw new LoiNghiepVu("Học sinh không cần học đuổi môn này.", "dangKyHocId");
            if (dangKy.XepLop.Any(x => x.NgayKetThuc == null && x.LopHoc.HinhThuc == HinhThucLop.HocDuoi))
                throw LoiNghiepVu.XungDot("Học sinh đã có lớp học đuổi ở môn này.");
        }

        // Học sinh từng học chính môn này (chuyển lớp) thì không phải học đuổi.
        var daTungHocChinh = dangKy.XepLop.Any(x => x.Loai == LoaiXepLop.HocChinh && LopChinh.Contains(x.LopHoc.HinhThuc)
            && x.LopHoc.NamHoc == lop.NamHoc);
        var phaiHocDuoi = laLopChinh && !daTungHocChinh && QuyDinh.PhaiHocDuoi(lop.NgayKhaiGiang, dto.NgayBatDau);

        var xepLop = new XepLop
        {
            LopHocId = lop.Id,
            NgayBatDau = dto.NgayBatDau,
            Loai = phaiHocDuoi || laLopHocDuoi ? LoaiXepLop.HocDuoi : LoaiXepLop.HocChinh
        };
        if (!phaiHocDuoi)
        {
            await KiemTraConCho(lop);
            if (!laLopHocDuoi) ChuyenSangDangHoc(hocSinh, dto.NgayBatDau, lop);
        }
        dangKy.XepLop.Add(xepLop);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();

        return new KetQuaXepLopDto(xepLop.Id, xepLop.Loai, phaiHocDuoi
            ? $"Lớp {lop.TenLop} đã học hơn 2 tuần nên học sinh phải học đuổi trước."
            : $"Đã xếp học sinh vào lớp {lop.TenLop}.");
    }

    /// <summary>
    /// Giáo viên hoặc quản sinh đang phụ trách lớp xác nhận học đuổi đạt.
    /// Học sinh chưa vào lớp ngay, quản lý cơ sở xếp vào lớp sau bằng chức năng chuyển lớp.
    /// </summary>
    public async Task XacNhanDat(int lopHocId, int xepLopId)
    {
        if (!await quyenLop.LaNguoiPhuTrach(lopHocId, NgayGio.HomNay()))
            throw LoiNghiepVu.KhongCoQuyen("Bạn không phụ trách lớp này.");

        var hocDuoi = await db.XepLop.FirstOrDefaultAsync(x => x.Id == xepLopId && x.LopHocId == lopHocId)
            ?? throw LoiNghiepVu.KhongTimThay("Học sinh không có trong lớp này.");
        if (hocDuoi.Loai != LoaiXepLop.HocDuoi || hocDuoi.NgayKetThuc != null)
            throw new LoiNghiepVu("Học sinh không ở trạng thái học đuổi.");
        if (hocDuoi.NguoiXacNhanDatId != null)
            throw LoiNghiepVu.XungDot("Học sinh đã được xác nhận đạt rồi.");

        // Em học ở lớp học đuổi thì ghi đạt cho cả lần chờ vào lớp chính, và ngược lại.
        var cacDong = await db.XepLop.Where(x => x.DangKyHocId == hocDuoi.DangKyHocId && x.Loai == LoaiXepLop.HocDuoi
            && x.NgayKetThuc == null).ToListAsync();
        cacDong.ForEach(x => x.NguoiXacNhanDatId = nguoiDung.Id);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Chuyển lớp: kết thúc lớp cũ vào hôm trước ngày chuyển, học chính ở lớp mới từ ngày chuyển.
    /// Học đuổi đã đạt cũng vào lớp chính bằng cách này, lớp mới có thể là chính lớp đang học đuổi.
    /// </summary>
    public async Task<KetQuaXepLopDto> ChuyenLop(int xepLopId, ChuyenLopDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var lopMoi = await KhoaLop(dto.LopHocId);
        var lanCu = await LayXepLop(xepLopId);
        var dangKy = lanCu.DangKyHoc;

        if (lanCu.NgayKetThuc != null)
            throw LoiNghiepVu.XungDot("Học sinh đã rời lớp này rồi.");
        if (lanCu.LopHoc.HinhThuc == HinhThucLop.HocDuoi)
            throw new LoiNghiepVu("Đây là lớp học đuổi. Hãy chuyển từ dòng của lớp chính mà học sinh đang chờ vào.");
        if (lanCu.Loai == LoaiXepLop.HocDuoi && lanCu.NguoiXacNhanDatId == null)
            throw new LoiNghiepVu("Học sinh chưa được giáo viên hoặc quản sinh xác nhận học đuổi đạt.");
        if (LopChinh.Contains(lanCu.LopHoc.HinhThuc) != LopChinh.Contains(lopMoi.HinhThuc))
            throw new LoiNghiepVu("Chỉ chuyển giữa các lớp chính với nhau hoặc giữa các lớp tăng cường với nhau.", "lopHocId");
        if (dto.NgayChuyen <= lanCu.NgayBatDau)
            throw new LoiNghiepVu($"Học sinh vào lớp cũ ngày {lanCu.NgayBatDau:dd/MM/yyyy}, ngày chuyển phải sau ngày đó.", "ngayChuyen");
        if (dto.NgayChuyen > NgayGio.HomNay().AddDays(1))
            throw new LoiNghiepVu("Ngày chuyển muộn nhất là ngày mai.", "ngayChuyen");

        if (lanCu.Loai == LoaiXepLop.HocDuoi || lanCu.LopHocId != lopMoi.Id)
            lanCu.NgayKetThuc = dto.NgayChuyen.AddDays(-1);
        KetThucLopHocDuoi(dangKy, dto.NgayChuyen.AddDays(-1));
        KiemTraXepDuoc(dangKy, lopMoi, dto.NgayChuyen, "ngayChuyen");
        if (lopMoi.HinhThuc == HinhThucLop.HocDuoi)
            throw new LoiNghiepVu("Hãy chọn lớp chính.", "lopHocId");
        await KiemTraConCho(lopMoi);
        // Lưu trước để dòng cũ kết thúc rồi mới thêm dòng mới, vì hai dòng có thể cùng một lớp.
        await db.SaveChangesAsync();

        var lanMoi = new XepLop { LopHocId = lopMoi.Id, NgayBatDau = dto.NgayChuyen, Loai = LoaiXepLop.HocChinh };
        dangKy.XepLop.Add(lanMoi);
        ChuyenSangDangHoc(dangKy.HocSinh, dto.NgayChuyen, lopMoi);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return new KetQuaXepLopDto(lanMoi.Id, lanMoi.Loai, $"Đã xếp học sinh vào lớp {lopMoi.TenLop}.");
    }

    /// <summary>Cho học sinh rời lớp mà chưa có lớp mới.</summary>
    public async Task RoiLop(int xepLopId, DateOnly ngay)
    {
        var xepLop = await LayXepLop(xepLopId);
        if (xepLop.NgayKetThuc != null)
            throw new LoiNghiepVu("Học sinh đã rời lớp này rồi.");
        hocSinhService.KetThucXepLop(xepLop, ngay);
        if (LopChinh.Contains(xepLop.LopHoc.HinhThuc)) KetThucLopHocDuoi(xepLop.DangKyHoc, ngay);
        hocSinhService.ChuyenVeChoXepLopNeuHetLop(xepLop.DangKyHoc.HocSinh, ngay, "Rời lớp, chờ xếp lớp khác");
        await db.SaveChangesAsync();
    }

    /// <summary>Lần xếp lớp đang chờ học đuổi đạt để vào một lớp chính.</summary>
    private static bool LaLanHocDuoiCanDat(XepLop x) => x.Loai == LoaiXepLop.HocDuoi && x.NgayKetThuc == null
        && x.NguoiXacNhanDatId == null && LopChinh.Contains(x.LopHoc.HinhThuc);

    /// <summary>Vào lớp chính hoặc bỏ lớp chính thì thôi học ở lớp học đuổi.</summary>
    private void KetThucLopHocDuoi(DangKyHoc dangKy, DateOnly ngay)
    {
        foreach (var x in dangKy.XepLop.Where(x => x.NgayKetThuc == null && x.LopHoc.HinhThuc == HinhThucLop.HocDuoi).ToList())
        {
            if (x.NgayBatDau > ngay)
                db.XepLop.Remove(x); // chưa học buổi nào
            else
                x.NgayKetThuc = ngay;
        }
    }

    /// <summary>
    /// Đọc lớp và khóa dòng đó đến hết giao dịch. Hai quản lý cùng xếp vào chỗ cuối
    /// thì người sau phải chờ, khi đến lượt sẽ thấy lớp đã đủ.
    /// </summary>
    private async Task<LopHoc> KhoaLop(int id) =>
        await db.LopHoc.FromSql($"SELECT * FROM lop_hoc WHERE id = {id} FOR UPDATE").SingleOrDefaultAsync()
        ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");

    /// <summary>Các điều kiện chung khi xếp lớp và chuyển lớp. truongNgay là tên ô ngày để báo lỗi đúng chỗ.</summary>
    private static void KiemTraXepDuoc(DangKyHoc dangKy, LopHoc lop, DateOnly ngayBatDau, string truongNgay)
    {
        var hocSinh = dangKy.HocSinh;
        if (dangKy.TrangThai == TrangThaiDangKy.DaDung)
            throw new LoiNghiepVu("Học sinh đã dừng môn này.");
        if (KhongXepLop.Contains(hocSinh.TrangThai))
            throw new LoiNghiepVu("Học sinh đang nghỉ hoặc bị đình chỉ nên chưa xếp lớp được.");
        if (lop.CoSoId != hocSinh.CoSoId || lop.MonHocId != dangKy.MonHocId || lop.Khoi != hocSinh.Khoi)
            throw new LoiNghiepVu("Lớp phải cùng cơ sở, cùng khối và cùng môn với học sinh.", "lopHocId");
        if (lop.TrangThai == TrangThaiLop.DaDong)
            throw new LoiNghiepVu("Lớp đã đóng.", "lopHocId");
        if (ngayBatDau < lop.NgayKhaiGiang)
            throw new LoiNghiepVu($"Lớp khai giảng ngày {lop.NgayKhaiGiang:dd/MM/yyyy}, hãy chọn ngày từ hôm đó trở đi.", truongNgay);

        // Ngày kết thúc vẫn tính là còn học, nên lần học sau ở cùng lớp phải bắt đầu từ hôm sau.
        var lanTruoc = dangKy.XepLop.Where(x => x.LopHocId == lop.Id).MaxBy(x => x.NgayKetThuc ?? DateOnly.MaxValue);
        if (lanTruoc != null && lanTruoc.NgayKetThuc == null)
            throw LoiNghiepVu.XungDot("Học sinh đang ở lớp này rồi.", "lopHocId");
        if (lanTruoc?.NgayKetThuc >= ngayBatDau)
            throw new LoiNghiepVu($"Học sinh đã học lớp này đến hết ngày {lanTruoc.NgayKetThuc:dd/MM/yyyy}, hãy chọn ngày sau đó.", truongNgay);
    }

    private async Task KiemTraConCho(LopHoc lop)
    {
        var siSo = await db.XepLop.CountAsync(x => x.LopHocId == lop.Id && x.NgayKetThuc == null
            && (x.Loai == LoaiXepLop.HocChinh || lop.HinhThuc == HinhThucLop.HocDuoi));
        if (siSo >= lop.SiSoToiDa)
            throw LoiNghiepVu.XungDot($"Lớp {lop.TenLop} đã đủ {lop.SiSoToiDa} học sinh, hãy chọn lớp khác.", "lopHocId");
    }

    /// <summary>Sinh không thi đầu vào. Lý xếp theo điểm Toán nên chỉ cần có điểm Toán.</summary>
    private async Task KiemTraDaThi(DangKyHoc dangKy)
    {
        if (dangKy.DiemDauVao != null || dangKy.MonHoc.MaMon == MaMonHoc.Sinh) return;
        if (dangKy.MonHoc.MaMon == MaMonHoc.Ly && await db.DangKyHoc.AnyAsync(x =>
                x.HocSinhId == dangKy.HocSinhId && x.MonHoc.MaMon == MaMonHoc.Toan && x.DiemDauVao != null))
            return;
        throw new LoiNghiepVu("Học sinh chưa có điểm thi đầu vào.", "dangKyHocId");
    }

    private void ChuyenSangDangHoc(HocSinh hocSinh, DateOnly ngay, LopHoc lop)
    {
        if (hocSinh.TrangThai != TrangThaiHocSinh.DangHoc)
            hocSinhService.GhiLichSu(hocSinh, TrangThaiHocSinh.DangHoc, ngay, $"Vào lớp {lop.TenLop}");
    }

    private async Task<DangKyHoc> LayDangKy(int id) =>
        await db.DangKyHoc
            .Include(x => x.MonHoc)
            .Include(x => x.HocSinh)
            .Include(x => x.XepLop).ThenInclude(x => x.LopHoc)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id)
        ?? throw LoiNghiepVu.KhongTimThay("Học sinh chưa đăng ký môn này.");

    private async Task<XepLop> LayXepLop(int id)
    {
        var xepLop = await db.XepLop
            .Include(x => x.LopHoc)
            .Include(x => x.DangKyHoc).ThenInclude(x => x.HocSinh)
                .ThenInclude(x => x.DangKyHoc).ThenInclude(x => x.XepLop).ThenInclude(x => x.LopHoc)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lần xếp lớp này.");
        nguoiDung.KiemTraQuyen(xepLop.DangKyHoc.HocSinh.CoSoId, MaVaiTro.QuanLyCoSo);
        return xepLop;
    }
}
