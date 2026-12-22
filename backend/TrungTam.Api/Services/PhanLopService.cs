using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC4: nhập điểm thi đầu vào và phân lớp.</summary>
public class PhanLopService(AppDbContext db, NguoiDungHienTai nguoiDung, HocSinhService hocSinhService)
{
    /// <summary>Lớp chính của môn. Lớp tăng cường, học đuổi chỉ là học thêm nên không tính là đã có lớp.</summary>
    private static readonly HinhThucLop[] LopChinh = [HinhThucLop.ChinhKhoa, HinhThucLop.PhanHoa];

    /// <summary>Học sinh đã đăng ký môn mà chưa có lớp, điểm cao xếp trước.</summary>
    public async Task<List<HocSinhChoLopDto>> LayHocSinhCho(LocPhanLopDto loc)
    {
        nguoiDung.KiemTraQuyen(loc.CoSoId, MaVaiTro.QuanLyCoSo);
        var danhSach = await db.DangKyHoc.AsNoTracking()
            .Where(x => x.HocSinh.CoSoId == loc.CoSoId && x.HocSinh.Khoi == loc.Khoi && x.MonHocId == loc.MonHocId
                && x.TrangThai == TrangThaiDangKy.DangKy
                && x.HocSinh.TrangThai != TrangThaiHocSinh.NghiHan && x.HocSinh.TrangThai != TrangThaiHocSinh.TamNghi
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

    /// <summary>Các lớp đang mở cùng khối, cùng môn và số chỗ còn trống.</summary>
    public async Task<List<LopConChoDto>> LayLopConCho(LocPhanLopDto loc)
    {
        nguoiDung.KiemTraQuyen(loc.CoSoId, MaVaiTro.QuanLyCoSo);
        var mocHaiTuan = NgayGio.HomNay().AddDays(-QuyDinh.SoNgayDuocVaoThang);
        return await db.LopHoc.AsNoTracking()
            .Where(x => x.CoSoId == loc.CoSoId && x.Khoi == loc.Khoi && x.MonHocId == loc.MonHocId
                && x.TrangThai == TrangThaiLop.DangMo && x.HinhThuc != HinhThucLop.HocDuoi)
            .OrderBy(x => x.TenLop)
            .Select(x => new LopConChoDto(x.Id, x.MaLop, x.TenLop, x.HinhThuc,
                x.XepLop.Count(h => h.NgayKetThuc == null && h.Loai == LoaiXepLop.HocChinh), x.SiSoToiDa,
                x.NgayKhaiGiang, x.NgayKhaiGiang < mocHaiTuan,
                x.LichHoc.OrderBy(l => l.Thu).ThenBy(l => l.GioBatDau)
                    .Select(l => new LichHocDto(l.Thu, l.GioBatDau, l.GioKetThuc, l.Phong)).ToList()))
            .ToListAsync();
    }

    /// <summary>Học sinh đang học đuổi, chờ xác nhận đạt để vào lớp.</summary>
    public async Task<List<HocDuoiDto>> LayHocSinhHocDuoi(LocPhanLopDto loc)
    {
        nguoiDung.KiemTraQuyen(loc.CoSoId, MaVaiTro.QuanLyCoSo);
        return await db.XepLop.AsNoTracking()
            .Where(x => x.LopHoc.CoSoId == loc.CoSoId && x.LopHoc.Khoi == loc.Khoi && x.LopHoc.MonHocId == loc.MonHocId
                && x.Loai == LoaiXepLop.HocDuoi && x.NgayKetThuc == null)
            .OrderBy(x => x.NgayBatDau).ThenBy(x => x.Id)
            .Select(x => new HocDuoiDto(x.Id, x.DangKyHoc.HocSinhId, x.DangKyHoc.HocSinh.MaHs, x.DangKyHoc.HocSinh.HoTen,
                x.LopHocId, x.LopHoc.TenLop, x.NgayBatDau))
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

        if (dangKy.TrangThai == TrangThaiDangKy.DaDung)
            throw new LoiNghiepVu("Học sinh đã dừng môn này.");
        if (hocSinh.TrangThai is TrangThaiHocSinh.NghiHan or TrangThaiHocSinh.TamNghi)
            throw new LoiNghiepVu("Học sinh đang nghỉ nên chưa xếp lớp được.");
        if (lop.CoSoId != hocSinh.CoSoId || lop.MonHocId != dangKy.MonHocId || lop.Khoi != hocSinh.Khoi)
            throw new LoiNghiepVu("Lớp phải cùng cơ sở, cùng khối và cùng môn với học sinh.", "lopHocId");
        if (lop.TrangThai == TrangThaiLop.DaDong)
            throw new LoiNghiepVu("Lớp đã đóng.", "lopHocId");
        if (lop.HinhThuc == HinhThucLop.HocDuoi)
            throw new LoiNghiepVu("Hãy chọn lớp chính, hệ thống tự ghi học đuổi nếu lớp đã học hơn 2 tuần.", "lopHocId");
        if (dto.NgayBatDau < lop.NgayKhaiGiang)
            throw new LoiNghiepVu($"Lớp khai giảng ngày {lop.NgayKhaiGiang:dd/MM/yyyy}, hãy chọn ngày từ hôm đó trở đi.", "ngayBatDau");

        // Ngày kết thúc vẫn tính là còn học, nên lần học sau ở cùng lớp phải bắt đầu từ hôm sau.
        var lanTruoc = dangKy.XepLop.Where(x => x.LopHocId == lop.Id).MaxBy(x => x.NgayKetThuc ?? DateOnly.MaxValue);
        if (lanTruoc != null && lanTruoc.NgayKetThuc == null)
            throw LoiNghiepVu.XungDot("Học sinh đang ở lớp này rồi.", "lopHocId");
        if (lanTruoc?.NgayKetThuc >= dto.NgayBatDau)
            throw new LoiNghiepVu($"Học sinh đã học lớp này đến hết ngày {lanTruoc.NgayKetThuc:dd/MM/yyyy}, hãy chọn ngày sau đó.", "ngayBatDau");

        var laLopChinh = LopChinh.Contains(lop.HinhThuc);
        if (laLopChinh)
        {
            if (dangKy.XepLop.Any(x => x.NgayKetThuc == null && LopChinh.Contains(x.LopHoc.HinhThuc)))
                throw LoiNghiepVu.XungDot("Học sinh đã có lớp ở môn này.");
            await KiemTraDaThi(dangKy);
        }

        // Học sinh từng học chính môn này (chuyển lớp) thì không phải học đuổi.
        var daTungHocChinh = dangKy.XepLop.Any(x => x.Loai == LoaiXepLop.HocChinh && LopChinh.Contains(x.LopHoc.HinhThuc)
            && x.LopHoc.NamHoc == lop.NamHoc);
        var phaiHocDuoi = laLopChinh && !daTungHocChinh && QuyDinh.PhaiHocDuoi(lop.NgayKhaiGiang, dto.NgayBatDau);

        var xepLop = new XepLop
        {
            LopHocId = lop.Id,
            NgayBatDau = dto.NgayBatDau,
            Loai = phaiHocDuoi ? LoaiXepLop.HocDuoi : LoaiXepLop.HocChinh
        };
        if (!phaiHocDuoi)
        {
            await KiemTraConCho(lop);
            ChuyenSangDangHoc(hocSinh, dto.NgayBatDau, lop);
        }
        dangKy.XepLop.Add(xepLop);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();

        return new KetQuaXepLopDto(xepLop.Id, xepLop.Loai, phaiHocDuoi
            ? $"Lớp {lop.TenLop} đã học hơn 2 tuần nên học sinh phải học đuổi trước."
            : $"Đã xếp học sinh vào lớp {lop.TenLop}.");
    }

    /// <summary>Học đuổi đạt: kết thúc dòng học đuổi và xếp vào lớp chính.</summary>
    public async Task<KetQuaXepLopDto> XacNhanDat(int xepLopId, DateOnly ngayVaoLop)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var hocDuoi = await LayXepLop(xepLopId);
        if (hocDuoi.Loai != LoaiXepLop.HocDuoi || hocDuoi.NgayKetThuc != null)
            throw new LoiNghiepVu("Học sinh không ở trạng thái học đuổi.");
        if (ngayVaoLop <= hocDuoi.NgayBatDau)
            throw new LoiNghiepVu($"Học sinh học đuổi từ ngày {hocDuoi.NgayBatDau:dd/MM/yyyy}, ngày vào lớp phải sau ngày đó.", "ngay");
        if (hocDuoi.DangKyHoc.HocSinh.TrangThai is TrangThaiHocSinh.NghiHan or TrangThaiHocSinh.TamNghi)
            throw new LoiNghiepVu("Học sinh đang nghỉ nên chưa vào lớp được.");

        var lop = await KhoaLop(hocDuoi.LopHocId);
        await KiemTraConCho(lop);

        hocDuoi.NgayKetThuc = ngayVaoLop.AddDays(-1);
        // Lưu trước để dòng học đuổi kết thúc rồi mới thêm dòng học chính của cùng lớp.
        await db.SaveChangesAsync();

        var hocChinh = new XepLop { LopHocId = lop.Id, NgayBatDau = ngayVaoLop, Loai = LoaiXepLop.HocChinh };
        hocDuoi.DangKyHoc.XepLop.Add(hocChinh);
        ChuyenSangDangHoc(hocDuoi.DangKyHoc.HocSinh, ngayVaoLop, lop);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return new KetQuaXepLopDto(hocChinh.Id, hocChinh.Loai, $"Đã xếp học sinh vào lớp {lop.TenLop}.");
    }

    /// <summary>Cho học sinh rời lớp, ví dụ để chuyển sang lớp khác cùng môn.</summary>
    public async Task RoiLop(int xepLopId, DateOnly ngay)
    {
        var xepLop = await LayXepLop(xepLopId);
        if (xepLop.NgayKetThuc != null)
            throw new LoiNghiepVu("Học sinh đã rời lớp này rồi.");
        hocSinhService.KetThucXepLop(xepLop, ngay);
        hocSinhService.ChuyenVeChoXepLopNeuHetLop(xepLop.DangKyHoc.HocSinh, ngay, "Rời lớp, chờ xếp lớp khác");
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Đọc lớp và khóa dòng đó đến hết giao dịch. Hai quản lý cùng xếp vào chỗ cuối
    /// thì người sau phải chờ, khi đến lượt sẽ thấy lớp đã đủ.
    /// </summary>
    private async Task<LopHoc> KhoaLop(int id) =>
        await db.LopHoc.FromSql($"SELECT * FROM lop_hoc WHERE id = {id} FOR UPDATE").SingleOrDefaultAsync()
        ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");

    private async Task KiemTraConCho(LopHoc lop)
    {
        var siSo = await db.XepLop.CountAsync(x =>
            x.LopHocId == lop.Id && x.NgayKetThuc == null && x.Loai == LoaiXepLop.HocChinh);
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
            .Include(x => x.DangKyHoc).ThenInclude(x => x.HocSinh)
                .ThenInclude(x => x.DangKyHoc).ThenInclude(x => x.XepLop)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lần xếp lớp này.");
        nguoiDung.KiemTraQuyen(xepLop.DangKyHoc.HocSinh.CoSoId, MaVaiTro.QuanLyCoSo);
        return xepLop;
    }
}
