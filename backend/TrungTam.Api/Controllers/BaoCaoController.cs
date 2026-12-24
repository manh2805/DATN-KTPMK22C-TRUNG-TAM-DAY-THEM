using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Báo cáo học tập theo tháng. Giáo viên, quản sinh chỉ xem lớp mình phụ trách.</summary>
[ApiController]
[Route("api/bao-cao")]
[Authorize(Roles = MaVaiTro.XemHocTap)]
public class BaoCaoController(BaoCaoService service) : ControllerBase
{
    /// <summary>So sánh các cơ sở.</summary>
    [HttpGet("trung-tam")]
    [Authorize(Roles = MaVaiTro.QuanLyTrungTam)]
    public async Task<ActionResult<List<BaoCaoCoSoDto>>> LayTrungTam([FromQuery] ThangDto loc) => await service.LayTrungTam(loc.Thang, loc.Nam);

    /// <summary>Các lớp của một cơ sở.</summary>
    [HttpGet("co-so/{coSoId}")]
    [Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo}")]
    public async Task<ActionResult<BaoCaoCoSoDto>> LayCoSo(int coSoId, [FromQuery] ThangDto loc) => await service.LayCoSo(coSoId, loc.Thang, loc.Nam);

    /// <summary>Sổ tháng, khảo sát và nhận xét của trợ lý AI cho một lớp.</summary>
    [HttpGet("lop/{lopHocId}")]
    public async Task<ActionResult<BaoCaoChiTietLopDto>> LayLop(int lopHocId, [FromQuery] ThangDto loc) => await service.LayLop(lopHocId, loc.Thang, loc.Nam);

    /// <summary>Từng buổi, từng môn của một học sinh, dùng khi trả lời phụ huynh.</summary>
    [HttpGet("hoc-sinh/{hocSinhId}")]
    public async Task<ActionResult<BaoCaoHocSinhDto>> LayHocSinh(int hocSinhId, [FromQuery] ThangDto loc) =>
        await service.LayHocSinh(hocSinhId, loc.Thang, loc.Nam);

    /// <summary>Kết quả tháng của mọi học sinh được xem, mỗi em mỗi lớp một dòng.</summary>
    [HttpGet("ket-qua-thang")]
    public async Task<ActionResult<List<KetQuaThangDto>>> LayKetQuaThang(int? coSoId, [FromQuery] ThangDto loc) =>
        await service.LayKetQuaThang(coSoId, loc.Thang, loc.Nam);

    /// <summary>Học sinh cần chú ý trong tháng và lý do.</summary>
    [HttpGet("can-chu-y")]
    public async Task<ActionResult<List<KetQuaThangDto>>> LayCanChuY(int? coSoId, [FromQuery] ThangDto loc) =>
        await service.LayCanChuY(coSoId, loc.Thang, loc.Nam);

    /// <summary>Mã, họ tên, lớp của các em được xem.</summary>
    [HttpGet("danh-ba")]
    public async Task<ActionResult<List<DanhBaHocSinhDto>>> LayDanhBa(int? coSoId) => await service.LayDanhBa(coSoId);

    /// <summary>Các việc báo cho quản lý cơ sở trong 30 ngày gần đây.</summary>
    [HttpGet("viec-can-xem")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<ActionResult<List<ViecCanXemDto>>> LayViecCanXem([FromQuery] CoSoDto loc) => await service.LayViecCanXem(loc.CoSoId);
}
