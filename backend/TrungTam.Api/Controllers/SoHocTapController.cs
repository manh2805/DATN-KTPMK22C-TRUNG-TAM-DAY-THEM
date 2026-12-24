using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Sổ học tập tháng của lớp. Giáo viên, quản sinh của lớp lập và chốt, quản lý xem.</summary>
[ApiController]
[Route("api/lop-hoc/{lopHocId}/so-hoc-tap/{nam:int:range(2020,2100)}/{thang:int:range(1,12)}")]
[Authorize(Roles = MaVaiTro.XemHocTap)]
public class SoHocTapController(SoHocTapService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SoHocTapDto>> Lay(int lopHocId, short nam, short thang) => await service.Lay(lopHocId, nam, thang);

    /// <summary>Lưu mức tiếp thu, nhận xét, giải pháp, nội dung trao đổi với phụ huynh.</summary>
    [HttpPut]
    public async Task<ActionResult<SoHocTapDto>> Luu(int lopHocId, short nam, short thang, List<ChiTietSoNhapDto> danhSach)
    {
        await service.Luu(lopHocId, nam, thang, danhSach);
        return await service.Lay(lopHocId, nam, thang);
    }

    /// <summary>Chốt sổ. Sau khi chốt không sửa được điểm danh và điểm của tháng.</summary>
    [HttpPost("chot")]
    public async Task<ActionResult<SoHocTapDto>> Chot(int lopHocId, short nam, short thang)
    {
        await service.Chot(lopHocId, nam, thang);
        return await service.Lay(lopHocId, nam, thang);
    }

    /// <summary>Mở lại sổ đã chốt, phải có lý do.</summary>
    [HttpPost("mo-lai")]
    public async Task<ActionResult<SoHocTapDto>> MoLai(int lopHocId, short nam, short thang, LyDoDto dto)
    {
        await service.MoLai(lopHocId, nam, thang, dto.LyDo);
        return await service.Lay(lopHocId, nam, thang);
    }
}
