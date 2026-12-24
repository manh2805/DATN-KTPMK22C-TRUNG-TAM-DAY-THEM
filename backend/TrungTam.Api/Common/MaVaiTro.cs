namespace TrungTam.Api.Common;

/// <summary>Mã các vai trò, trùng với cột ma_vai_tro trong CSDL.</summary>
public static class MaVaiTro
{
    public const string QuanLyTrungTam = "QLTT";
    public const string QuanLyCoSo = "QLCS";
    public const string GiaoVien = "GV";
    public const string QuanSinh = "QS";
    public const string KeToan = "KT";

    /// <summary>Các vai trò được xem dữ liệu học tập, dùng cho thuộc tính Authorize.</summary>
    public const string XemHocTap = $"{QuanLyTrungTam},{QuanLyCoSo},{GiaoVien},{QuanSinh}";
}
