using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrungTam.Api.Common;
using TrungTam.Api.Dtos;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Controllers;

/// <summary>Học phí. Kế toán lập phiếu, thu tiền; quản lý cơ sở duyệt giảm; quản lý xem.</summary>
[ApiController]
[Route("api/hoc-phi")]
[Authorize(Roles = $"{MaVaiTro.QuanLyTrungTam},{MaVaiTro.QuanLyCoSo},{MaVaiTro.KeToan}")]
public class HocPhiController(PhieuHocPhiService phieuService, ThuHocPhiService thuService, GiamHocPhiService giamService) : ControllerBase
{
    // ----- Giảm học phí -----

    [HttpGet("giam")]
    public async Task<ActionResult<List<GiamHocPhiDto>>> LayGiam(int coSoId, int? hocSinhId, bool conApDung = true) =>
        await giamService.LayDanhSach(coSoId, hocSinhId, conApDung);

    /// <summary>Duyệt khuyến học hoặc miễn học phí cho một môn. Trả về mã khoản giảm.</summary>
    [HttpPost("giam")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<ActionResult<int>> ThemGiam(GiamHocPhiNhapDto dto) => await giamService.Them(dto);

    /// <summary>Dừng áp dụng, ngày gửi lên là ngày cuối cùng còn giảm.</summary>
    [HttpPost("giam/{id}/dung")]
    [Authorize(Roles = MaVaiTro.QuanLyCoSo)]
    public async Task<IActionResult> DungGiam(int id, NgayDto dto)
    {
        await giamService.Dung(id, dto.Ngay);
        return NoContent();
    }

    // ----- Phiếu -----

    [HttpGet("phieu")]
    public async Task<ActionResult<TrangKetQua<PhieuHocPhiDto>>> LayPhieu(int coSoId, short? thang, short? nam, LoaiPhieu? loai,
        TrangThaiPhieu? trangThai, string? tuKhoa, [FromQuery] PhanTrang phanTrang) =>
        await phieuService.LayDanhSach(coSoId, thang, nam, loai, trangThai, tuKhoa, phanTrang.Trang, phanTrang.SoDong);

    /// <summary>Một phiếu với đủ dữ liệu để in.</summary>
    [HttpGet("phieu/{id}")]
    public async Task<ActionResult<PhieuHocPhiDto>> LayMotPhieu(int id) => await phieuService.Lay(id);

    /// <summary>Tổng phải thu, đã thu, còn nợ của tháng.</summary>
    [HttpGet("tong-hop")]
    public async Task<ActionResult<TongHopHocPhiDto>> LayTongHop(int coSoId, [FromQuery] ThangDto loc) =>
        await phieuService.LayTongHop(coSoId, loc.Thang, loc.Nam);

    /// <summary>Tính thử phiếu tháng, chưa lưu. Chỉ hiện các em hoặc môn chưa có phiếu.</summary>
    [HttpPost("phieu-thang/xem-truoc")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<ActionResult<List<PhieuHocPhiDto>>> XemTruoc(LapPhieuThangDto dto) => await phieuService.XemTruoc(dto);

    /// <summary>Phát hành phiếu tháng, trả về số phiếu đã lập hoặc thêm môn.</summary>
    [HttpPost("phieu-thang/phat-hanh")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<ActionResult<int>> PhatHanh(PhatHanhPhieuDto dto) => await phieuService.PhatHanh(dto);

    /// <summary>Sửa số tiền của phiếu, phải có lý do.</summary>
    [HttpPut("phieu/{id}/dieu-chinh")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<ActionResult<PhieuHocPhiDto>> DieuChinh(int id, DieuChinhPhieuDto dto)
    {
        await phieuService.DieuChinh(id, dto);
        return await phieuService.Lay(id);
    }

    [HttpPost("phieu/{id}/thu-tien")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<ActionResult<KetQuaThuTienDto>> ThuTien(int id, ThuTienDto dto)
    {
        var daMoDinhChi = await thuService.ThuTien(id, dto);
        return new KetQuaThuTienDto(await phieuService.Lay(id), daMoDinhChi);
    }

    // ----- Học đuổi -----

    /// <summary>Học sinh học đuổi và phiếu đã lập.</summary>
    [HttpGet("hoc-duoi")]
    public async Task<ActionResult<List<HocDuoiHocPhiDto>>> LayHocDuoi(int coSoId) => await phieuService.LayHocDuoi(coSoId);

    /// <summary>Lập phiếu học đuổi thu trước theo số buổi ước lượng.</summary>
    [HttpPost("phieu-hoc-duoi")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<ActionResult<PhieuHocPhiDto>> LapPhieuHocDuoi(PhieuHocDuoiNhapDto dto) =>
        await phieuService.Lay(await phieuService.LapPhieuHocDuoi(dto));

    /// <summary>Xem trước số tiền học đuổi tính theo các buổi đã học.</summary>
    [HttpGet("phieu/{id}/hoc-duoi/{lopHocId}/tinh-lai")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<ActionResult<TinhLaiHocDuoiDto>> XemTinhLai(int id, int lopHocId) =>
        await thuService.TinhLaiHocDuoi(id, lopHocId, luu: false);

    /// <summary>Học đuổi xong: tính lại phiếu, hoàn tiền thừa.</summary>
    [HttpPost("phieu/{id}/hoc-duoi/{lopHocId}/tinh-lai")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<ActionResult<TinhLaiHocDuoiDto>> TinhLai(int id, int lopHocId) =>
        await thuService.TinhLaiHocDuoi(id, lopHocId, luu: true);

    // ----- Công nợ, quyết toán -----

    /// <summary>Tìm học sinh và số còn nợ. noQuaHaiThang = true để lấy các em cần đình chỉ.</summary>
    [HttpGet("cong-no")]
    public async Task<ActionResult<TrangKetQua<CongNoDto>>> LayCongNo(int coSoId, string? tuKhoa, [FromQuery] PhanTrang phanTrang,
        bool chiConNo = false, bool noQuaHaiThang = false) =>
        await thuService.LayCongNo(coSoId, tuKhoa, chiConNo, noQuaHaiThang, phanTrang.Trang, phanTrang.SoDong);

    [HttpGet("hoc-sinh/{hocSinhId}")]
    public async Task<ActionResult<HocPhiHocSinhDto>> LayHocSinh(int hocSinhId) => await thuService.LayHocSinh(hocSinhId);

    /// <summary>Học sinh đã nghỉ hẳn đang chờ quyết toán.</summary>
    [HttpGet("quyet-toan")]
    public async Task<ActionResult<List<QuyetToanDto>>> LayChoQuyetToan(int coSoId) => await thuService.LayChoQuyetToan(coSoId);

    /// <summary>Xem trước số tiền quyết toán của một học sinh.</summary>
    [HttpGet("quyet-toan/{hocSinhId}")]
    public async Task<ActionResult<QuyetToanDto>> XemQuyetToan(int hocSinhId) => await thuService.QuyetToan(hocSinhId, luu: false);

    /// <summary>Quyết toán: hoàn buổi chưa học, trả cọc, trừ nợ.</summary>
    [HttpPost("quyet-toan/{hocSinhId}")]
    [Authorize(Roles = MaVaiTro.KeToan)]
    public async Task<ActionResult<QuyetToanDto>> QuyetToan(int hocSinhId) => await thuService.QuyetToan(hocSinhId, luu: true);
}
