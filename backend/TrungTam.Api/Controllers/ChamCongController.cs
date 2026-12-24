using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Chấm công. Hệ thống tạo công từ điểm danh, người dạy kiểm tra, quản lý cơ sở sửa và duyệt.</summary>
[ApiController]
[Route("api/cham-cong")]
[Authorize]
public class ChamCongController(ChamCongService service, LuongService luongService) : ControllerBase
{
    /// <summary>Công trong tháng của một cơ sở.</summary>
    [HttpGet]
    [Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo},{MaVaiTro.KeToan}")]
    public async Task<ActionResult<BangCongDto>> LayTheoThang([FromQuery] KyLuongNhapDto ky) =>
        await service.LayTheoThang(ky.CoSoId, ky.Thang, ky.Nam);

    /// <summary>Công của mình ở mọi cơ sở, kèm lương nếu kỳ đã chốt.</summary>
    [HttpGet("cua-toi")]
    [Authorize(Roles = $"{MaVaiTro.GiaoVien},{MaVaiTro.QuanSinh}")]
    public async Task<ActionResult<List<CongCuaToiDto>>> LayCuaToi([FromQuery] ThangDto loc) =>
        await luongService.LayCuaToi(loc.Thang, loc.Nam);

    /// <summary>Báo một buổi công của mình bị sai.</summary>
    [HttpPost("{id}/bao-sai")]
    [Authorize(Roles = $"{MaVaiTro.GiaoVien},{MaVaiTro.QuanSinh}")]
    public async Task<IActionResult> BaoSai(int id, BaoSaiCongDto dto)
    {
        await service.BaoSai(id, dto.NoiDung);
        return NoContent();
    }

    /// <summary>Tính hoặc không tính một buổi công, phải có lý do. Cũng dùng để trả lời lần báo sai.</summary>
    [HttpPut("{id}")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> Sua(int id, ChamCongSuaDto dto)
    {
        await service.Sua(id, dto);
        return NoContent();
    }

    /// <summary>Thêm công cho người dạy thay hoặc quản sinh làm đột xuất.</summary>
    [HttpPost]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> Them(ChamCongThemDto dto)
    {
        await service.Them(dto);
        return NoContent();
    }

    /// <summary>Duyệt công cả tháng, sau đó không sửa công được nữa.</summary>
    [HttpPost("duyet")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> Duyet(KyLuongNhapDto dto)
    {
        await service.Duyet(dto.CoSoId, dto.Thang, dto.Nam);
        return NoContent();
    }

    /// <summary>Trả công đã duyệt về để sửa.</summary>
    [HttpPost("tra-lai")]
    [Authorize(Roles = $"{MaVaiTro.QuanLyCoSo},{MaVaiTro.KeToan}")]
    public async Task<IActionResult> TraLai(MoLaiKyLuongDto dto)
    {
        await service.TraLai(dto);
        return NoContent();
    }
}
