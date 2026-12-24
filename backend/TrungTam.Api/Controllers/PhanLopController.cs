using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

[ApiController]
[Route("api/phan-lop")]
[Authorize(Roles = MaVaiTro.QuanLyCoSo)]
public class PhanLopController(PhanLopService service) : ControllerBase
{
    /// <summary>Học sinh đã đăng ký môn mà chưa có lớp.</summary>
    [HttpGet("hoc-sinh-cho")]
    public async Task<ActionResult<List<HocSinhChoLopDto>>> LayHocSinhCho([FromQuery] LocPhanLopDto loc) =>
        await service.LayHocSinhCho(loc);

    /// <summary>Các lớp cùng khối, cùng môn và số chỗ còn trống. hocDuoi = true thì lấy các lớp học đuổi.</summary>
    [HttpGet("lop-con-cho")]
    public async Task<ActionResult<List<LopConChoDto>>> LayLopConCho([FromQuery] LocPhanLopDto loc, bool hocDuoi = false) =>
        await service.LayLopConCho(loc, hocDuoi);

    [HttpGet("hoc-duoi")]
    public async Task<ActionResult<List<HocDuoiDto>>> LayHocSinhHocDuoi([FromQuery] LocPhanLopDto loc) =>
        await service.LayHocSinhHocDuoi(loc);

    /// <summary>Nhập điểm thi đầu vào cho nhiều học sinh cùng lúc.</summary>
    [HttpPut("diem-dau-vao")]
    public async Task<IActionResult> NhapDiem(List<NhapDiemDto> danhSach)
    {
        await service.NhapDiem(danhSach);
        return NoContent();
    }

    /// <summary>Xếp học sinh vào lớp. Lớp đã học hơn 2 tuần thì học sinh mới chuyển sang học đuổi.</summary>
    [HttpPost]
    public async Task<ActionResult<KetQuaXepLopDto>> XepLop(XepLopDto dto) => await service.XepLop(dto);

    /// <summary>
    /// Chuyển học sinh sang lớp khác cùng môn. Cũng dùng để đưa học sinh học đuổi đã đạt vào lớp chính,
    /// khi đó chọn chính lớp đang học đuổi hoặc lớp khác nếu lớp này đã đủ.
    /// </summary>
    [HttpPost("{xepLopId}/chuyen-lop")]
    public async Task<ActionResult<KetQuaXepLopDto>> ChuyenLop(int xepLopId, ChuyenLopDto dto) =>
        await service.ChuyenLop(xepLopId, dto);

    /// <summary>Cho học sinh rời lớp mà chưa có lớp mới.</summary>
    [HttpPost("{xepLopId}/roi-lop")]
    public async Task<IActionResult> RoiLop(int xepLopId, NgayDto dto)
    {
        await service.RoiLop(xepLopId, dto.Ngay);
        return NoContent();
    }
}
