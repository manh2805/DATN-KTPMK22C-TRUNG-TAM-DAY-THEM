using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>Buổi học của lớp: tạo từ lịch hằng tuần, thêm buổi bù, hủy buổi.</summary>
public class BuoiHocService(AppDbContext db, NguoiDungHienTai nguoiDung, QuyenLopService quyenLop)
{
    /// <summary>Cách đổi một buổi học sang dữ liệu trả về, dùng chung cho nhiều danh sách.</summary>
    public static readonly Expression<Func<BuoiHoc, BuoiHocDto>> SangDto = x => new BuoiHocDto(x.Id, x.LopHocId,
        x.LopHoc.TenLop, x.LopHoc.MonHoc.TenMon, x.Ngay, x.GioBatDau, x.GioKetThuc, x.Phong, x.CoKiemTra, x.TrangThai,
        x.DiemDanh.Count(d => d.TrangThai != TrangThaiDiemDanh.Nghi),
        x.DiemDanh.Count(d => d.TrangThai == TrangThaiDiemDanh.Nghi),
        x.TrangThai == TrangThaiBuoi.DaHoc && x.CoKiemTra && x.DiemDanh.Any(d => d.TrangThai != TrangThaiDiemDanh.Nghi
            && (d.KetQua == null || (d.KetQua.DiemKiemTra == null && !d.KetQua.KhongKiemTra))));

    public async Task<List<BuoiHocDto>> LayTheoThang(int lopHocId, short thang, short nam)
    {
        await quyenLop.LayLopDuocXem(lopHocId);
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        return await db.BuoiHoc.AsNoTracking()
            .Where(x => x.LopHocId == lopHocId && x.Ngay >= dau && x.Ngay <= cuoi)
            .OrderBy(x => x.Ngay).ThenBy(x => x.GioBatDau)
            .Select(SangDto).ToListAsync();
    }

    /// <summary>Các buổi trong ngày của những lớp người dùng được xem, dùng cho màn hình hôm nay.</summary>
    public async Task<List<BuoiHocDto>> LayTheoNgay(DateOnly ngay)
    {
        var lop = quyenLop.LocLopDuocXem(db.LopHoc, MaVaiTro.QuanLyCoSo).Select(x => x.Id);
        return await db.BuoiHoc.AsNoTracking()
            .Where(x => x.Ngay == ngay && lop.Contains(x.LopHocId))
            .OrderBy(x => x.GioBatDau).ThenBy(x => x.LopHoc.TenLop)
            .Select(SangDto).ToListAsync();
    }

    /// <summary>Các buổi trước ngày đã cho mà chưa điểm danh, bỏ qua lớp chưa có học sinh vào ngày đó.</summary>
    public IQueryable<BuoiHoc> ChuaDiemDanh(int coSoId, DateOnly truocNgay) =>
        db.BuoiHoc.AsNoTracking()
            .Where(x => x.LopHoc.CoSoId == coSoId && x.Ngay < truocNgay && x.TrangThai == TrangThaiBuoi.ChuaHoc
                && x.LopHoc.XepLop.Any(h => h.NgayBatDau <= x.Ngay && (h.NgayKetThuc == null || h.NgayKetThuc >= x.Ngay)
                    && (h.Loai == LoaiXepLop.HocChinh || x.LopHoc.HinhThuc == HinhThucLop.HocDuoi)
                    && h.DangKyHoc.HocSinh.TrangThai != TrangThaiHocSinh.TamNghi && h.DangKyHoc.HocSinh.TrangThai != TrangThaiHocSinh.DinhChi));

    /// <summary>Quản lý cơ sở tạo buổi học cả tháng cho mọi lớp đang mở. Chạy lại nhiều lần không bị trùng.</summary>
    public async Task<int> TaoTheoLich(int coSoId, short thang, short nam)
    {
        nguoiDung.KiemTraQuyen(coSoId, MaVaiTro.QuanLyCoSo);
        return await TaoTheoLich(db.LopHoc.Where(x => x.CoSoId == coSoId),
            NgayGio.DauThang(nam, thang), NgayGio.CuoiThang(nam, thang));
    }

    public async Task<int> TaoTheoLich(IQueryable<LopHoc> locLop, DateOnly tuNgay, DateOnly denNgay)
    {
        var danhSachLop = await locLop.Where(x => x.TrangThai == TrangThaiLop.DangMo).Include(x => x.LichHoc).ToListAsync();
        var ids = danhSachLop.Select(x => x.Id).ToList();
        var daCo = (await db.BuoiHoc.Where(x => ids.Contains(x.LopHocId) && x.Ngay >= tuNgay && x.Ngay <= denNgay)
            .Select(x => new { x.LopHocId, x.Ngay, x.GioBatDau }).ToListAsync()).ToHashSet();
        var daChotSo = (await db.SoHocTap.Where(x => ids.Contains(x.LopHocId) && x.TrangThai == TrangThaiSo.DaChot)
            .Select(x => new { x.LopHocId, x.Thang, x.Nam }).ToListAsync()).ToHashSet();

        var soBuoi = 0;
        foreach (var lop in danhSachLop)
            foreach (var buoi in TinhBuoiTheoLich(lop, tuNgay, denNgay))
            {
                if (daChotSo.Contains(new { LopHocId = lop.Id, Thang = (short)buoi.Ngay.Month, Nam = (short)buoi.Ngay.Year })
                    || !daCo.Add(new { LopHocId = lop.Id, buoi.Ngay, buoi.GioBatDau }))
                    continue;
                buoi.LopHocId = lop.Id;
                db.BuoiHoc.Add(buoi);
                soBuoi++;
            }
        await db.SaveChangesAsync();
        return soBuoi;
    }

    /// <summary>Lớp mới mở thì tạo luôn các buổi của tháng này, hoặc đến hết tháng khai giảng nếu khai giảng sau.</summary>
    public Task TaoChoLopMoi(LopHoc lop)
    {
        var homNay = NgayGio.HomNay();
        var thangCuoi = lop.NgayKhaiGiang > homNay ? lop.NgayKhaiGiang : homNay;
        return TaoTheoLich(db.LopHoc.Where(x => x.Id == lop.Id), NgayGio.DauThang(homNay.Year, homNay.Month),
            NgayGio.CuoiThang(thangCuoi.Year, thangCuoi.Month));
    }

    /// <summary>Tính các buổi của lớp trong khoảng ngày theo lịch hằng tuần, không tính trước ngày khai giảng.</summary>
    public static IEnumerable<BuoiHoc> TinhBuoiTheoLich(LopHoc lop, DateOnly tuNgay, DateOnly denNgay)
    {
        for (var ngay = tuNgay > lop.NgayKhaiGiang ? tuNgay : lop.NgayKhaiGiang; ngay <= denNgay; ngay = ngay.AddDays(1))
            foreach (var lich in lop.LichHoc.Where(x => x.Thu == QuyDinh.LayThu(ngay)))
                yield return new BuoiHoc
                {
                    Ngay = ngay,
                    GioBatDau = lich.GioBatDau,
                    GioKetThuc = lich.GioKetThuc,
                    Phong = lich.Phong,
                    CoKiemTra = lop.HinhThuc != HinhThucLop.TangCuong
                };
    }

    /// <summary>
    /// Lớp đổi lịch: các buổi chưa học từ ngày mai theo lịch cũ được bỏ đi, rồi tạo lại theo lịch mới
    /// đến hết tháng này (hoặc hết tháng cuối đã có buổi). Buổi bù thêm tay không nằm trong lịch cũ nên giữ nguyên.
    /// </summary>
    public async Task DoiLich(LopHoc lop, List<LichHoc> lichCu)
    {
        var ngayMai = NgayGio.HomNay().AddDays(1);
        var chuaHoc = await db.BuoiHoc
            .Where(x => x.LopHocId == lop.Id && x.Ngay >= ngayMai && x.TrangThai == TrangThaiBuoi.ChuaHoc).ToListAsync();
        var theoLichCu = chuaHoc.Where(b => lichCu.Any(l => l.Thu == QuyDinh.LayThu(b.Ngay) && l.GioBatDau == b.GioBatDau)).ToList();

        var ngayCuoi = chuaHoc.Select(x => x.Ngay).Append(NgayGio.HomNay()).Append(lop.NgayKhaiGiang).Max();
        db.BuoiHoc.RemoveRange(theoLichCu);
        await db.SaveChangesAsync();
        await TaoTheoLich(db.LopHoc.Where(x => x.Id == lop.Id), ngayMai, NgayGio.CuoiThang(ngayCuoi.Year, ngayCuoi.Month));
    }

    /// <summary>Lớp đóng thì hủy các buổi chưa học sau ngày đóng.</summary>
    public async Task HuyBuoiChuaHoc(int lopHocId, DateOnly sauNgay)
    {
        var chuaHoc = await db.BuoiHoc.Where(x => x.LopHocId == lopHocId && x.Ngay > sauNgay
            && x.TrangThai == TrangThaiBuoi.ChuaHoc).ToListAsync();
        chuaHoc.ForEach(x => x.TrangThai = TrangThaiBuoi.DaHuy);
    }

    /// <summary>Thêm một buổi ngoài lịch, ví dụ buổi bù cho cả lớp hoặc buổi học đuổi.</summary>
    public async Task<int> Them(int lopHocId, BuoiHocThemDto dto)
    {
        var lop = await quyenLop.LayLopDeXepLich(lopHocId, dto.Ngay);
        if (lop.TrangThai == TrangThaiLop.DaDong)
            throw new LoiNghiepVu("Lớp đã đóng.");
        if (dto.Ngay < lop.NgayKhaiGiang)
            throw new LoiNghiepVu($"Lớp khai giảng ngày {lop.NgayKhaiGiang:dd/MM/yyyy}, hãy chọn ngày từ hôm đó trở đi.", "ngay");
        await quyenLop.KiemTraChuaChotSo(lopHocId, dto.Ngay);
        if (await db.BuoiHoc.AnyAsync(x => x.LopHocId == lopHocId && x.Ngay == dto.Ngay && x.GioBatDau == dto.GioBatDau))
            throw LoiNghiepVu.XungDot("Lớp đã có buổi học vào giờ này.", "gioBatDau");

        var buoi = new BuoiHoc { LopHocId = lopHocId, Ngay = dto.Ngay };
        await GanThongTin(buoi, lop.CoSoId, dto);
        db.BuoiHoc.Add(buoi);
        await db.SaveChangesAsync();
        return buoi.Id;
    }

    public async Task Sua(int id, BuoiHocSuaDto dto)
    {
        var buoi = await LayDeSua(id);
        if (buoi.TrangThai == TrangThaiBuoi.DaHuy)
            throw new LoiNghiepVu("Buổi học đã hủy.");
        if (await db.BuoiHoc.AnyAsync(x => x.Id != id && x.LopHocId == buoi.LopHocId && x.Ngay == buoi.Ngay
                && x.GioBatDau == dto.GioBatDau))
            throw LoiNghiepVu.XungDot("Lớp đã có buổi học vào giờ này.", "gioBatDau");
        await GanThongTin(buoi, buoi.LopHoc.CoSoId, dto);
        await db.SaveChangesAsync();
    }

    /// <summary>Hủy buổi học, ví dụ khi lớp nghỉ đột xuất. Buổi đã điểm danh thì không hủy được.</summary>
    public async Task Huy(int id)
    {
        var buoi = await LayDeSua(id);
        if (buoi.TrangThai != TrangThaiBuoi.ChuaHoc)
            throw LoiNghiepVu.XungDot("Chỉ hủy được buổi chưa điểm danh.");
        buoi.TrangThai = TrangThaiBuoi.DaHuy;
        await db.SaveChangesAsync();
    }

    private async Task<BuoiHoc> LayDeSua(int id)
    {
        var buoi = await db.BuoiHoc.Include(x => x.LopHoc).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy buổi học.");
        await quyenLop.LayLopDeXepLich(buoi.LopHocId, buoi.Ngay);
        await quyenLop.KiemTraChuaChotSo(buoi.LopHocId, buoi.Ngay);
        return buoi;
    }

    private async Task GanThongTin(BuoiHoc buoi, int coSoId, BuoiHocSuaDto dto)
    {
        if (dto.GioKetThuc <= dto.GioBatDau)
            throw new LoiNghiepVu("Giờ kết thúc phải sau giờ bắt đầu.", "gioKetThuc");
        var phong = string.IsNullOrWhiteSpace(dto.Phong) ? null : dto.Phong.Trim();
        if (phong != null)
        {
            var trung = await db.BuoiHoc.Where(x => x.Id != buoi.Id && x.LopHoc.CoSoId == coSoId && x.Ngay == buoi.Ngay
                    && x.TrangThai != TrangThaiBuoi.DaHuy && x.Phong!.ToLower() == phong.ToLower()
                    && x.GioBatDau < dto.GioKetThuc && dto.GioBatDau < x.GioKetThuc)
                .Select(x => x.LopHoc.MaLop).FirstOrDefaultAsync();
            if (trung != null)
                throw LoiNghiepVu.XungDot($"Phòng {phong} đã có lớp {trung} vào giờ này.", "phong");
        }
        buoi.GioBatDau = dto.GioBatDau;
        buoi.GioKetThuc = dto.GioKetThuc;
        buoi.Phong = phong;
        buoi.CoKiemTra = dto.CoKiemTra;
    }
}
