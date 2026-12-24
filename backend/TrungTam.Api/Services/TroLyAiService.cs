using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC14: lưu câu hỏi, câu trả lời; cấp số liệu không có họ tên để dịch vụ AI viết nhận xét tháng.</summary>
public class TroLyAiService(AppDbContext db, NguoiDungHienTai nguoiDung, BaoCaoService baoCaoService)
{
    /// <summary>Mỗi người chỉ xem lại câu hỏi của chính mình.</summary>
    public async Task<TrangKetQua<HoiDapAiDto>> LayLichSu(int trang, int soDong)
    {
        var nhanSuId = nguoiDung.Id;
        var truyVan = db.HoiDapAi.AsNoTracking().Where(x => x.NhanSuId == nhanSuId);
        var duLieu = await truyVan.OrderByDescending(x => x.Id).Skip((trang - 1) * soDong).Take(soDong)
            .Select(x => new HoiDapAiDto(x.Id, x.CauHoi, x.CauTraLoi, x.ThoiGian)).ToListAsync();
        return new TrangKetQua<HoiDapAiDto>(duLieu, await truyVan.CountAsync(), trang, soDong);
    }

    public async Task<int> LuuHoiDap(HoiDapAiNhapDto dto)
    {
        var dong = new HoiDapAi
        {
            NhanSuId = nguoiDung.Id, CauHoi = dto.CauHoi.Trim(), CauTraLoi = dto.CauTraLoi, ThoiGian = DateTime.UtcNow
        };
        db.HoiDapAi.Add(dong);
        await db.SaveChangesAsync();
        return dong.Id;
    }

    /// <summary>Các lớp có dữ liệu trong tháng mà chưa có nhận xét.</summary>
    public async Task<List<LopCanNhanXetDto>> LayLopCanNhanXet(short thang, short nam)
    {
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        return await db.LopHoc.AsNoTracking()
            .Where(x => (x.HinhThuc == HinhThucLop.ChinhKhoa || x.HinhThuc == HinhThucLop.PhanHoa)
                && db.KetQuaBuoiHoc.Any(k => k.DiemDanh.BuoiHoc.LopHocId == x.Id && k.DiemKiemTra != null
                    && k.DiemDanh.BuoiHoc.Ngay >= dau && k.DiemDanh.BuoiHoc.Ngay <= cuoi)
                && !db.NhanXetAi.Any(n => n.LopHocId == x.Id && n.Thang == thang && n.Nam == nam))
            .OrderBy(x => x.Id).Select(x => new LopCanNhanXetDto(x.Id, x.TenLop, x.MonHoc.TenMon)).ToListAsync();
    }

    /// <summary>Số liệu tháng của lớp để gửi cho mô hình AI. Chỉ có mã học sinh, không có họ tên, số điện thoại, địa chỉ.</summary>
    public async Task<SoLieuLopDto> LaySoLieuLop(int lopHocId, short thang, short nam)
    {
        var lop = await db.LopHoc.AsNoTracking().Include(x => x.MonHoc).FirstOrDefaultAsync(x => x.Id == lopHocId)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy lớp.");
        var dau = NgayGio.DauThang(nam, thang);
        var cuoi = NgayGio.CuoiThang(nam, thang);
        var soBuoi = await db.BuoiHoc.CountAsync(x => x.LopHocId == lopHocId && x.Ngay >= dau && x.Ngay <= cuoi && x.TrangThai == TrangThaiBuoi.DaHoc);
        var motLop = db.LopHoc.AsNoTracking().Where(x => x.Id == lopHocId);
        var truoc = dau.AddMonths(-1);
        var diemThangTruoc = (await baoCaoService.TinhKetQuaThang(motLop, (short)truoc.Month, (short)truoc.Year))
            .ToDictionary(x => x.HocSinhId, x => x.DiemTrungBinh);
        var hocSinh = (await baoCaoService.TinhKetQuaThang(motLop, thang, nam)).Select(x => new SoLieuHocSinhDto(x.MaHs, x.DiemTrungBinh,
            diemThangTruoc.GetValueOrDefault(x.HocSinhId), x.SoBuoi, x.SoBuoiNghi, x.SoLoi, x.SoLoiDacBiet, x.LyDo)).ToList();
        var chung = await baoCaoService.TinhChungMotLop(motLop, thang, nam);
        var chungThangTruoc = await baoCaoService.TinhChungMotLop(motLop, (short)truoc.Month, (short)truoc.Year);
        return new SoLieuLopDto(lop.Id, lop.TenLop, lop.MonHoc.TenMon, lop.Khoi, lop.DiemChuan, thang, nam, soBuoi,
            chung.Diem, chungThangTruoc.Diem, chung.TyLeDiHoc, hocSinh);
    }

    /// <summary>Lưu nhận xét của một lớp trong tháng, thay cho nhận xét cũ nếu có.</summary>
    public async Task LuuNhanXet(NhanXetAiNhapDto dto)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM lop_hoc WHERE id = {dto.LopHocId} FOR UPDATE");
        var maHs = dto.HocSinh.Select(x => x.MaHs).ToList();
        // Mô hình AI có thể viết sai mã, nên chỉ nhận mã của học sinh thật sự học lớp này.
        var hocSinh = await db.HocSinh.Where(x => maHs.Contains(x.MaHs) && x.DangKyHoc.Any(d => d.XepLop.Any(l => l.LopHocId == dto.LopHocId)))
            .ToDictionaryAsync(x => x.MaHs, x => x.Id);

        await db.NhanXetAi.Where(x => x.LopHocId == dto.LopHocId && x.Thang == dto.Thang && x.Nam == dto.Nam).ExecuteDeleteAsync();
        NhanXetAi Tao(int? hocSinhId, string noiDung, bool canChuY) => new()
        {
            LopHocId = dto.LopHocId, HocSinhId = hocSinhId, Thang = dto.Thang, Nam = dto.Nam,
            NoiDung = noiDung.Trim(), CanChuY = canChuY, ThoiGian = DateTime.UtcNow
        };
        db.NhanXetAi.Add(Tao(null, dto.NoiDung, false));
        db.NhanXetAi.AddRange(dto.HocSinh.Where(x => hocSinh.ContainsKey(x.MaHs)).DistinctBy(x => x.MaHs)
            .Select(x => Tao(hocSinh[x.MaHs], x.NoiDung, x.CanChuY)));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
    }
}
