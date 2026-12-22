namespace TrungTam.Api.Common;

/// <summary>Một trang trong danh sách dài.</summary>
public record TrangKetQua<T>(List<T> DuLieu, int TongSo, int Trang, int SoDong);
