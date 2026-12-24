using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Lương. Quản lý cơ sở đặt mức lương, kế toán điều chỉnh và chốt, quản lý trung tâm xem tổng hợp.</summary>
[ApiController]
[Route("api/luong")]
[Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo},{MaVaiTro.KeToan}")]
public class LuongController(LuongService service) : ControllerBase
{
    /// <summary>Mức lương một buổi của từng người ở từng lớp trong tháng.</summary>
    [HttpGet("muc")]
    public async Task<ActionResult<List<MucLuongDto>>> LayMucLuong([FromQuery] KyLuongNhapDto ky) =>
        await service.LayMucLuong(ky.CoSoId, ky.Thang, ky.Nam);

    [HttpPut("muc")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> LuuMucLuong(List<MucLuongNhapDto> danhSach)
    {
        await service.LuuMucLuong(danhSach);
        return NoContent();
    }

    /// <summary>Bảng lương tháng của một cơ sở.</summary>
    [HttpGet("bang")]
    public async Task<ActionResult<BangLuongThangDto>> LayBangLuong([FromQuery] KyLuongNhapDto ky) =>
        await service.LayBangLuong(ky.CoSoId, ky.Thang, ky.Nam);

    /// <summary>Cộng thêm hoặc trừ lương của một người, phải có lý do.</summary>
    [HttpPut("dieu-chinh")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<IActionResult> DieuChinh(DieuChinhLuongDto dto)
    {
        await service.DieuChinh(dto);
        return NoContent();
    }

    /// <summary>Chốt kỳ lương, sau đó số liệu không đổi nữa.</summary>
    [HttpPost("chot")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<IActionResult> Chot(KyLuongNhapDto dto)
    {
        await service.Chot(dto.CoSoId, dto.Thang, dto.Nam);
        return NoContent();
    }

    /// <summary>Mở lại kỳ lương đã chốt, phải có lý do.</summary>
    [HttpPost("mo-lai")]
    [Authorize(Roles = MaVaiTro.QuanLyTrungTam)]
    public async Task<IActionResult> MoLai(MoLaiKyLuongDto dto)
    {
        await service.MoLai(dto);
        return NoContent();
    }

    /// <summary>Lương của từng người cộng từ mọi cơ sở.</summary>
    [HttpGet("tong-hop")]
    [Authorize(Roles = MaVaiTro.QuanLyTrungTam)]
    public async Task<ActionResult<TongHopLuongDto>> LayTongHop([FromQuery] ThangDto loc) => await service.LayTongHop(loc.Thang, loc.Nam);
}
