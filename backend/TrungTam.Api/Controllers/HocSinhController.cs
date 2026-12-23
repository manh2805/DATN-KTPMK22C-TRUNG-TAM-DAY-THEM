using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Quản lý cơ sở và quản sinh lập, sửa hồ sơ. Quản lý trung tâm chỉ xem.</summary>
[ApiController]
[Route("api/hoc-sinh")]
[Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo},{MaVaiTro.QuanSinh}")]
public class HocSinhController(HocSinhService service) : ControllerBase
{
    /// <summary>Tìm theo mã, họ tên học sinh hoặc số điện thoại phụ huynh.</summary>
    [HttpGet]
    public async Task<ActionResult<TrangKetQua<HocSinhDongDto>>> LayDanhSach(
        string? tuKhoa, int? coSoId, short? khoi, TrangThaiHocSinh? trangThai, [FromQuery] PhanTrang phanTrang) =>
        await service.LayDanhSach(tuKhoa, coSoId, khoi, trangThai, phanTrang.Trang, phanTrang.SoDong);

    [HttpGet("{id}")]
    public async Task<ActionResult<HocSinhChiTietDto>> LayChiTiet(int id) => await service.LayChiTiet(id);

    /// <summary>Lập hồ sơ mới. Trả về 409 nếu có thể đã có hồ sơ; gửi lại với xacNhanTrung = true để vẫn lưu.</summary>
    [HttpPost]
    public async Task<ActionResult<HocSinhChiTietDto>> Them(HocSinhTaoDto dto)
    {
        var id = await service.Them(dto);
        return CreatedAtAction(nameof(LayChiTiet), new { id }, await service.LayChiTiet(id));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Sua(int id, HocSinhSuaDto dto)
    {
        await service.Sua(id, dto);
        return NoContent();
    }

    /// <summary>Ghi nhận tiền cọc nộp sau khi đã lập hồ sơ.</summary>
    [HttpPost("{id}/dat-coc")]
    public async Task<IActionResult> ThemDatCoc(int id, DatCocNhapDto dto)
    {
        await service.ThemDatCoc(id, dto);
        return NoContent();
    }

    /// <summary>Đăng ký thêm môn, hoặc học lại môn đã dừng.</summary>
    [HttpPost("{id}/mon-hoc")]
    public async Task<IActionResult> ThemMon(int id, ThemMonDto dto)
    {
        await service.ThemMon(id, dto.MonHocId);
        return NoContent();
    }

    /// <summary>Dừng một môn, kết thúc lớp đang học của môn đó.</summary>
    [HttpPost("{id}/mon-hoc/{monHocId}/dung")]
    public async Task<IActionResult> DungMon(int id, int monHocId, NgayDto dto)
    {
        await service.DungMon(id, monHocId, dto.Ngay);
        return NoContent();
    }

    /// <summary>Đổi trạng thái: tạm nghỉ, đình chỉ, nghỉ hẳn, chuyển cơ sở, đi học lại.</summary>
    [HttpPost("{id}/trang-thai")]
    public async Task<ActionResult<KetQuaDoiTrangThaiDto>> DoiTrangThai(int id, DoiTrangThaiDto dto) =>
        await service.DoiTrangThai(id, dto);
}
