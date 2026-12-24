using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>
/// Lịch sử hỏi đáp với trợ lý AI. Giao diện gửi câu hỏi cho dịch vụ trợ lý AI,
/// dịch vụ đó đọc dữ liệu qua API này bằng token của người hỏi rồi lưu câu trả lời vào đây.
/// </summary>
[ApiController]
[Route("api/hoi-dap-ai")]
[Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo}")]
public class TroLyAiController(TroLyAiService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<TrangKetQua<HoiDapAiDto>>> LayLichSu([FromQuery] PhanTrang phanTrang) =>
        await service.LayLichSu(phanTrang.Trang, phanTrang.SoDong);

    [HttpPost]
    public async Task<ActionResult<int>> Luu(HoiDapAiNhapDto dto) => await service.LuuHoiDap(dto);
}
