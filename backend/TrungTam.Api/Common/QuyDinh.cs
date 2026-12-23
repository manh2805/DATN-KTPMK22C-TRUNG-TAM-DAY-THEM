using TrungTam.Api.Entities;

namespace TrungTam.Api.Common;

/// <summary>Các con số và quy tắc lấy từ quy chế của trung tâm.</summary>
public static class QuyDinh
{
    /// <summary>Lớp phân hóa có tối đa 15 học sinh.</summary>
    public const int SiSoToiDaPhanHoa = 15;

    /// <summary>Lớp đã học quá 14 ngày thì học sinh mới phải học đuổi trước khi vào lớp.</summary>
    public const int SoNgayDuocVaoThang = 14;

    public static bool PhaiHocDuoi(DateOnly ngayKhaiGiang, DateOnly ngayVaoLop) =>
        ngayVaoLop > ngayKhaiGiang.AddDays(SoNgayDuocVaoThang);

    /// <summary>Mã lớp gồm cơ sở, tên lớp, môn và năm học, ví dụ CS2-9A3-TOAN-2627.</summary>
    public static string TaoMaLop(string maCoSo, string tenLop, string maMon, string namHoc) =>
        $"{maCoSo}-{tenLop.Replace(" ", "").ToUpper()}-{maMon}-{namHoc[2..4]}{namHoc[7..9]}";

    /// <summary>
    /// Hai buổi học trùng nhau khi cùng thứ, giờ học chồng lên nhau
    /// và trong khoảng ngày chung của hai bên thật sự có thứ đó.
    /// </summary>
    public static bool TrungLich(LichHoc a, DateOnly tuA, DateOnly? denA, LichHoc b, DateOnly tuB, DateOnly? denB)
    {
        if (a.Thu != b.Thu || a.GioBatDau >= b.GioKetThuc || b.GioBatDau >= a.GioKetThuc)
            return false;

        var tu = tuA > tuB ? tuA : tuB;
        var denCuaA = denA ?? DateOnly.MaxValue;
        var denCuaB = denB ?? DateOnly.MaxValue;
        var den = denCuaA < denCuaB ? denCuaA : denCuaB;

        for (var i = 0; i < 7 && tu.DayNumber + i <= den.DayNumber; i++)
            if (LayThu(tu.AddDays(i)) == a.Thu)
                return true;
        return false;
    }

    /// <summary>Thứ 2 đến thứ 7 là 2 đến 7, Chủ nhật là 8.</summary>
    public static int LayThu(DateOnly ngay) =>
        ngay.DayOfWeek == DayOfWeek.Sunday ? 8 : (int)ngay.DayOfWeek + 1;

    public static string TenThu(short thu) => thu == 8 ? "Chủ nhật" : $"thứ {thu}";
}
