using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Entities;

namespace TrungTam.Api.Data;

/// <summary>
/// Ánh xạ các lớp trong thư mục Entities với bảng trong PostgreSQL.
/// Tên bảng và cột tự đổi sang dạng chữ thường có gạch dưới, ví dụ HocSinh thành hoc_sinh.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, NguoiDungHienTai nguoiDung) : DbContext(options)
{
    public DbSet<CoSo> CoSo => Set<CoSo>();
    public DbSet<NhanSu> NhanSu => Set<NhanSu>();
    public DbSet<VaiTro> VaiTro => Set<VaiTro>();
    public DbSet<NhanSuVaiTro> NhanSuVaiTro => Set<NhanSuVaiTro>();
    public DbSet<MonHoc> MonHoc => Set<MonHoc>();
    public DbSet<LopHoc> LopHoc => Set<LopHoc>();
    public DbSet<LichHoc> LichHoc => Set<LichHoc>();
    public DbSet<PhanCong> PhanCong => Set<PhanCong>();
    public DbSet<HocSinh> HocSinh => Set<HocSinh>();
    public DbSet<PhuHuynh> PhuHuynh => Set<PhuHuynh>();
    public DbSet<HocSinhPhuHuynh> HocSinhPhuHuynh => Set<HocSinhPhuHuynh>();
    public DbSet<LichSuTrangThai> LichSuTrangThai => Set<LichSuTrangThai>();
    public DbSet<DatCoc> DatCoc => Set<DatCoc>();
    public DbSet<DangKyHoc> DangKyHoc => Set<DangKyHoc>();
    public DbSet<XepLop> XepLop => Set<XepLop>();
    public DbSet<BangGia> BangGia => Set<BangGia>();
    public DbSet<NhatKyThayDoi> NhatKyThayDoi => Set<NhatKyThayDoi>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Mã học sinh do CSDL cấp từ một bộ đếm, nên nhiều người thêm cùng lúc cũng không trùng.
        model.HasSequence<int>("ma_hs_seq");
        model.Entity<HocSinh>().Property(x => x.MaHs)
            .HasDefaultValueSql("'HS' || lpad(nextval('ma_hs_seq')::text, 5, '0')");

        CauHinhKhongTrung(model);
        CauHinhKiemTra(model);
        CauHinhGiaTriMacDinh(model);

        foreach (var bang in model.Model.GetEntityTypes())
        {
            // Trạng thái lưu bằng chữ và chỉ nhận các giá trị có trong enum.
            foreach (var cot in bang.GetProperties().Where(p => p.ClrType.IsEnum))
            {
                var tenCot = cot.GetColumnName();
                var giaTri = string.Join(", ", Enum.GetNames(cot.ClrType).Select(g => $"'{g}'"));
                model.Entity(bang.ClrType).Property(cot.Name).HasConversion<string>()
                    .HasMaxLength(cot.ClrType == typeof(QuanHe) ? 10 : 20);
                model.Entity(bang.ClrType).ToTable(t =>
                    t.HasCheckConstraint($"ck_{bang.GetTableName()}_{tenCot}", $"{tenCot} IN ({giaTri})"));
            }

            // Không cho xóa dây chuyền, tránh mất dữ liệu ngoài ý muốn.
            foreach (var khoaNgoai in bang.GetForeignKeys())
                khoaNgoai.DeleteBehavior = DeleteBehavior.Restrict;
        }

        DanhMucBanDau.Them(model);
    }

    private static void CauHinhKhongTrung(ModelBuilder model)
    {
        model.Entity<CoSo>().HasIndex(x => x.MaCoSo).IsUnique();
        model.Entity<NhanSu>().HasIndex(x => x.TenDangNhap).IsUnique();
        model.Entity<VaiTro>().HasIndex(x => x.MaVaiTro).IsUnique();
        model.Entity<NhanSuVaiTro>().HasIndex(x => new { x.NhanSuId, x.VaiTroId, x.CoSoId })
            .IsUnique().AreNullsDistinct(false);
        model.Entity<MonHoc>().HasIndex(x => x.MaMon).IsUnique();
        model.Entity<LopHoc>().HasIndex(x => x.MaLop).IsUnique();
        model.Entity<LichHoc>().HasIndex(x => new { x.LopHocId, x.Thu, x.GioBatDau }).IsUnique();
        model.Entity<PhanCong>().HasIndex(x => new { x.LopHocId, x.NhanSuId, x.NhiemVu, x.TuNgay }).IsUnique();
        model.Entity<HocSinh>().HasIndex(x => x.MaHs).IsUnique();
        model.Entity<DangKyHoc>().HasIndex(x => new { x.HocSinhId, x.MonHocId }).IsUnique();
        model.Entity<BangGia>().HasIndex(x => new { x.LoaiPhi, x.SiSoTu, x.ApDungTu }).IsUnique();

        // Mỗi học sinh chỉ có một khoản cọc chưa trả.
        model.Entity<DatCoc>().HasIndex(x => x.HocSinhId, "ux_dat_coc")
            .IsUnique().HasFilter("ngay_tra IS NULL");
        // Một môn đăng ký không được xếp hai lần vào cùng một lớp đang học.
        model.Entity<XepLop>().HasIndex(x => new { x.DangKyHocId, x.LopHocId }, "ux_xep_lop")
            .IsUnique().HasFilter("ngay_ket_thuc IS NULL");

        // Chỉ mục phục vụ tìm kiếm.
        model.Entity<DatCoc>().HasIndex(x => x.HocSinhId);
        model.Entity<XepLop>().HasIndex(x => x.DangKyHocId);
        model.Entity<HocSinh>().HasIndex(x => x.HoTen);
        model.Entity<PhuHuynh>().HasIndex(x => x.SoDienThoai);
        model.Entity<NhatKyThayDoi>().HasIndex(x => new { x.TenBang, x.BanGhiId });
    }

    private static void CauHinhKiemTra(ModelBuilder model)
    {
        model.Entity<LopHoc>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_lop_hoc_khoi", "khoi BETWEEN 1 AND 12");
            t.HasCheckConstraint("ck_lop_hoc_si_so_toi_da", "si_so_toi_da > 0");
            t.HasCheckConstraint("ck_lop_hoc_diem_chuan", "diem_chuan BETWEEN 0 AND 10");
            t.HasCheckConstraint("ck_lop_hoc_diem_qua_kscl", "diem_qua_kscl BETWEEN 0 AND 10");
            t.HasCheckConstraint("ck_lop_hoc_don_gia", "don_gia >= 0");
            t.HasCheckConstraint("ck_lop_hoc_co_don_gia", "hinh_thuc = 'HocDuoi' OR don_gia IS NOT NULL");
            t.HasCheckConstraint("ck_lop_hoc_diem_dau_vao_tu", "diem_dau_vao_tu BETWEEN 0 AND 10");
            t.HasCheckConstraint("ck_lop_hoc_diem_dau_vao_den", "diem_dau_vao_den BETWEEN 0 AND 10");
            t.HasCheckConstraint("ck_lop_hoc_khoang_diem", "diem_dau_vao_den >= diem_dau_vao_tu");
            t.HasCheckConstraint("ck_lop_hoc_phan_hoa", "hinh_thuc <> 'PhanHoa' OR si_so_toi_da <= 15");
        });
        model.Entity<LichHoc>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_lich_hoc_thu", "thu BETWEEN 2 AND 8");
            t.HasCheckConstraint("ck_lich_hoc_gio", "gio_ket_thuc > gio_bat_dau");
        });
        model.Entity<PhanCong>().ToTable(t =>
            t.HasCheckConstraint("ck_phan_cong_ngay", "den_ngay IS NULL OR den_ngay >= tu_ngay"));
        model.Entity<HocSinh>().ToTable(t =>
            t.HasCheckConstraint("ck_hoc_sinh_khoi", "khoi BETWEEN 1 AND 12"));
        model.Entity<DatCoc>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_dat_coc_so_tien", "so_tien > 0");
            t.HasCheckConstraint("ck_dat_coc_tra", "(ngay_tra IS NULL) = (so_tien_tra IS NULL)");
            t.HasCheckConstraint("ck_dat_coc_so_tien_tra", "so_tien_tra BETWEEN 0 AND so_tien");
        });
        model.Entity<DangKyHoc>().ToTable(t =>
            t.HasCheckConstraint("ck_dang_ky_hoc_diem", "diem_dau_vao BETWEEN 0 AND 10"));
        model.Entity<XepLop>().ToTable(t =>
            t.HasCheckConstraint("ck_xep_lop_ngay", "ngay_ket_thuc IS NULL OR ngay_ket_thuc >= ngay_bat_dau"));
        model.Entity<BangGia>().ToTable(t =>
            t.HasCheckConstraint("ck_bang_gia_don_gia", "don_gia >= 0"));
    }

    private static void CauHinhGiaTriMacDinh(ModelBuilder model)
    {
        model.Entity<NhanSu>().Property(x => x.PhaiDoiMatKhau).HasDefaultValue(true);
        model.Entity<NhanSu>().Property(x => x.TrangThai).HasDefaultValue(TrangThaiTaiKhoan.HoatDong);
        model.Entity<LopHoc>().Property(x => x.HinhThuc).HasDefaultValue(HinhThucLop.ChinhKhoa);
        model.Entity<LopHoc>().Property(x => x.TrangThai).HasDefaultValue(TrangThaiLop.DangMo);
        model.Entity<HocSinh>().Property(x => x.TrangThai).HasDefaultValue(TrangThaiHocSinh.ChoXepLop);
        model.Entity<DangKyHoc>().Property(x => x.TrangThai).HasDefaultValue(TrangThaiDangKy.DangKy);
        model.Entity<XepLop>().Property(x => x.Loai).HasDefaultValue(LoaiXepLop.HocChinh);
        model.Entity<BangGia>().Property(x => x.SiSoTu).HasDefaultValue((short)1);
        model.Entity<NhatKyThayDoi>().Property(x => x.ThoiGian).HasDefaultValueSql("now()");
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        GhiNhatKy();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    // Chữ tiếng Việt và tên trạng thái được ghi nguyên văn cho dễ đọc.
    private static readonly JsonSerializerOptions JsonNhatKy = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Trước khi lưu, ghi lại giá trị cũ và mới của các dòng bị sửa trong bảng cần lưu vết.</summary>
    private void GhiNhatKy()
    {
        var dongBiSua = ChangeTracker.Entries<ICoLuuVet>().Where(e => e.State == EntityState.Modified).ToList();
        foreach (var dong in dongBiSua)
        {
            var cotBiSua = dong.Properties.Where(p => !Equals(p.OriginalValue, p.CurrentValue)).ToList();
            if (cotBiSua.Count == 0) continue;

            NhatKyThayDoi.Add(new NhatKyThayDoi
            {
                TenBang = dong.Metadata.GetTableName()!,
                BanGhiId = dong.Entity.Id,
                GiaTriCu = JsonSerializer.Serialize(
                    cotBiSua.ToDictionary(p => p.Metadata.GetColumnName(), p => p.OriginalValue), JsonNhatKy),
                GiaTriMoi = JsonSerializer.Serialize(
                    cotBiSua.ToDictionary(p => p.Metadata.GetColumnName(), p => p.CurrentValue), JsonNhatKy),
                NguoiSuaId = nguoiDung.IdHoacNull
            });
        }
    }
}
