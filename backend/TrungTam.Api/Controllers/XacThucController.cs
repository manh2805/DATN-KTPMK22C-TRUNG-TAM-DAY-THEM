using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

[ApiController]
[Route("api/xac-thuc")]
[Authorize]
public class XacThucController(XacThucService service) : ControllerBase
{
    /// <summary>Đăng nhập, trả về token dùng cho các lần gọi sau.</summary>
    [HttpPost("dang-nhap")]
    [AllowAnonymous]
    public async Task<ActionResult<KetQuaDangNhapDto>> DangNhap(DangNhapDto dto) => await service.DangNhap(dto);

    /// <summary>Thông tin và vai trò của người đang đăng nhập.</summary>
    [HttpGet("toi")]
    public async Task<ActionResult<NguoiDungDto>> Toi() => await service.LayThongTinCuaToi();

    [HttpPut("mat-khau")]
    public async Task<IActionResult> DoiMatKhau(DoiMatKhauDto dto)
    {
        await service.DoiMatKhau(dto);
        return NoContent();
    }
}
