using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Khảo sát chất lượng theo chương.</summary>
[ApiController]
[Route("api")]
[Authorize(Roles = MaVaiTro.XemHocTap)]
public class KsclController(KsclService service) : ControllerBase
{
    /// <summary>Danh mục chương, lọc theo môn và khối.</summary>
    [HttpGet("chuong")]
    public async Task<ActionResult<List<ChuongDto>>> LayChuong(int? monHocId, short? khoi) => await service.LayChuong(monHocId, khoi);

    [HttpPost("chuong")]
    [Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo}")]
    public async Task<ActionResult<ChuongDto>> ThemChuong(ChuongNhapDto dto) => await service.LuuChuong(null, dto);

    [HttpPut("chuong/{id}")]
    [Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo}")]
    public async Task<ActionResult<ChuongDto>> SuaChuong(int id, ChuongNhapDto dto) => await service.LuuChuong(id, dto);

    /// <summary>Các chương của lớp, các lần thi và số em đạt, chưa đạt.</summary>
    [HttpGet("lop-hoc/{lopHocId}/kscl")]
    public async Task<ActionResult<List<KsclChuongDto>>> LayTheoLop(int lopHocId) => await service.LayTheoLop(lopHocId);

    /// <summary>Xếp lịch lần thi tiếp theo của một chương.</summary>
    [HttpPost("lop-hoc/{lopHocId}/kscl")]
    public async Task<ActionResult<BangKsclDto>> ThemLanThi(int lopHocId, LanThiNhapDto dto) =>
        await service.LayDiem(await service.ThemLanThi(lopHocId, dto));

    /// <summary>Danh sách thi và điểm. Từ lần thứ 4 chỉ còn những em chưa đạt lần nào.</summary>
    [HttpGet("kscl/{id}")]
    public async Task<ActionResult<BangKsclDto>> LayDiem(int id) => await service.LayDiem(id);

    [HttpPut("kscl/{id}/diem")]
    public async Task<ActionResult<BangKsclDto>> LuuDiem(int id, List<DiemKsclNhapDto> danhSach)
    {
        await service.LuuDiem(id, danhSach);
        return await service.LayDiem(id);
    }

    /// <summary>Xóa lần thi xếp nhầm, khi chưa có điểm.</summary>
    [HttpDelete("kscl/{id}")]
    public async Task<IActionResult> XoaLanThi(int id)
    {
        await service.XoaLanThi(id);
        return NoContent();
    }
}
