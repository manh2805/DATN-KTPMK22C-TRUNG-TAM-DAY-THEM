using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TrungTam.Api.Entities;

/// <summary>Bảng giá theo thời gian. Học đuổi có nhiều mức theo sĩ số.</summary>
public class BangGia
{
    public int Id { get; set; }
    public LoaiPhi LoaiPhi { get; set; }
    public short SiSoTu { get; set; } = 1;
    public short? SiSoDen { get; set; }
    [Precision(12, 0)] public decimal DonGia { get; set; }
    public DateOnly ApDungTu { get; set; }
}

/// <summary>Các bảng cần lưu vết khi sửa thì cài đặt giao diện này.</summary>
public interface ICoLuuVet
{
    int Id { get; }

    /// <summary>Lý do sửa, nếu có thì được ghi thêm vào nhật ký.</summary>
    string? LyDoSua => null;
}

/// <summary>Lưu lại người sửa, thời gian, giá trị cũ và mới.</summary>
public class NhatKyThayDoi
{
    public long Id { get; set; }
    [MaxLength(50)] public string TenBang { get; set; } = "";
    public int BanGhiId { get; set; }
    [Column(TypeName = "jsonb")] public string? GiaTriCu { get; set; }
    [Column(TypeName = "jsonb")] public string? GiaTriMoi { get; set; }
    public int? NguoiSuaId { get; set; }
    public NhanSu? NguoiSua { get; set; }
    public DateTime ThoiGian { get; set; }
}
