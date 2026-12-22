using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC2: quản lý tài khoản của nhân sự.</summary>
public class TaiKhoanService(AppDbContext db, NguoiDungHienTai nguoiDung)
{
    public async Task<TrangKetQua<TaiKhoanDto>> LayDanhSach(string? tuKhoa, int? coSoId, int trang, int soDong)
    {
        var truyVan = db.NhanSu.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var mau = $"%{tuKhoa.Trim()}%";
            truyVan = truyVan.Where(x => EF.Functions.ILike(x.HoTen, mau) || EF.Functions.ILike(x.TenDangNhap, mau));
        }
        if (coSoId != null)
            truyVan = truyVan.Where(x => x.VaiTro.Any(v => v.CoSoId == coSoId));

        var tongSo = await truyVan.CountAsync();
        var duLieu = await ChonDto(truyVan.OrderBy(x => x.HoTen).ThenBy(x => x.Id)
            .Skip((trang - 1) * soDong).Take(soDong)).ToListAsync();
        return new TrangKetQua<TaiKhoanDto>(duLieu, tongSo, trang, soDong);
    }

    public async Task<TaiKhoanDto> LayChiTiet(int id) =>
        await ChonDto(db.NhanSu.AsNoTracking().Where(x => x.Id == id)).FirstOrDefaultAsync()
        ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy tài khoản.");

    public async Task<MatKhauTamDto> Them(TaiKhoanTaoDto dto)
    {
        var tenDangNhap = dto.TenDangNhap.Trim().ToLower();
        if (await db.NhanSu.AnyAsync(x => x.TenDangNhap == tenDangNhap))
            throw LoiNghiepVu.XungDot("Tên đăng nhập đã có, hãy chọn tên khác.", "tenDangNhap");

        var matKhauTam = TaoMatKhauTam();
        var nhanSu = new NhanSu
        {
            HoTen = dto.HoTen.Trim(),
            SoDienThoai = dto.SoDienThoai,
            TenDangNhap = tenDangNhap,
            MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhauTam),
            VaiTro = await TaoVaiTro(dto.VaiTro)
        };
        db.NhanSu.Add(nhanSu);
        await db.SaveChangesAsync();
        return new MatKhauTamDto(nhanSu.Id, tenDangNhap, matKhauTam);
    }

    public async Task Sua(int id, TaiKhoanSuaDto dto)
    {
        var nhanSu = await db.NhanSu.Include(x => x.VaiTro).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy tài khoản.");
        if (id == nguoiDung.Id && dto.VaiTro.All(v => v.MaVaiTro != MaVaiTro.QuanLyTrungTam))
            throw new LoiNghiepVu("Không thể tự bỏ vai trò quản lý trung tâm của mình.", "vaiTro");

        var vaiTroMoi = await TaoVaiTro(dto.VaiTro);
        nhanSu.HoTen = dto.HoTen.Trim();
        nhanSu.SoDienThoai = dto.SoDienThoai;

        // Bỏ các vai trò không còn chọn, thêm các vai trò mới chọn.
        db.NhanSuVaiTro.RemoveRange(nhanSu.VaiTro.Where(cu =>
            !vaiTroMoi.Any(moi => moi.VaiTroId == cu.VaiTroId && moi.CoSoId == cu.CoSoId)));
        nhanSu.VaiTro.AddRange(vaiTroMoi.Where(moi =>
            !nhanSu.VaiTro.Any(cu => cu.VaiTroId == moi.VaiTroId && cu.CoSoId == moi.CoSoId)));
        await db.SaveChangesAsync();
    }

    public async Task DoiTrangThai(int id, TrangThaiTaiKhoan trangThai)
    {
        if (id == nguoiDung.Id)
            throw new LoiNghiepVu("Không thể tự khóa tài khoản của mình.");
        var nhanSu = await db.NhanSu.FindAsync(id) ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy tài khoản.");
        nhanSu.TrangThai = trangThai;
        await db.SaveChangesAsync();
    }

    public async Task<MatKhauTamDto> DatLaiMatKhau(int id)
    {
        var nhanSu = await db.NhanSu.FindAsync(id) ?? throw LoiNghiepVu.KhongTimThay("Không tìm thấy tài khoản.");
        var matKhauTam = TaoMatKhauTam();
        nhanSu.MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhauTam);
        nhanSu.PhaiDoiMatKhau = true;
        await db.SaveChangesAsync();
        return new MatKhauTamDto(nhanSu.Id, nhanSu.TenDangNhap, matKhauTam);
    }

    private static IQueryable<TaiKhoanDto> ChonDto(IQueryable<NhanSu> truyVan) =>
        truyVan.Select(x => new TaiKhoanDto(x.Id, x.HoTen, x.SoDienThoai, x.TenDangNhap, x.TrangThai, x.PhaiDoiMatKhau,
            x.VaiTro.Select(v => new VaiTroCoSoDto(
                v.VaiTro.MaVaiTro, v.VaiTro.TenVaiTro, v.CoSoId, v.CoSo!.TenCoSo)).ToList()));

    /// <summary>Kiểm tra vai trò, cơ sở người dùng chọn rồi đổi thành các dòng của bảng nhan_su_vai_tro.</summary>
    private async Task<List<NhanSuVaiTro>> TaoVaiTro(List<GanVaiTroDto> danhSach)
    {
        var vaiTro = await db.VaiTro.ToDictionaryAsync(x => x.MaVaiTro, x => x.Id);
        var coSo = await db.CoSo.Select(x => x.Id).ToListAsync();
        var ketQua = new List<NhanSuVaiTro>();

        foreach (var dong in danhSach.DistinctBy(x => (x.MaVaiTro, x.CoSoId)))
        {
            if (!vaiTro.TryGetValue(dong.MaVaiTro, out var vaiTroId))
                throw new LoiNghiepVu($"Không có vai trò {dong.MaVaiTro}.", "vaiTro");

            var laQuanLyTrungTam = dong.MaVaiTro == MaVaiTro.QuanLyTrungTam;
            if (laQuanLyTrungTam && dong.CoSoId != null)
                throw new LoiNghiepVu("Quản lý trung tâm xem mọi cơ sở nên không chọn cơ sở.", "vaiTro");
            if (!laQuanLyTrungTam && (dong.CoSoId == null || !coSo.Contains(dong.CoSoId.Value)))
                throw new LoiNghiepVu("Hãy chọn cơ sở cho từng vai trò.", "vaiTro");

            ketQua.Add(new NhanSuVaiTro { VaiTroId = vaiTroId, CoSoId = dong.CoSoId });
        }
        return ketQua;
    }

    private static string TaoMatKhauTam() =>
        // Bỏ các ký tự dễ nhìn nhầm như 0 và O, 1 và l.
        RandomNumberGenerator.GetString("ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789", 10);
}
