using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Services;

/// <summary>UC1: đăng nhập, đổi mật khẩu.</summary>
public class XacThucService(AppDbContext db, NguoiDungHienTai nguoiDung, IConfiguration cauHinh)
{
    private const int SoGioHieuLuc = 8;

    public async Task<KetQuaDangNhapDto> DangNhap(DangNhapDto dto)
    {
        var tenDangNhap = dto.TenDangNhap.Trim().ToLower();
        var nhanSu = await db.NhanSu.AsNoTracking().FirstOrDefaultAsync(x => x.TenDangNhap == tenDangNhap);

        // Không nói rõ sai tên hay sai mật khẩu, để người lạ không dò được tên đăng nhập.
        if (nhanSu == null || !BCrypt.Net.BCrypt.Verify(dto.MatKhau, nhanSu.MatKhau))
            throw new LoiNghiepVu("Tên đăng nhập hoặc mật khẩu không đúng.", maHttp: StatusCodes.Status401Unauthorized);
        if (nhanSu.TrangThai == TrangThaiTaiKhoan.DaKhoa)
            throw LoiNghiepVu.KhongCoQuyen("Tài khoản đã bị khóa. Hãy liên hệ quản lý trung tâm.");

        var hetHan = DateTime.UtcNow.AddHours(SoGioHieuLuc);
        return new KetQuaDangNhapDto(TaoToken(nhanSu, hetHan), hetHan, await LayNguoiDung(nhanSu.Id));
    }

    public Task<NguoiDungDto> LayThongTinCuaToi() => LayNguoiDung(nguoiDung.Id);

    public async Task DoiMatKhau(DoiMatKhauDto dto)
    {
        var nhanSu = await db.NhanSu.FirstAsync(x => x.Id == nguoiDung.Id);
        if (!BCrypt.Net.BCrypt.Verify(dto.MatKhauCu, nhanSu.MatKhau))
            throw new LoiNghiepVu("Mật khẩu hiện tại không đúng.", "matKhauCu");
        if (dto.MatKhauMoi == dto.MatKhauCu)
            throw new LoiNghiepVu("Mật khẩu mới phải khác mật khẩu hiện tại.", "matKhauMoi");

        nhanSu.MatKhau = BCrypt.Net.BCrypt.HashPassword(dto.MatKhauMoi);
        nhanSu.PhaiDoiMatKhau = false;
        await db.SaveChangesAsync();
    }

    private Task<NguoiDungDto> LayNguoiDung(int id) =>
        db.NhanSu.Where(x => x.Id == id)
            .Select(x => new NguoiDungDto(x.Id, x.HoTen, x.TenDangNhap, x.PhaiDoiMatKhau,
                x.VaiTro.Select(v => new VaiTroCoSoDto(
                    v.VaiTro.MaVaiTro, v.VaiTro.TenVaiTro, v.CoSoId, v.CoSo!.TenCoSo)).ToList()))
            .FirstAsync();

    /// <summary>
    /// Token chỉ ghi người dùng là ai. Vai trò không ghi vào đây mà đọc lại từ CSDL ở mỗi lần gọi
    /// (xem CauHinhXacThuc), nhờ vậy khóa tài khoản hay đổi vai trò có tác dụng ngay.
    /// </summary>
    private string TaoToken(NhanSu nhanSu, DateTime hetHan)
    {
        var token = new JwtSecurityToken(
            claims: [new Claim("sub", nhanSu.Id.ToString()), new Claim("name", nhanSu.HoTen)],
            expires: hetHan,
            signingCredentials: new SigningCredentials(TaoKhoa(cauHinh), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static SymmetricSecurityKey TaoKhoa(IConfiguration cauHinh)
    {
        var khoa = cauHinh["Jwt:Khoa"];
        if (khoa == null || khoa.Length < 32)
            throw new InvalidOperationException("Chưa cấu hình Jwt:Khoa (ít nhất 32 ký tự). Xem README.md.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(khoa));
    }
}
