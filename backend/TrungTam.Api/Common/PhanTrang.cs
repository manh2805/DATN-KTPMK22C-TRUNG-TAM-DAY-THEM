using System.ComponentModel.DataAnnotations;

namespace TrungTam.Api.Common;

/// <summary>Số trang và số dòng mỗi trang, nhận từ query string.</summary>
public class PhanTrang
{
    [Range(1, 100_000, ErrorMessage = "Số trang phải từ 1.")]
    public int Trang { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Mỗi trang từ 1 đến 100 dòng.")]
    public int SoDong { get; set; } = 20;
}
