using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Data;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Các danh sách dùng cho ô chọn trên giao diện.</summary>
[ApiController]
[Route("api/danh-muc")]
[Authorize]
public class DanhMucController(AppDbContext db, PhanCongService phanCongService) : ControllerBase
{
    [HttpGet("co-so")]
    public async Task<ActionResult<List<CoSo>>> LayCoSo() =>
        await db.CoSo.AsNoTracking().OrderBy(x => x.MaCoSo).ToListAsync();

    [HttpGet("mon-hoc")]
    public async Task<ActionResult<List<MonHoc>>> LayMonHoc() =>
        await db.MonHoc.AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    [HttpGet("vai-tro")]
    public async Task<ActionResult<List<VaiTro>>> LayVaiTro() =>
        await db.VaiTro.AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    [HttpGet("bang-gia")]
    public async Task<ActionResult<List<BangGia>>> LayBangGia() =>
        await db.BangGia.AsNoTracking().OrderBy(x => x.LoaiPhi).ThenBy(x => x.SiSoTu).ToListAsync();

    /// <summary>12 loại lỗi học tập.</summary>
    [HttpGet("loai-loi")]
    public async Task<ActionResult<List<LoaiLoi>>> LayLoaiLoi() =>
        await db.LoaiLoi.AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    /// <summary>Nhân sự có thể nhận nhiệm vụ này ở một cơ sở.</summary>
    [HttpGet("nhan-su")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<ActionResult<List<NhanSuDto>>> LayNhanSu(int coSoId, NhiemVu nhiemVu) =>
        await phanCongService.LayNhanSu(coSoId, nhiemVu);
}
