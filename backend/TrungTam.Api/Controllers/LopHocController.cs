using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>
/// Mọi vai trò xem được lớp trong phạm vi của mình, chỉ quản lý cơ sở được sửa.
/// Giáo viên, quản sinh của lớp xác nhận học đuổi đạt.
/// </summary>
[ApiController]
[Route("api/lop-hoc")]
[Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo},{MaVaiTro.GiaoVien},{MaVaiTro.QuanSinh},{MaVaiTro.KeToan}")]
public class LopHocController(LopHocService service, PhanCongService phanCongService, PhanLopService phanLopService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<TrangKetQua<LopHocDongDto>>> LayDanhSach(string? tuKhoa, int? coSoId, short? khoi,
        int? monHocId, TrangThaiLop? trangThai, [FromQuery] PhanTrang phanTrang) =>
        await service.LayDanhSach(tuKhoa, coSoId, khoi, monHocId, trangThai, phanTrang.Trang, phanTrang.SoDong);

    [HttpGet("{id}")]
    public async Task<ActionResult<LopHocChiTietDto>> LayChiTiet(int id) => await service.LayChiTiet(id);

    /// <summary>Học sinh đang học và đang học đuổi của lớp.</summary>
    [HttpGet("{id}/hoc-sinh")]
    public async Task<ActionResult<List<HocSinhTrongLopDto>>> LayHocSinh(int id) => await service.LayHocSinh(id);

    /// <summary>Giáo viên hoặc quản sinh của lớp xác nhận học sinh học đuổi đã đạt.</summary>
    [HttpPost("{id}/hoc-sinh/{xepLopId}/xac-nhan-dat")]
    [Authorize(Roles = $"{MaVaiTro.GiaoVien},{MaVaiTro.QuanSinh}")]
    public async Task<IActionResult> XacNhanDat(int id, int xepLopId)
    {
        await phanLopService.XacNhanDat(id, xepLopId);
        return NoContent();
    }

    [HttpPost]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<ActionResult<LopHocChiTietDto>> Them(LopHocTaoDto dto)
    {
        var id = await service.Them(dto);
        return CreatedAtAction(nameof(LayChiTiet), new { id }, await service.LayChiTiet(id));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> Sua(int id, LopHocSuaDto dto)
    {
        await service.Sua(id, dto);
        return NoContent();
    }

    /// <summary>Đóng lớp. Lớp còn học sinh thì không đóng được.</summary>
    [HttpPost("{id}/dong")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> Dong(int id)
    {
        await service.Dong(id);
        return NoContent();
    }

    /// <summary>Phân công giáo viên chính, giáo viên dạy thay hoặc quản sinh.</summary>
    [HttpPost("{id}/phan-cong")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> ThemPhanCong(int id, PhanCongNhapDto dto)
    {
        await phanCongService.Them(id, dto);
        return NoContent();
    }

    [HttpPost("{id}/phan-cong/{phanCongId}/ket-thuc")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> KetThucPhanCong(int id, int phanCongId, NgayDto dto)
    {
        await phanCongService.KetThuc(id, phanCongId, dto.Ngay);
        return NoContent();
    }
}
