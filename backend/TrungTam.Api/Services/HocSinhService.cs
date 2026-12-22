using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC3: hồ sơ học sinh, đặt cọc, đổi trạng thái.</summary>
public class HocSinhService(AppDbContext db, NguoiDungHienTai nguoiDung)
{
    /// <summary>Hai vai trò được lập và sửa hồ sơ ở cơ sở của mình.</summary>
    private static readonly string[] VaiTroDuocSua = [MaVaiTro.QuanLyCoSo, MaVaiTro.QuanSinh];

    public async Task<TrangKetQua<HocSinhDongDto>> LayDanhSach(
        string? tuKhoa, int? coSoId, short? khoi, TrangThaiHocSinh? trangThai, int trang, int soDong)
    {
        var truyVan = LocTheoQuyen(db.HocSinh.AsNoTracking());
        if (coSoId != null) truyVan = truyVan.Where(x => x.CoSoId == coSoId);
        if (khoi != null) truyVan = truyVan.Where(x => x.Khoi == khoi);
        if (trangThai != null) truyVan = truyVan.Where(x => x.TrangThai == trangThai);
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var mau = $"%{tuKhoa.Trim()}%";
            truyVan = truyVan.Where(x => EF.Functions.ILike(x.HoTen, mau) || EF.Functions.ILike(x.MaHs, mau)
                || x.PhuHuynh.Any(p => EF.Functions.ILike(p.PhuHuynh.SoDienThoai, mau)));
        }

        var tongSo = await truyVan.CountAsync();
        var duLieu = await truyVan.OrderByDescending(x => x.Id)
            .Skip((trang - 1) * soDong).Take(soDong)
            .Select(x => new HocSinhDongDto(x.Id, x.MaHs, x.HoTen, x.Khoi, x.Truong, x.CoSoId, x.CoSo.TenCoSo,
                x.TrangThai, x.DatCoc.Any(d => d.NgayTra == null),
                x.DangKyHoc.Where(d => d.TrangThai == TrangThaiDangKy.DangKy)
                    .OrderBy(d => d.MonHocId).Select(d => d.MonHoc.TenMon).ToList()))
            .ToListAsync();
        return new TrangKetQua<HocSinhDongDto>(duLieu, tongSo, trang, soDong);
    }

    public async Task<HocSinhChiTietDto> LayChiTiet(int id) =>
        await LocTheoQuyen(db.HocSinh.AsNoTracking()).Where(x => x.Id == id)
            .Select(x => new HocSinhChiTietDto(x.Id, x.MaHs, x.HoTen, x.Khoi, x.Truong, x.DiaChi,
                x.CoSoId, x.CoSo.TenCoSo, x.NgayDangKy, x.TrangThai, x.GhiChu,
                x.PhuHuynh.OrderBy(p => p.PhuHuynhId)
                    .Select(p => new PhuHuynhDto(p.PhuHuynhId, p.PhuHuynh.HoTen, p.PhuHuynh.SoDienThoai, p.QuanHe)).ToList(),
                x.DangKyHoc.OrderBy(d => d.MonHocId)
                    .Select(d => new DangKyHocDto(d.Id, d.MonHocId, d.MonHoc.TenMon, d.NgayDangKy, d.DiemDauVao, d.TrangThai,
                        d.XepLop.OrderBy(l => l.Id).Select(l => new LopDangHocDto(l.Id, l.LopHocId, l.LopHoc.TenLop,
                            l.LopHoc.HinhThuc, l.Loai, l.NgayBatDau, l.NgayKetThuc)).ToList())).ToList(),
                x.DatCoc.OrderBy(d => d.Id).Select(d => new DatCocDto(d.Id, d.SoTien, d.NgayNop, d.HinhThuc,
                    d.NguoiThu.HoTen, d.NgayTra, d.SoTienTra)).ToList(),
                x.LichSuTrangThai.OrderBy(l => l.Id).Select(l => new LichSuTrangThaiDto(l.TrangThai,
                    l.CoSo.TenCoSo, l.NgayApDung, l.LyDo, l.NguoiCapNhat.HoTen)).ToList()))
            .AsSplitQuery()
            .FirstOrDefaultAsync()
        ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy học sinh.");

    public async Task<int> Them(HocSinhTaoDto dto)
    {
        nguoiDung.KiemTraQuyen(dto.CoSoId, VaiTroDuocSua);
        var monHocIds = await KiemTraMonDangKy(dto.MonHocIds, dto.HocPhanHoa);
        if (!dto.XacNhanTrung) await KiemTraTrungHoSo(dto);

        var homNay = NgayGio.HomNay();
        var ngayDangKy = dto.NgayDangKy ?? homNay;
        if (ngayDangKy > homNay)
            throw new LoiNghiepVu("Ngày đăng ký không được sau hôm nay.", "ngayDangKy");

        var hocSinh = new HocSinh { CoSoId = dto.CoSoId, NgayDangKy = ngayDangKy };
        GanThongTin(hocSinh, dto);
        await GanPhuHuynh(hocSinh, dto.PhuHuynh);
        hocSinh.DangKyHoc = monHocIds.Select(m => new DangKyHoc { MonHocId = m, NgayDangKy = ngayDangKy }).ToList();
        if (dto.DatCoc != null) hocSinh.DatCoc.Add(TaoDatCoc(dto.DatCoc));
        GhiLichSu(hocSinh, TrangThaiHocSinh.ChoXepLop, ngayDangKy, "Lập hồ sơ");

        db.HocSinh.Add(hocSinh);
        await db.SaveChangesAsync();
        return hocSinh.Id;
    }

    public async Task Sua(int id, HocSinhSuaDto dto)
    {
        var hocSinh = await LayDeSua(id);
        GanThongTin(hocSinh, dto);
        await GanPhuHuynh(hocSinh, dto.PhuHuynh);
        await db.SaveChangesAsync();
    }

    public async Task ThemDatCoc(int id, DatCocNhapDto dto)
    {
        var hocSinh = await LayDeSua(id);
        if (hocSinh.TrangThai == TrangThaiHocSinh.NghiHan)
            throw new LoiNghiepVu("Học sinh đã nghỉ hẳn nên không nhận đặt cọc.");
        if (hocSinh.DatCoc.Any(x => x.NgayTra == null))
            throw LoiNghiepVu.XungDot("Học sinh đã đặt cọc rồi.");
        hocSinh.DatCoc.Add(TaoDatCoc(dto));
        await db.SaveChangesAsync();
    }

    public async Task ThemMon(int id, int monHocId)
    {
        var hocSinh = await LayDeSua(id);
        if (hocSinh.TrangThai == TrangThaiHocSinh.NghiHan)
            throw new LoiNghiepVu("Học sinh đã nghỉ hẳn. Hãy đổi trạng thái sang Chờ xếp lớp trước.");
        if (!await db.MonHoc.AnyAsync(x => x.Id == monHocId))
            throw new LoiNghiepVu("Môn học không tồn tại.", "monHocId");

        var dangKy = hocSinh.DangKyHoc.FirstOrDefault(x => x.MonHocId == monHocId);
        if (dangKy == null)
            hocSinh.DangKyHoc.Add(new DangKyHoc { MonHocId = monHocId, NgayDangKy = NgayGio.HomNay() });
        else if (dangKy.TrangThai == TrangThaiDangKy.DaDung)
            dangKy.TrangThai = TrangThaiDangKy.DangKy; // học lại môn đã dừng, giữ điểm đầu vào cũ
        else
            throw LoiNghiepVu.XungDot("Học sinh đã đăng ký môn này.", "monHocId");
        await db.SaveChangesAsync();
    }

    public async Task DungMon(int id, int monHocId, DateOnly ngay)
    {
        KiemTraNgayKhongSauHomNay(ngay, "ngay");
        var hocSinh = await LayDeSua(id);
        var dangKy = hocSinh.DangKyHoc
            .FirstOrDefault(x => x.MonHocId == monHocId && x.TrangThai == TrangThaiDangKy.DangKy)
            ?? throw LoiNghiepVu.KhongTimThay("Học sinh không đăng ký môn này.");

        dangKy.TrangThai = TrangThaiDangKy.DaDung;
        KetThucLop([dangKy], ngay);
        ChuyenVeChoXepLopNeuHetLop(hocSinh, ngay, "Dừng môn, không còn lớp đang học");
        await db.SaveChangesAsync();
    }

    public async Task<KetQuaDoiTrangThaiDto> DoiTrangThai(int id, DoiTrangThaiDto dto)
    {
        KiemTraNgayKhongSauHomNay(dto.NgayApDung, "ngayApDung");
        var hocSinh = await LayDeSua(id);
        if (dto.TrangThai == hocSinh.TrangThai && dto.TrangThai != TrangThaiHocSinh.ChuyenCoSo)
            throw new LoiNghiepVu("Học sinh đang ở trạng thái này rồi.", "trangThai");

        decimal? tienCocTraLai = null;
        switch (dto.TrangThai)
        {
            case TrangThaiHocSinh.TamNghi:
                // Tạm nghỉ vẫn giữ chỗ trong lớp.
                if (hocSinh.TrangThai == TrangThaiHocSinh.NghiHan)
                    throw new LoiNghiepVu("Học sinh đã nghỉ hẳn.", "trangThai");
                break;

            case TrangThaiHocSinh.NghiHan:
                KetThucLop(hocSinh.DangKyHoc, dto.NgayApDung);
                hocSinh.DangKyHoc.ForEach(x => x.TrangThai = TrangThaiDangKy.DaDung);
                tienCocTraLai = TraCoc(hocSinh, dto.NgayApDung);
                break;

            case TrangThaiHocSinh.ChuyenCoSo:
                if (hocSinh.TrangThai == TrangThaiHocSinh.NghiHan)
                    throw new LoiNghiepVu("Học sinh đã nghỉ hẳn.", "trangThai");
                if (dto.CoSoMoiId == null || dto.CoSoMoiId == hocSinh.CoSoId
                    || !await db.CoSo.AnyAsync(x => x.Id == dto.CoSoMoiId))
                    throw new LoiNghiepVu("Hãy chọn cơ sở mới, khác cơ sở hiện tại.", "coSoMoiId");
                KetThucLop(hocSinh.DangKyHoc, dto.NgayApDung);
                hocSinh.CoSoId = dto.CoSoMoiId.Value;
                break;

            case TrangThaiHocSinh.DangHoc:
                if (!hocSinh.DangKyHoc.Any(DangCoLop))
                    throw new LoiNghiepVu("Học sinh chưa có lớp. Hãy phân lớp để chuyển sang Đang học.", "trangThai");
                break;

            case TrangThaiHocSinh.ChoXepLop:
                // Dùng khi học sinh đã nghỉ quay lại học. Còn lớp thì chọn Đang học.
                if (hocSinh.DangKyHoc.Any(DangCoLop))
                    throw new LoiNghiepVu("Học sinh đang có lớp nên không thể chuyển về Chờ xếp lớp.", "trangThai");
                break;
        }

        GhiLichSu(hocSinh, dto.TrangThai, dto.NgayApDung, dto.LyDo.Trim());
        await db.SaveChangesAsync();
        return new KetQuaDoiTrangThaiDto(hocSinh.TrangThai, tienCocTraLai);
    }

    /// <summary>Đổi trạng thái hiện tại và ghi thêm một dòng lịch sử.</summary>
    public void GhiLichSu(HocSinh hocSinh, TrangThaiHocSinh trangThai, DateOnly ngay, string lyDo)
    {
        hocSinh.TrangThai = trangThai;
        hocSinh.LichSuTrangThai.Add(new LichSuTrangThai
        {
            TrangThai = trangThai,
            CoSoId = hocSinh.CoSoId,
            NgayApDung = ngay,
            LyDo = lyDo,
            NguoiCapNhatId = nguoiDung.Id
        });
    }

    /// <summary>Học sinh đang học mà không còn lớp nào thì quay về chờ xếp lớp.</summary>
    public void ChuyenVeChoXepLopNeuHetLop(HocSinh hocSinh, DateOnly ngay, string lyDo)
    {
        if (hocSinh.TrangThai == TrangThaiHocSinh.DangHoc && !hocSinh.DangKyHoc.Any(DangCoLop))
            GhiLichSu(hocSinh, TrangThaiHocSinh.ChoXepLop, ngay, lyDo);
    }

    private static bool DangCoLop(DangKyHoc dangKy) =>
        dangKy.XepLop.Any(x => x.NgayKetThuc == null && x.Loai == LoaiXepLop.HocChinh);

    /// <summary>Kết thúc các lớp đang học của những môn này.</summary>
    private void KetThucLop(IEnumerable<DangKyHoc> dangKyHoc, DateOnly ngay)
    {
        foreach (var xepLop in dangKyHoc.SelectMany(x => x.XepLop).Where(x => x.NgayKetThuc == null).ToList())
            KetThucXepLop(xepLop, ngay);
    }

    /// <summary>Ghi ngày kết thúc cho một lần xếp lớp.</summary>
    public void KetThucXepLop(XepLop xepLop, DateOnly ngay)
    {
        KiemTraNgayKhongSauHomNay(ngay, "ngay");
        if (xepLop.NgayBatDau > NgayGio.HomNay())
        {
            // Chưa đến ngày vào lớp nên bỏ hẳn dòng xếp lớp.
            xepLop.DangKyHoc.XepLop.Remove(xepLop);
            db.XepLop.Remove(xepLop);
        }
        else if (xepLop.NgayBatDau > ngay)
            throw new LoiNghiepVu($"Học sinh vào lớp ngày {xepLop.NgayBatDau:dd/MM/yyyy}, hãy chọn ngày từ hôm đó trở đi.", "ngay");
        else
            xepLop.NgayKetThuc = ngay;
    }

    /// <summary>
    /// Trả lại tiền cọc khi nghỉ hẳn. Hiện trả đủ số đã cọc;
    /// khi làm xong phân hệ học phí thì trừ thêm số học phí còn nợ ở đây.
    /// </summary>
    private static decimal? TraCoc(HocSinh hocSinh, DateOnly ngay)
    {
        var datCoc = hocSinh.DatCoc.FirstOrDefault(x => x.NgayTra == null);
        if (datCoc == null) return null;
        datCoc.NgayTra = ngay;
        datCoc.SoTienTra = datCoc.SoTien;
        return datCoc.SoTienTra;
    }

    private IQueryable<HocSinh> LocTheoQuyen(IQueryable<HocSinh> truyVan)
    {
        if (nguoiDung.LaQuanLyTrungTam) return truyVan;
        var coSo = nguoiDung.CacCoSo(VaiTroDuocSua);
        return truyVan.Where(x => coSo.Contains(x.CoSoId));
    }

    private async Task<HocSinh> LayDeSua(int id)
    {
        var hocSinh = await db.HocSinh
            .Include(x => x.PhuHuynh).ThenInclude(x => x.PhuHuynh)
            .Include(x => x.DangKyHoc).ThenInclude(x => x.XepLop)
            .Include(x => x.DatCoc)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy học sinh.");
        nguoiDung.KiemTraQuyen(hocSinh.CoSoId, VaiTroDuocSua);
        return hocSinh;
    }

    private static void GanThongTin(HocSinh hocSinh, HocSinhSuaDto dto)
    {
        hocSinh.HoTen = dto.HoTen.Trim();
        hocSinh.Truong = dto.Truong?.Trim();
        hocSinh.Khoi = dto.Khoi;
        hocSinh.DiaChi = dto.DiaChi?.Trim();
        hocSinh.GhiChu = dto.GhiChu?.Trim();
    }

    /// <summary>
    /// Cập nhật danh sách phụ huynh của học sinh. Phụ huynh đã có trong hệ thống (trùng tên và số điện thoại)
    /// thì dùng lại, để anh chị em cùng trỏ về một người.
    /// </summary>
    private async Task GanPhuHuynh(HocSinh hocSinh, List<PhuHuynhNhapDto> danhSach)
    {
        if (danhSach.DistinctBy(x => (x.HoTen.Trim().ToLower(), x.SoDienThoai)).Count() < danhSach.Count)
            throw new LoiNghiepVu("Một phụ huynh bị nhập hai lần.", "phuHuynh");

        var dongCu = hocSinh.PhuHuynh.ToList();
        var dongGiuLai = new List<HocSinhPhuHuynh>();
        foreach (var dto in danhSach)
        {
            var hoTen = dto.HoTen.Trim();
            var dong = dto.Id != null
                ? dongCu.FirstOrDefault(x => x.PhuHuynhId == dto.Id)
                    ?? throw new LoiNghiepVu("Phụ huynh không thuộc hồ sơ này.", "phuHuynh")
                : dongCu.FirstOrDefault(x => x.PhuHuynh.SoDienThoai == dto.SoDienThoai
                    && x.PhuHuynh.HoTen.Equals(hoTen, StringComparison.CurrentCultureIgnoreCase));
            if (dong != null)
            {
                dong.QuanHe = dto.QuanHe;
                dong.PhuHuynh.HoTen = hoTen;
                dong.PhuHuynh.SoDienThoai = dto.SoDienThoai;
                dongGiuLai.Add(dong);
                continue;
            }
            var phuHuynh = await db.PhuHuynh.FirstOrDefaultAsync(x =>
                    x.SoDienThoai == dto.SoDienThoai && x.HoTen.ToLower() == hoTen.ToLower())
                ?? new PhuHuynh { HoTen = hoTen, SoDienThoai = dto.SoDienThoai };
            hocSinh.PhuHuynh.Add(new HocSinhPhuHuynh { PhuHuynh = phuHuynh, QuanHe = dto.QuanHe });
        }
        db.HocSinhPhuHuynh.RemoveRange(dongCu.Except(dongGiuLai));
    }

    private DatCoc TaoDatCoc(DatCocNhapDto dto)
    {
        KiemTraNgayKhongSauHomNay(dto.NgayNop, "ngayNop");
        return new DatCoc
        {
            SoTien = dto.SoTien,
            NgayNop = dto.NgayNop,
            HinhThuc = dto.HinhThuc,
            NguoiThuId = nguoiDung.Id
        };
    }

    /// <summary>Quy chế: đăng ký từ 2 môn, bắt buộc có Toán; riêng lớp phân hóa được học 1 môn.</summary>
    private async Task<List<int>> KiemTraMonDangKy(List<int> monHocIds, bool hocPhanHoa)
    {
        var monHoc = await db.MonHoc.Where(x => monHocIds.Contains(x.Id)).ToListAsync();
        if (monHoc.Count < monHocIds.Distinct().Count())
            throw new LoiNghiepVu("Có môn học không tồn tại.", "monHocIds");
        if (!hocPhanHoa && (monHoc.Count < 2 || monHoc.All(x => x.MaMon != MaMonHoc.Toan)))
            throw new LoiNghiepVu("Phải đăng ký từ 2 môn trở lên và có môn Toán, trừ học sinh lớp phân hóa.", "monHocIds");
        return monHoc.Select(x => x.Id).ToList();
    }

    /// <summary>Cảnh báo khi đã có học sinh trùng họ tên và số điện thoại phụ huynh.</summary>
    private async Task KiemTraTrungHoSo(HocSinhTaoDto dto)
    {
        var hoTen = dto.HoTen.Trim().ToLower();
        var soDienThoai = dto.PhuHuynh.Select(x => x.SoDienThoai).ToList();
        var maTrung = await db.HocSinh
            .Where(x => x.HoTen.ToLower() == hoTen && x.PhuHuynh.Any(p => soDienThoai.Contains(p.PhuHuynh.SoDienThoai)))
            .Select(x => x.MaHs).FirstOrDefaultAsync();
        if (maTrung != null)
            throw LoiNghiepVu.XungDot($"Học sinh này có thể đã có hồ sơ, mã {maTrung}. Kiểm tra lại trước khi lưu.", "xacNhanTrung");
    }

    private static void KiemTraNgayKhongSauHomNay(DateOnly ngay, string truong)
    {
        if (ngay > NgayGio.HomNay())
            throw new LoiNghiepVu("Ngày không được sau hôm nay.", truong);
        if (ngay.Year < 2020)
            throw new LoiNghiepVu("Chưa nhập ngày hoặc ngày không hợp lệ.", truong);
    }
}
