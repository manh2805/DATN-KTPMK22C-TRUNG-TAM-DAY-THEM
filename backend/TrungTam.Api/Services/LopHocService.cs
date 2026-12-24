using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC5: mở lớp, sửa lớp, đóng lớp.</summary>
public class LopHocService(AppDbContext db, NguoiDungHienTai nguoiDung, PhanCongService phanCongService,
    QuyenLopService quyenLop, BuoiHocService buoiHocService)
{
    public async Task<TrangKetQua<LopHocDongDto>> LayDanhSach(string? tuKhoa, int? coSoId, short? khoi, int? monHocId,
        TrangThaiLop? trangThai, int trang, int soDong)
    {
        var truyVan = LocTheoQuyen(db.LopHoc.AsNoTracking());
        if (coSoId != null) truyVan = truyVan.Where(x => x.CoSoId == coSoId);
        if (khoi != null) truyVan = truyVan.Where(x => x.Khoi == khoi);
        if (monHocId != null) truyVan = truyVan.Where(x => x.MonHocId == monHocId);
        if (trangThai != null) truyVan = truyVan.Where(x => x.TrangThai == trangThai);
        if (!string.IsNullOrWhiteSpace(tuKhoa))
            truyVan = truyVan.Where(x => EF.Functions.ILike(x.MaLop, $"%{tuKhoa.Trim()}%"));

        var homNay = NgayGio.HomNay();
        var tongSo = await truyVan.CountAsync();
        var duLieu = await truyVan.OrderBy(x => x.Khoi).ThenBy(x => x.MaLop)
            .Skip((trang - 1) * soDong).Take(soDong)
            .Select(x => new LopHocDongDto(x.Id, x.MaLop, x.TenLop, x.Khoi, x.MonHocId, x.MonHoc.TenMon,
                x.CoSoId, x.CoSo.TenCoSo, x.NamHoc, x.HinhThuc,
                x.XepLop.Count(h => h.NgayKetThuc == null
                    && (h.Loai == LoaiXepLop.HocChinh || x.HinhThuc == HinhThucLop.HocDuoi)), x.SiSoToiDa, x.TrangThai,
                x.PhanCong.Where(p => p.NhiemVu == NhiemVu.GiaoVienChinh && (p.DenNgay == null || p.DenNgay >= homNay))
                    .Select(p => p.NhanSu.HoTen).ToList(),
                x.PhanCong.Where(p => p.NhiemVu == NhiemVu.QuanSinh && (p.DenNgay == null || p.DenNgay >= homNay))
                    .Select(p => p.NhanSu.HoTen).ToList()))
            .ToListAsync();
        return new TrangKetQua<LopHocDongDto>(duLieu, tongSo, trang, soDong);
    }

    public async Task<LopHocChiTietDto> LayChiTiet(int id) =>
        await LocTheoQuyen(db.LopHoc.AsNoTracking()).Where(x => x.Id == id)
            .Select(x => new LopHocChiTietDto(x.Id, x.MaLop, x.TenLop, x.Khoi, x.MonHocId, x.MonHoc.TenMon,
                x.CoSoId, x.CoSo.TenCoSo, x.NamHoc, x.HinhThuc,
                x.XepLop.Count(h => h.NgayKetThuc == null
                    && (h.Loai == LoaiXepLop.HocChinh || x.HinhThuc == HinhThucLop.HocDuoi)), x.SiSoToiDa,
                x.DiemDauVaoTu, x.DiemDauVaoDen, x.DiemChuan, x.DiemQuaKscl, x.DonGia, x.NgayKhaiGiang, x.TrangThai,
                x.LichHoc.OrderBy(l => l.Thu).ThenBy(l => l.GioBatDau)
                    .Select(l => new LichHocDto(l.Thu, l.GioBatDau, l.GioKetThuc, l.Phong)).ToList(),
                x.PhanCong.OrderBy(p => p.TuNgay).ThenBy(p => p.Id)
                    .Select(p => new PhanCongDto(p.Id, p.NhanSuId, p.NhanSu.HoTen, p.NhiemVu, p.TuNgay, p.DenNgay)).ToList()))
            .AsSplitQuery()
            .FirstOrDefaultAsync()
        ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");

    public async Task<List<HocSinhTrongLopDto>> LayHocSinh(int id)
    {
        if (!await LocTheoQuyen(db.LopHoc).AnyAsync(x => x.Id == id))
            throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");
        return await db.XepLop.AsNoTracking()
            .Where(x => x.LopHocId == id && x.NgayKetThuc == null)
            .OrderBy(x => x.Loai).ThenBy(x => x.DangKyHoc.HocSinh.MaHs)
            .Select(x => new HocSinhTrongLopDto(x.Id, x.DangKyHoc.HocSinhId, x.DangKyHoc.HocSinh.MaHs,
                x.DangKyHoc.HocSinh.HoTen, x.DangKyHoc.HocSinh.Truong, x.DangKyHoc.HocSinh.TrangThai, x.Loai, x.NgayBatDau,
                x.NguoiXacNhanDatId != null))
            .ToListAsync();
    }

    public async Task<int> Them(LopHocTaoDto dto)
    {
        nguoiDung.KiemTraQuyen(dto.CoSoId, MaVaiTro.QuanLyCoSo);
        var coSo = await db.CoSo.FindAsync(dto.CoSoId) ?? throw new LoiNghiepVu("Cơ sở không tồn tại.", "coSoId");
        var monHoc = await db.MonHoc.FindAsync(dto.MonHocId) ?? throw new LoiNghiepVu("Môn học không tồn tại.", "monHocId");
        if (int.Parse(dto.NamHoc[5..]) != int.Parse(dto.NamHoc[..4]) + 1)
            throw new LoiNghiepVu("Năm học phải gồm hai năm liền nhau, ví dụ 2026-2027.", "namHoc");

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var lop = new LopHoc
        {
            CoSoId = dto.CoSoId,
            CoSo = coSo,
            MonHocId = dto.MonHocId,
            MonHoc = monHoc,
            Khoi = dto.Khoi,
            NamHoc = dto.NamHoc,
            HinhThuc = dto.HinhThuc
        };
        await GanThongTin(lop, dto);
        db.LopHoc.Add(lop);
        await db.SaveChangesAsync();
        await buoiHocService.TaoChoLopMoi(lop);
        await giaoDich.CommitAsync();
        return lop.Id;
    }

    /// <summary>Sửa lớp. Cơ sở, khối, môn, năm học, hình thức cố định từ lúc mở lớp.</summary>
    public async Task Sua(int id, LopHocSuaDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var lop = await LayDeSua(id);
        if (lop.TrangThai == TrangThaiLop.DaDong)
            throw new LoiNghiepVu("Lớp đã đóng nên không sửa được.");

        var siSo = await DemHocSinh(id, lop.HinhThuc == HinhThucLop.HocDuoi ? null : LoaiXepLop.HocChinh);
        if (dto.SiSoToiDa < siSo)
            throw new LoiNghiepVu($"Lớp đang có {siSo} học sinh nên số tối đa không được nhỏ hơn.", "siSoToiDa");
        if (await db.XepLop.AnyAsync(x => x.LopHocId == id && x.NgayBatDau < dto.NgayKhaiGiang))
            throw new LoiNghiepVu("Đã có học sinh vào lớp trước ngày khai giảng mới.", "ngayKhaiGiang");

        var khaiGiangCu = lop.NgayKhaiGiang;
        var lichCu = lop.LichHoc
            .Select(x => new LichHoc { Thu = x.Thu, GioBatDau = x.GioBatDau, GioKetThuc = x.GioKetThuc, Phong = x.Phong }).ToList();
        await GanThongTin(lop, dto);
        // Đổi giờ học thì phải xem lại lịch của những người đang phụ trách lớp.
        await phanCongService.KiemTraTrungLichCaLop(lop);
        await db.SaveChangesAsync();
        if (lop.NgayKhaiGiang != khaiGiangCu || !GiongNhau(lichCu, lop.LichHoc))
            await buoiHocService.DoiLich(lop, lichCu);
        await giaoDich.CommitAsync();
    }

    public async Task Dong(int id)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var lop = await LayDeSua(id);
        if (lop.TrangThai == TrangThaiLop.DaDong)
            throw new LoiNghiepVu("Lớp đã đóng rồi.");
        if (await DemHocSinh(id, null) > 0)
            throw LoiNghiepVu.XungDot("Lớp còn học sinh nên chưa đóng được. Hãy chuyển học sinh sang lớp khác trước.");

        lop.TrangThai = TrangThaiLop.DaDong;
        phanCongService.KetThucTatCa(lop, NgayGio.HomNay());
        await buoiHocService.HuyBuoiChuaHoc(id, NgayGio.HomNay());
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }

    /// <summary>Kế toán cũng xem được thông tin lớp của cơ sở mình để thu học phí.</summary>
    private IQueryable<LopHoc> LocTheoQuyen(IQueryable<LopHoc> truyVan) =>
        quyenLop.LocLopDuocXem(truyVan, MaVaiTro.QuanLyCoSo, MaVaiTro.KeToan);

    private async Task<LopHoc> LayDeSua(int id)
    {
        // Khóa dòng lớp để không ai xếp thêm học sinh trong lúc sửa hoặc đóng lớp.
        var lop = await db.LopHoc.FromSql($"SELECT * FROM lop_hoc WHERE id = {id} FOR UPDATE").SingleOrDefaultAsync()
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");
        nguoiDung.KiemTraQuyen(lop.CoSoId, MaVaiTro.QuanLyCoSo);
        await db.Entry(lop).Reference(x => x.CoSo).LoadAsync();
        await db.Entry(lop).Reference(x => x.MonHoc).LoadAsync();
        await db.Entry(lop).Collection(x => x.LichHoc).LoadAsync();
        await db.Entry(lop).Collection(x => x.PhanCong).LoadAsync();
        return lop;
    }

    private Task<int> DemHocSinh(int lopHocId, LoaiXepLop? loai) =>
        db.XepLop.CountAsync(x => x.LopHocId == lopHocId && x.NgayKetThuc == null && (loai == null || x.Loai == loai));

    private static bool GiongNhau(List<LichHoc> a, List<LichHoc> b) =>
        a.Count == b.Count && a.All(x => b.Any(y => x.Thu == y.Thu && x.GioBatDau == y.GioBatDau
            && x.GioKetThuc == y.GioKetThuc && x.Phong == y.Phong));

    /// <summary>Kiểm tra và gán các thông tin dùng chung cho thêm và sửa lớp.</summary>
    private async Task GanThongTin(LopHoc lop, LopHocSuaDto dto)
    {
        if (dto.NgayKhaiGiang.Year < 2020)
            throw new LoiNghiepVu("Chưa nhập ngày khai giảng.", "ngayKhaiGiang");
        if (lop.HinhThuc == HinhThucLop.PhanHoa && dto.SiSoToiDa > QuyDinh.SiSoToiDaPhanHoa)
            throw new LoiNghiepVu($"Lớp phân hóa có tối đa {QuyDinh.SiSoToiDaPhanHoa} học sinh.", "siSoToiDa");

        if (dto.DiemDauVaoDen < dto.DiemDauVaoTu)
            throw new LoiNghiepVu("Điểm đầu vào cao nhất phải lớn hơn hoặc bằng điểm thấp nhất.", "diemDauVaoDen");

        var maLop = QuyDinh.TaoMaLop(lop.CoSo.MaCoSo, dto.TenLop, lop.MonHoc.MaMon, lop.NamHoc);
        if (maLop.Length > 30)
            throw new LoiNghiepVu("Tên lớp quá dài.", "tenLop");
        if (await db.LopHoc.AnyAsync(x => x.MaLop == maLop && x.Id != lop.Id))
            throw LoiNghiepVu.XungDot($"Mã lớp {maLop} đã có, hãy đặt tên lớp khác.", "tenLop");

        lop.MaLop = maLop;
        lop.TenLop = dto.TenLop.Trim();
        lop.SiSoToiDa = dto.SiSoToiDa;
        lop.DiemDauVaoTu = dto.DiemDauVaoTu;
        lop.DiemDauVaoDen = dto.DiemDauVaoDen;
        lop.DiemChuan = dto.DiemChuan;
        lop.DiemQuaKscl = dto.DiemQuaKscl;
        lop.NgayKhaiGiang = dto.NgayKhaiGiang;
        lop.DonGia = await TinhDonGia(lop.HinhThuc, dto.DonGia);
        GanLichHoc(lop, dto.LichHoc);
        await KiemTraTrungPhong(lop);
    }

    /// <summary>Báo lỗi nếu phòng đã có lớp khác của cơ sở học cùng giờ. Buổi chưa có phòng thì bỏ qua.</summary>
    private async Task KiemTraTrungPhong(LopHoc lop)
    {
        // Khóa dòng cơ sở để hai lớp được lưu cùng lúc không giữ trùng một phòng.
        await db.CoSo.FromSql($"SELECT * FROM co_so WHERE id = {lop.CoSoId} FOR UPDATE").AsNoTracking().SingleAsync();

        var buoiKhac = await db.LichHoc.AsNoTracking().Include(x => x.LopHoc)
            .Where(x => x.LopHoc.CoSoId == lop.CoSoId && x.LopHocId != lop.Id
                && x.LopHoc.TrangThai == TrangThaiLop.DangMo && x.Phong != null)
            .ToListAsync();
        foreach (var buoi in lop.LichHoc.Where(x => x.Phong != null))
        {
            var trung = buoiKhac.FirstOrDefault(x => x.Phong!.Equals(buoi.Phong, StringComparison.OrdinalIgnoreCase)
                && QuyDinh.TrungLich(buoi, lop.NgayKhaiGiang, null, x, x.LopHoc.NgayKhaiGiang, null));
            if (trung != null)
                throw LoiNghiepVu.XungDot($"Phòng {trung.Phong} đã có lớp {trung.LopHoc.MaLop} vào {QuyDinh.TenThu(trung.Thu)}, " +
                    $"{trung.GioBatDau:HH:mm}-{trung.GioKetThuc:HH:mm}. Hãy chọn giờ hoặc phòng khác.", "lichHoc");
        }
    }

    private async Task<decimal?> TinhDonGia(HinhThucLop hinhThuc, decimal? donGiaNhap)
    {
        switch (hinhThuc)
        {
            case HinhThucLop.HocDuoi:
                return null; // tính theo số học sinh có mặt từng buổi
            case HinhThucLop.TangCuong:
                return 0; // quy chế: tăng cường miễn phí
        }

        var loaiPhi = hinhThuc == HinhThucLop.PhanHoa ? LoaiPhi.PhanHoa : LoaiPhi.ChinhKhoa;
        var homNay = NgayGio.HomNay();
        var giaChung = await db.BangGia.Where(x => x.LoaiPhi == loaiPhi && x.ApDungTu <= homNay)
            .OrderByDescending(x => x.ApDungTu).Select(x => (decimal?)x.DonGia).FirstOrDefaultAsync();
        var donGia = donGiaNhap ?? giaChung ?? throw new LoiNghiepVu("Chưa có bảng giá, hãy nhập đơn giá.", "donGia");
        if (hinhThuc == HinhThucLop.PhanHoa && donGia < giaChung)
            throw new LoiNghiepVu($"Học phí lớp phân hóa tối thiểu {giaChung:N0}đ một buổi.", "donGia");
        return donGia;
    }

    private void GanLichHoc(LopHoc lop, List<LichHocNhapDto> danhSach)
    {
        var lichMoi = danhSach.Select(x => new LichHoc
        {
            Thu = x.Thu,
            GioBatDau = x.GioBatDau,
            GioKetThuc = x.GioKetThuc,
            Phong = string.IsNullOrWhiteSpace(x.Phong) ? null : x.Phong.Trim()
        }).ToList();

        if (lichMoi.Any(x => x.GioKetThuc <= x.GioBatDau))
            throw new LoiNghiepVu("Giờ kết thúc phải sau giờ bắt đầu.", "lichHoc");
        for (var i = 0; i < lichMoi.Count; i++)
            for (var j = i + 1; j < lichMoi.Count; j++)
                if (QuyDinh.TrungLich(lichMoi[i], lop.NgayKhaiGiang, null, lichMoi[j], lop.NgayKhaiGiang, null))
                    throw new LoiNghiepVu("Lịch học có hai buổi trùng giờ nhau.", "lichHoc");

        // Buổi nào không đổi thì giữ lại, chỉ xóa buổi cũ và thêm buổi mới.
        foreach (var cu in lop.LichHoc.ToList())
        {
            var giongNhau = lichMoi.FirstOrDefault(x => x.Thu == cu.Thu && x.GioBatDau == cu.GioBatDau);
            if (giongNhau == null)
            {
                lop.LichHoc.Remove(cu);
                db.LichHoc.Remove(cu);
                continue;
            }
            cu.GioKetThuc = giongNhau.GioKetThuc;
            cu.Phong = giongNhau.Phong;
            lichMoi.Remove(giongNhau);
        }
        lop.LichHoc.AddRange(lichMoi);
    }
}
