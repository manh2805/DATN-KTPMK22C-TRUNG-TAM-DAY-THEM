using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Dành cho dịch vụ tác vụ định kỳ và dịch vụ trợ lý AI, gọi bằng khóa dịch vụ.</summary>
[ApiController]
[Route("api/noi-bo")]
[AllowAnonymous]
[KhoaDichVu]
public class NoiBoController(AppDbContext db, RaSoatService raSoatService, PhieuHocPhiService phieuService, TroLyAiService troLyService) : ControllerBase
{
    /// <summary>Việc hằng ngày: rà soát mọi cơ sở và bỏ khuyến học của phiếu quá hạn.</summary>
    [HttpPost("ra-soat")]
    public async Task<ActionResult<Dictionary<string, KetQuaRaSoatDto>>> RaSoat()
    {
        await phieuService.XetQuaHan(x => true);
        var ketQua = new Dictionary<string, KetQuaRaSoatDto>();
        foreach (var coSo in await db.CoSo.AsNoTracking().OrderBy(x => x.Id).ToListAsync())
            ketQua[coSo.MaCoSo] = await raSoatService.RaSoat(coSo.Id);
        return ketQua;
    }

    /// <summary>Các lớp chưa có nhận xét của tháng.</summary>
    [HttpGet("lop-can-nhan-xet")]
    public async Task<ActionResult<List<LopCanNhanXetDto>>> LayLopCanNhanXet([FromQuery] ThangDto loc) =>
        await troLyService.LayLopCanNhanXet(loc.Thang, loc.Nam);

    /// <summary>Số liệu tháng của lớp, chỉ có mã học sinh.</summary>
    [HttpGet("lop/{lopHocId}/so-lieu")]
    public async Task<ActionResult<SoLieuLopDto>> LaySoLieuLop(int lopHocId, [FromQuery] ThangDto loc) =>
        await troLyService.LaySoLieuLop(lopHocId, loc.Thang, loc.Nam);

    [HttpPost("nhan-xet")]
    public async Task<IActionResult> LuuNhanXet(NhanXetAiNhapDto dto)
    {
        await troLyService.LuuNhanXet(dto);
        return NoContent();
    }
}
