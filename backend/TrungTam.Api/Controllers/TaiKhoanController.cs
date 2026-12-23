using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

[ApiController]
[Route("api/tai-khoan")]
[Authorize(Roles = MaVaiTro.QuanLyTrungTam)]
public class TaiKhoanController(TaiKhoanService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<TrangKetQua<TaiKhoanDto>>> LayDanhSach(
        string? tuKhoa, int? coSoId, [FromQuery] PhanTrang phanTrang) =>
        await service.LayDanhSach(tuKhoa, coSoId, phanTrang.Trang, phanTrang.SoDong);

    [HttpGet("{id}")]
    public async Task<ActionResult<TaiKhoanDto>> LayChiTiet(int id) => await service.LayChiTiet(id);

    /// <summary>Thêm tài khoản, trả về mật khẩu tạm.</summary>
    [HttpPost]
    public async Task<ActionResult<MatKhauTamDto>> Them(TaiKhoanTaoDto dto)
    {
        var ketQua = await service.Them(dto);
        return CreatedAtAction(nameof(LayChiTiet), new { id = ketQua.Id }, ketQua);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Sua(int id, TaiKhoanSuaDto dto)
    {
        await service.Sua(id, dto);
        return NoContent();
    }

    [HttpPost("{id}/khoa")]
    public async Task<IActionResult> Khoa(int id)
    {
        await service.DoiTrangThai(id, TrangThaiTaiKhoan.DaKhoa);
        return NoContent();
    }

    [HttpPost("{id}/mo-khoa")]
    public async Task<IActionResult> MoKhoa(int id)
    {
        await service.DoiTrangThai(id, TrangThaiTaiKhoan.HoatDong);
        return NoContent();
    }

    /// <summary>Cấp mật khẩu tạm mới khi nhân sự quên mật khẩu.</summary>
    [HttpPost("{id}/dat-lai-mat-khau")]
    public async Task<ActionResult<MatKhauTamDto>> DatLaiMatKhau(int id) => await service.DatLaiMatKhau(id);
}
