using TrungTam.Api.Entities;

namespace TrungTam.Api.Common;

/// <summary>Các công thức học phí, tách riêng để dễ kiểm thử.</summary>
public static class TinhHocPhi
{
    public static decimal DonGiaSauGiam(decimal donGia, short phanTramGiam) =>
        Math.Round(donGia * (100 - phanTramGiam) / 100, 0, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Quy chế thu học phí từ ngày 05 đến ngày 15 của tháng, tức là phụ huynh có 10 ngày.
    /// Phiếu lập muộn hơn thì hạn nộp lùi lại cho đủ 10 ngày.
    /// </summary>
    public static DateOnly HanNop(short nam, short thang, DateOnly ngayPhatHanh)
    {
        var ngay15 = new DateOnly(nam, thang, 15);
        var du10Ngay = ngayPhatHanh.AddDays(10);
        return ngay15 > du10Ngay ? ngay15 : du10Ngay;
    }

    /// <summary>Nợ quá 2 tháng, tính từ hạn nộp của tháng nợ đầu tiên.</summary>
    public static bool NoQuaHaiThang(DateOnly hanNopCuNhat, DateOnly homNay) => homNay > hanNopCuNhat.AddMonths(2);

    /// <summary>Giá một buổi học đuổi theo số em có mặt, lấy bảng giá đang áp dụng vào ngày học.</summary>
    public static decimal GiaHocDuoi(IEnumerable<BangGia> bangGia, int soEmCoMat, DateOnly ngay)
    {
        var giaDangDung = bangGia.Where(x => x.LoaiPhi == LoaiPhi.HocDuoi && x.ApDungTu <= ngay)
            .GroupBy(x => x.ApDungTu).MaxBy(x => x.Key)?.ToList() ?? [];
        return giaDangDung.FirstOrDefault(x => x.SiSoTu <= soEmCoMat && (x.SiSoDen == null || x.SiSoDen >= soEmCoMat))?.DonGia
            ?? throw new LoiNghiepVu("Chưa có bảng giá học đuổi cho sĩ số này.");
    }
}
