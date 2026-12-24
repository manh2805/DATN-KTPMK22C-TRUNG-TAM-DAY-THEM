namespace TrungTam.Api.Common;

/// <summary>Các công thức tính điểm tháng, tách riêng để dễ kiểm thử.</summary>
public static class TinhDiem
{
    /// <summary>Tổng điểm chia số buổi có điểm. Buổi không kiểm tra không tính. Chưa có điểm nào thì để trống.</summary>
    public static decimal? TrungBinh(IEnumerable<decimal?> diem)
    {
        var coDiem = diem.Where(x => x != null).Select(x => x!.Value).ToList();
        return coDiem.Count == 0 ? null : Math.Round(coDiem.Average(), 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Hạng của một điểm trong lớp: 1 cộng số em cao điểm hơn. Bằng điểm thì cùng hạng.</summary>
    public static short? XepHang(decimal? diem, IEnumerable<decimal?> diemCaLop) =>
        diem == null ? null : (short)(1 + diemCaLop.Count(x => x > diem));

    /// <summary>
    /// Gợi ý học sinh yếu theo ngưỡng của lớp tăng cường:
    /// 3 bài liên tục dưới 3 điểm hoặc 6 bài liên tục dưới 5 điểm. Điểm xếp theo thứ tự ngày học.
    /// </summary>
    public static bool CanTangCuong(IEnumerable<decimal?> diem)
    {
        int duoi3 = 0, duoi5 = 0;
        foreach (var d in diem.Where(x => x != null))
        {
            duoi3 = d < 3 ? duoi3 + 1 : 0;
            duoi5 = d < 5 ? duoi5 + 1 : 0;
            if (duoi3 >= 3 || duoi5 >= 6) return true;
        }
        return false;
    }

    /// <summary>Lỗi hệ thống tự ghi khi điểm quá thấp: tiểu học từ 6 trở xuống, cấp 2 và cấp 3 từ 3 trở xuống.</summary>
    public static string? LoiDiemThap(short khoi, decimal? diem)
    {
        if (diem == null) return null;
        if (khoi <= 5) return diem <= 6 ? MaLoi.KiemTraDuoi6 : null;
        return diem <= 3 ? MaLoi.KiemTraDuoi3 : null;
    }
}
