using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>
/// Buổi học, điểm danh, kết quả buổi học. Giáo viên, quản sinh nhập cho lớp mình phụ trách, quản lý chỉ xem.
/// </summary>
[ApiController]
[Route("api/buoi-hoc")]
[Authorize(Roles = MaVaiTro.XemHocTap)]
public class BuoiHocController(BuoiHocService service, DiemDanhService diemDanhService) : ControllerBase
{
    /// <summary>Các buổi trong một ngày của những lớp mình được xem. Bỏ trống ngày là hôm nay.</summary>
    [HttpGet]
    public async Task<ActionResult<List<BuoiHocDto>>> LayTheoNgay(DateOnly? ngay) =>
        await service.LayTheoNgay(ngay ?? NgayGio.HomNay());

    /// <summary>Các buổi trong tháng của một lớp.</summary>
    [HttpGet("/api/lop-hoc/{lopHocId}/buoi-hoc")]
    public async Task<ActionResult<List<BuoiHocDto>>> LayTheoThang(int lopHocId, [FromQuery] ThangDto loc) =>
        await service.LayTheoThang(lopHocId, loc.Thang, loc.Nam);

    /// <summary>Tạo buổi học cả tháng theo lịch cho mọi lớp đang mở của cơ sở, trả về số buổi đã thêm.</summary>
    [HttpPost("tao-theo-lich")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<ActionResult<int>> TaoTheoLich(TaoBuoiTheoLichDto dto) =>
        await service.TaoTheoLich(dto.CoSoId, dto.Thang, dto.Nam);

    /// <summary>Thêm một buổi ngoài lịch, ví dụ buổi bù cho cả lớp. Trả về mã buổi học.</summary>
    [HttpPost("/api/lop-hoc/{lopHocId}/buoi-hoc")]
    public async Task<ActionResult<int>> Them(int lopHocId, BuoiHocThemDto dto) => await service.Them(lopHocId, dto);

    [HttpPut("{id}")]
    public async Task<IActionResult> Sua(int id, BuoiHocSuaDto dto)
    {
        await service.Sua(id, dto);
        return NoContent();
    }

    /// <summary>Hủy buổi học chưa điểm danh.</summary>
    [HttpPost("{id}/huy")]
    public async Task<IActionResult> Huy(int id)
    {
        await service.Huy(id);
        return NoContent();
    }

    /// <summary>Giáo viên của cơ sở, dùng khi chọn người dạy bù.</summary>
    [HttpGet("/api/lop-hoc/{lopHocId}/nguoi-day-bu")]
    public async Task<ActionResult<List<NhanSuDto>>> LayNguoiDayBu(int lopHocId) => await diemDanhService.LayNguoiDayBu(lopHocId);

    [HttpGet("{id}/diem-danh")]
    public async Task<ActionResult<BangDiemDanhDto>> LayDiemDanh(int id) => await diemDanhService.LayDiemDanh(id);

    /// <summary>Lưu điểm danh cả lớp. Phải đánh dấu đủ mọi học sinh.</summary>
    [HttpPut("{id}/diem-danh")]
    public async Task<ActionResult<BangDiemDanhDto>> LuuDiemDanh(int id, List<DiemDanhNhapDto> danhSach)
    {
        await diemDanhService.LuuDiemDanh(id, danhSach);
        return await diemDanhService.LayDiemDanh(id);
    }

    /// <summary>Điểm kiểm tra, lỗi, ý thức của các em có mặt và học bù.</summary>
    [HttpGet("{id}/ket-qua")]
    public async Task<ActionResult<BangKetQuaDto>> LayKetQua(int id) => await diemDanhService.LayKetQua(id);

    [HttpPut("{id}/ket-qua")]
    public async Task<ActionResult<BangKetQuaDto>> LuuKetQua(int id, List<KetQuaNhapDto> danhSach)
    {
        await diemDanhService.LuuKetQua(id, danhSach);
        return await diemDanhService.LayKetQua(id);
    }
}
