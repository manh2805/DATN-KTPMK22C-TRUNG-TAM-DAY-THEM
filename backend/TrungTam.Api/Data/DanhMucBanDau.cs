using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Data;

/// <summary>Danh mục có sẵn ngay khi tạo CSDL: vai trò, môn học, bảng giá, loại lỗi.</summary>
public static class DanhMucBanDau
{
    public static void Them(ModelBuilder model)
    {
        model.Entity<VaiTro>().HasData(
            new VaiTro { Id = 1, MaVaiTro = MaVaiTro.QuanLyTrungTam, TenVaiTro = "Quản lý trung tâm" },
            new VaiTro { Id = 2, MaVaiTro = MaVaiTro.QuanLyCoSo, TenVaiTro = "Quản lý cơ sở" },
            new VaiTro { Id = 3, MaVaiTro = MaVaiTro.GiaoVien, TenVaiTro = "Giáo viên" },
            new VaiTro { Id = 4, MaVaiTro = MaVaiTro.QuanSinh, TenVaiTro = "Quản sinh" },
            new VaiTro { Id = 5, MaVaiTro = MaVaiTro.KeToan, TenVaiTro = "Kế toán" });

        model.Entity<MonHoc>().HasData(
            new MonHoc { Id = 1, MaMon = MaMonHoc.Toan, TenMon = "Toán" },
            new MonHoc { Id = 2, MaMon = "VAN", TenMon = "Ngữ văn" },
            new MonHoc { Id = 3, MaMon = "ANH", TenMon = "Tiếng Anh" },
            new MonHoc { Id = 4, MaMon = MaMonHoc.Ly, TenMon = "Vật lý" },
            new MonHoc { Id = 5, MaMon = "HOA", TenMon = "Hóa học" },
            new MonHoc { Id = 6, MaMon = MaMonHoc.Sinh, TenMon = "Sinh học" });

        var tuNgay = new DateOnly(2026, 6, 1);
        model.Entity<BangGia>().HasData(
            new BangGia { Id = 1, LoaiPhi = LoaiPhi.ChinhKhoa, SiSoTu = 1, DonGia = 50_000, ApDungTu = tuNgay },
            new BangGia { Id = 2, LoaiPhi = LoaiPhi.PhanHoa, SiSoTu = 1, SiSoDen = 15, DonGia = 120_000, ApDungTu = tuNgay },
            new BangGia { Id = 3, LoaiPhi = LoaiPhi.HocDuoi, SiSoTu = 1, SiSoDen = 1, DonGia = 120_000, ApDungTu = tuNgay },
            new BangGia { Id = 4, LoaiPhi = LoaiPhi.HocDuoi, SiSoTu = 2, SiSoDen = 3, DonGia = 100_000, ApDungTu = tuNgay },
            new BangGia { Id = 5, LoaiPhi = LoaiPhi.HocDuoi, SiSoTu = 4, SiSoDen = 5, DonGia = 80_000, ApDungTu = tuNgay },
            new BangGia { Id = 6, LoaiPhi = LoaiPhi.HocDuoi, SiSoTu = 6, DonGia = 60_000, ApDungTu = tuNgay },
            new BangGia { Id = 7, LoaiPhi = LoaiPhi.GiayKiemTra, SiSoTu = 1, DonGia = 10_000, ApDungTu = tuNgay },
            new BangGia { Id = 8, LoaiPhi = LoaiPhi.DatCoc, SiSoTu = 1, DonGia = 1_000_000, ApDungTu = tuNgay });

        model.Entity<LoaiLoi>().HasData(
            Loi(1, "KHONG_BTVN", "Không làm bài tập về nhà", true),
            Loi(2, "BTVN30", "Bài tập về nhà ≤ 30%"),
            Loi(3, "BTVN50", "Bài tập về nhà ≤ 50%"),
            Loi(4, "BTVN70", "Bài tập về nhà ≤ 70%"),
            Loi(5, "THIEU_KY_BTVN", "Thiếu xác nhận bài tập về nhà", true),
            Loi(6, "THIEU_KY_BKT", "Thiếu xác nhận bài kiểm tra", true),
            Loi(7, MaLoi.KiemTraDuoi3, "Bài kiểm tra ≤ 3 (cấp 2, cấp 3)", true),
            Loi(8, MaLoi.KiemTraDuoi6, "Bài kiểm tra ≤ 6 (tiểu học)", true),
            Loi(9, "KHONG_LT", "Không học lý thuyết"),
            Loi(10, "KHONG_BTBS", "Không làm BTBS"),
            Loi(11, "KHONG_BTC", "Không làm BTC"),
            Loi(12, "TU_MOI", "Không đạt từ mới"));
    }

    private static LoaiLoi Loi(int id, string maLoi, string tenLoi, bool dacBiet = false) =>
        new() { Id = id, MaLoi = maLoi, TenLoi = tenLoi, LaLoiDacBiet = dacBiet };
}
