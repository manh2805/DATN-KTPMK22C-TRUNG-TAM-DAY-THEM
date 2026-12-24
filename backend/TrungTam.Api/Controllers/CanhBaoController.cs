using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Cảnh báo nhập thiếu dữ liệu.</summary>
[ApiController]
[Route("api/canh-bao")]
[Authorize(Roles = MaVaiTro.XemHocTap)]
public class CanhBaoController(RaSoatService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<TrangKetQua<CanhBaoDto>>> LayDanhSach(int? coSoId, LoaiCanhBao? loai, [FromQuery] PhanTrang phanTrang,
        TrangThaiCanhBao trangThai = TrangThaiCanhBao.ChuaXuLy) =>
        await service.LayDanhSach(coSoId, loai, trangThai, phanTrang.Trang, phanTrang.SoDong);

    /// <summary>Rà soát ngay, không chờ đến giờ hẹn. soConLai = 0 là đã nhập đủ.</summary>
    [HttpPost("ra-soat")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<ActionResult<KetQuaRaSoatDto>> RaSoat(CoSoDto dto) => await service.RaSoatNgay(dto.CoSoId);

    /// <summary>Đánh dấu đã xem xét em nghỉ quá nửa số buổi.</summary>
    [HttpPost("{id}/da-xu-ly")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> DaXuLy(int id)
    {
        await service.DanhDauDaXuLy(id);
        return NoContent();
    }
}
