using TrungTam.Api.Entities;

namespace TrungTam.Api.Common;

/// <summary>Số buổi của một người ở một lớp theo cùng một đơn giá. DonGia để trống là chưa đặt mức lương.</summary>
public record DongLuong(int NhanSuId, int LopHocId, LoaiCong Loai, short SoBuoi, decimal? DonGia);

/// <summary>Công thức tính lương: số buổi được tính nhân đơn giá một buổi, tách riêng để dễ kiểm thử.</summary>
public static class TinhLuong
{
    /// <summary>Mức lương đang áp dụng vào ngày dạy là mức có ngày áp dụng gần nhất, không sau ngày đó.</summary>
    public static decimal? DonGia(IEnumerable<MucLuong> mucLuong, DateOnly ngay) =>
        mucLuong.Where(x => x.ApDungTu <= ngay).MaxBy(x => x.ApDungTu)?.DonGia;

    /// <summary>
    /// Gộp các buổi công thành từng dòng lương. Giữa tháng đổi mức lương thì một lớp có hai dòng.
    /// Công cần đọc kèm BuoiHoc để biết lớp.
    /// </summary>
    public static List<DongLuong> GopCong(IEnumerable<ChamCong> cong, IEnumerable<MucLuong> mucLuong)
    {
        var theoLop = mucLuong.ToLookup(x => (x.NhanSuId, x.LopHocId, x.Loai));
        return cong.Where(x => x.DuocTinh)
            .GroupBy(x => (x.NhanSuId, x.BuoiHoc.LopHocId, x.Loai,
                DonGia: DonGia(theoLop[(x.NhanSuId, x.BuoiHoc.LopHocId, x.Loai)], x.Ngay)))
            .Select(x => new DongLuong(x.Key.NhanSuId, x.Key.LopHocId, x.Key.Loai, (short)x.Count(), x.Key.DonGia))
            .ToList();
    }
}
