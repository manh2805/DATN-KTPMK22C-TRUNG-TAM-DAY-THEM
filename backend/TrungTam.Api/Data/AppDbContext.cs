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
    public DbSet<BuoiHoc> BuoiHoc => Set<BuoiHoc>();
    public DbSet<DiemDanh> DiemDanh => Set<DiemDanh>();
    public DbSet<KetQuaBuoiHoc> KetQuaBuoiHoc => Set<KetQuaBuoiHoc>();
    public DbSet<LoaiLoi> LoaiLoi => Set<LoaiLoi>();
    public DbSet<LoiBuoiHoc> LoiBuoiHoc => Set<LoiBuoiHoc>();
    public DbSet<Chuong> Chuong => Set<Chuong>();
    public DbSet<BaiKscl> BaiKscl => Set<BaiKscl>();
    public DbSet<DiemKscl> DiemKscl => Set<DiemKscl>();
    public DbSet<SoHocTap> SoHocTap => Set<SoHocTap>();
    public DbSet<ChiTietSoHocTap> ChiTietSoHocTap => Set<ChiTietSoHocTap>();
    public DbSet<GiamHocPhi> GiamHocPhi => Set<GiamHocPhi>();
    public DbSet<PhieuHocPhi> PhieuHocPhi => Set<PhieuHocPhi>();
    public DbSet<ChiTietHocPhi> ChiTietHocPhi => Set<ChiTietHocPhi>();
    public DbSet<ThanhToan> ThanhToan => Set<ThanhToan>();
    public DbSet<HoanHocPhi> HoanHocPhi => Set<HoanHocPhi>();
    public DbSet<ChamCong> ChamCong => Set<ChamCong>();
    public DbSet<MucLuong> MucLuong => Set<MucLuong>();
    public DbSet<KyLuong> KyLuong => Set<KyLuong>();
    public DbSet<BangLuong> BangLuong => Set<BangLuong>();
    public DbSet<ChiTietLuong> ChiTietLuong => Set<ChiTietLuong>();
    public DbSet<CanhBao> CanhBao => Set<CanhBao>();
    public DbSet<HoiDapAi> HoiDapAi => Set<HoiDapAi>();
    public DbSet<NhanXetAi> NhanXetAi => Set<NhanXetAi>();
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
            foreach (var cot in bang.GetProperties().ToList())
            {
                var kieu = Nullable.GetUnderlyingType(cot.ClrType) ?? cot.ClrType;
                if (!kieu.IsEnum) continue;
                var tenCot = cot.GetColumnName();
                var giaTri = string.Join(", ", Enum.GetNames(kieu).Select(g => $"'{g}'"));
                model.Entity(bang.ClrType).Property(cot.Name).HasConversion<string>()
                    .HasMaxLength(kieu == typeof(QuanHe) ? 10 : 20);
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
        model.Entity<BuoiHoc>().HasIndex(x => new { x.LopHocId, x.Ngay, x.GioBatDau }).IsUnique();
        model.Entity<DiemDanh>().HasIndex(x => new { x.BuoiHocId, x.HocSinhId }).IsUnique();
        model.Entity<LoaiLoi>().HasIndex(x => x.MaLoi).IsUnique();
        model.Entity<Chuong>().HasIndex(x => new { x.MonHocId, x.Khoi, x.ThuTu }).IsUnique();
        model.Entity<BaiKscl>().HasIndex(x => new { x.LopHocId, x.ChuongId, x.LanThi }).IsUnique();
        model.Entity<DiemKscl>().HasIndex(x => new { x.BaiKsclId, x.HocSinhId }).IsUnique();
        model.Entity<SoHocTap>().HasIndex(x => new { x.LopHocId, x.Thang, x.Nam }).IsUnique();
        model.Entity<ChiTietSoHocTap>().HasIndex(x => new { x.SoHocTapId, x.HocSinhId }).IsUnique();
        model.Entity<PhieuHocPhi>().HasIndex(x => x.SoPhieu).IsUnique();
        model.Entity<PhieuHocPhi>().HasIndex(x => new { x.HocSinhId, x.CoSoId, x.Thang, x.Nam, x.Loai }).IsUnique();
        model.Entity<ChiTietHocPhi>().HasIndex(x => new { x.PhieuHocPhiId, x.LopHocId, x.DonGia }).IsUnique();
        model.Entity<HoanHocPhi>().HasIndex(x => new { x.PhieuHocPhiId, x.LopHocId, x.DonGia }).IsUnique();
        model.Entity<BangGia>().HasIndex(x => new { x.LoaiPhi, x.SiSoTu, x.ApDungTu }).IsUnique();
        model.Entity<ChamCong>().HasIndex(x => new { x.BuoiHocId, x.NhanSuId, x.Loai, x.Ngay }).IsUnique();
        model.Entity<MucLuong>().HasIndex(x => new { x.NhanSuId, x.LopHocId, x.Loai, x.ApDungTu }).IsUnique();
        model.Entity<KyLuong>().HasIndex(x => new { x.CoSoId, x.Thang, x.Nam }).IsUnique();
        model.Entity<BangLuong>().HasIndex(x => new { x.KyLuongId, x.NhanSuId }).IsUnique();
        model.Entity<ChiTietLuong>().HasIndex(x => new { x.BangLuongId, x.LopHocId, x.Loai, x.DonGia }).IsUnique();

        // Mỗi học sinh chỉ có một khoản cọc chưa trả.
        model.Entity<DatCoc>().HasIndex(x => x.HocSinhId, "ux_dat_coc")
            .IsUnique().HasFilter("ngay_tra IS NULL");
        // Một môn đăng ký không được xếp hai lần vào cùng một lớp đang học.
        model.Entity<XepLop>().HasIndex(x => new { x.DangKyHocId, x.LopHocId }, "ux_xep_lop")
            .IsUnique().HasFilter("ngay_ket_thuc IS NULL");

        // Mỗi chỗ thiếu chỉ có một cảnh báo chưa xử lý, mỗi tháng chỉ có một nhận xét cho cả lớp.
        model.Entity<CanhBao>().HasIndex(x => new { x.Loai, x.BuoiHocId, x.BaiKsclId, x.SoHocTapId, x.HocSinhId }, "ux_canh_bao")
            .IsUnique().AreNullsDistinct(false).HasFilter("trang_thai = 'ChuaXuLy'");
        model.Entity<NhanXetAi>().HasIndex(x => new { x.LopHocId, x.HocSinhId, x.Thang, x.Nam }).IsUnique().AreNullsDistinct(false);

        // Chỉ mục phục vụ tìm kiếm.
        model.Entity<DatCoc>().HasIndex(x => x.HocSinhId);
        model.Entity<XepLop>().HasIndex(x => x.DangKyHocId);
        model.Entity<HocSinh>().HasIndex(x => x.HoTen);
        model.Entity<PhuHuynh>().HasIndex(x => x.SoDienThoai);
        model.Entity<ChamCong>().HasIndex(x => x.Ngay);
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
        model.Entity<BuoiHoc>().ToTable(t =>
            t.HasCheckConstraint("ck_buoi_hoc_gio", "gio_ket_thuc > gio_bat_dau"));
        model.Entity<DiemDanh>().ToTable(t =>
            t.HasCheckConstraint("ck_diem_danh_hoc_bu", "trang_thai <> 'HocBu' OR nguoi_day_bu_id IS NOT NULL"));
        model.Entity<KetQuaBuoiHoc>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_ket_qua_buoi_hoc_diem", "diem_kiem_tra BETWEEN 0 AND 10");
            t.HasCheckConstraint("ck_ket_qua_buoi_hoc_khong_kiem_tra", "NOT khong_kiem_tra OR diem_kiem_tra IS NULL");
        });
        model.Entity<Chuong>().ToTable(t => t.HasCheckConstraint("ck_chuong_khoi", "khoi BETWEEN 1 AND 12"));
        model.Entity<BaiKscl>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_bai_kscl_lan_thi", "lan_thi >= 1");
            t.HasCheckConstraint("ck_bai_kscl_diem_qua", "diem_qua BETWEEN 0 AND 10");
        });
        model.Entity<DiemKscl>().ToTable(t => t.HasCheckConstraint("ck_diem_kscl_diem", "diem BETWEEN 0 AND 10"));
        model.Entity<SoHocTap>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_so_hoc_tap_thang", "thang BETWEEN 1 AND 12");
            t.HasCheckConstraint("ck_so_hoc_tap_nam", "nam BETWEEN 2020 AND 2100");
            t.HasCheckConstraint("ck_so_hoc_tap_chot",
                "trang_thai <> 'DaChot' OR (nguoi_chot_id IS NOT NULL AND ngay_chot IS NOT NULL)");
        });
        model.Entity<ChiTietSoHocTap>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_chi_tiet_so_hoc_tap_diem", "diem_trung_binh BETWEEN 0 AND 10");
            t.HasCheckConstraint("ck_chi_tiet_so_hoc_tap_nghi", "so_buoi_nghi >= 0");
            t.HasCheckConstraint("ck_chi_tiet_so_hoc_tap_loi", "so_loi >= 0");
            t.HasCheckConstraint("ck_chi_tiet_so_hoc_tap_loi_dac_biet", "so_loi_dac_biet >= 0");
            t.HasCheckConstraint("ck_chi_tiet_so_hoc_tap_xep_hang", "xep_hang >= 1");
        });
        model.Entity<GiamHocPhi>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_giam_hoc_phi_phan_tram", "phan_tram BETWEEN 1 AND 100");
            t.HasCheckConstraint("ck_giam_hoc_phi_mien", "loai = 'KhuyenHoc' OR phan_tram = 100");
            t.HasCheckConstraint("ck_giam_hoc_phi_ngay", "den_ngay IS NULL OR den_ngay >= tu_ngay");
        });
        model.Entity<PhieuHocPhi>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_phieu_hoc_phi_thang", "thang BETWEEN 1 AND 12");
            t.HasCheckConstraint("ck_phieu_hoc_phi_nam", "nam BETWEEN 2020 AND 2100");
            t.HasCheckConstraint("ck_phieu_hoc_phi_dieu_chinh", "dieu_chinh = 0 OR ly_do_dieu_chinh IS NOT NULL");
        });
        model.Entity<ChiTietHocPhi>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_chi_tiet_hoc_phi_so_buoi", "so_buoi >= 0");
            t.HasCheckConstraint("ck_chi_tiet_hoc_phi_don_gia", "don_gia >= 0");
            t.HasCheckConstraint("ck_chi_tiet_hoc_phi_giam", "phan_tram_giam BETWEEN 0 AND 100");
            t.HasCheckConstraint("ck_chi_tiet_hoc_phi_giay", "tien_giay_kiem_tra >= 0");
        });
        model.Entity<ThanhToan>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_thanh_toan_so_tien", "so_tien > 0");
            t.HasCheckConstraint("ck_thanh_toan_tru_coc", "(hinh_thuc = 'TruCoc') = (dat_coc_id IS NOT NULL)");
            t.HasCheckConstraint("ck_thanh_toan_tru_hoan_phi", "(hinh_thuc = 'TruHoanPhi') = (hoan_hoc_phi_id IS NOT NULL)");
        });
        model.Entity<HoanHocPhi>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_hoan_hoc_phi_so_buoi", "so_buoi > 0");
            t.HasCheckConstraint("ck_hoan_hoc_phi_don_gia", "don_gia > 0");
            t.HasCheckConstraint("ck_hoan_hoc_phi_so_tien", "so_tien > 0");
            t.HasCheckConstraint("ck_hoan_hoc_phi_tich", "so_tien = so_buoi * don_gia");
            t.HasCheckConstraint("ck_hoan_hoc_phi_so_tien_tra", "so_tien_tra >= 0");
            t.HasCheckConstraint("ck_hoan_hoc_phi_tra_khong_qua", "so_tien_tra <= so_tien");
        });
        model.Entity<ChamCong>().ToTable(t =>
            t.HasCheckConstraint("ck_cham_cong_bao_sai", "NOT cho_xu_ly OR bao_sai IS NOT NULL"));
        model.Entity<MucLuong>().ToTable(t =>
            t.HasCheckConstraint("ck_muc_luong_don_gia", "don_gia >= 0"));
        model.Entity<KyLuong>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_ky_luong_thang", "thang BETWEEN 1 AND 12");
            t.HasCheckConstraint("ck_ky_luong_nam", "nam BETWEEN 2020 AND 2100");
            t.HasCheckConstraint("ck_ky_luong_duyet",
                "trang_thai = 'DangChamCong' OR (nguoi_duyet_id IS NOT NULL AND ngay_duyet IS NOT NULL)");
            t.HasCheckConstraint("ck_ky_luong_chot",
                "trang_thai <> 'DaChot' OR (nguoi_chot_id IS NOT NULL AND ngay_chot IS NOT NULL)");
        });
        model.Entity<BangLuong>().ToTable(t =>
            t.HasCheckConstraint("ck_bang_luong_dieu_chinh", "dieu_chinh = 0 OR ly_do_dieu_chinh IS NOT NULL"));
        model.Entity<ChiTietLuong>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_chi_tiet_luong_so_buoi", "so_buoi > 0");
            t.HasCheckConstraint("ck_chi_tiet_luong_don_gia", "don_gia >= 0");
        });
        model.Entity<CanhBao>().ToTable(t => t.HasCheckConstraint("ck_canh_bao_mot_doi_tuong",
            "num_nonnulls(buoi_hoc_id, bai_kscl_id, so_hoc_tap_id, hoc_sinh_id) = 1"));
        model.Entity<NhanXetAi>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_nhan_xet_ai_thang", "thang BETWEEN 1 AND 12");
            t.HasCheckConstraint("ck_nhan_xet_ai_nam", "nam BETWEEN 2020 AND 2100");
        });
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
        model.Entity<BuoiHoc>().Property(x => x.CoKiemTra).HasDefaultValue(true);
        model.Entity<BuoiHoc>().Property(x => x.TrangThai).HasDefaultValue(TrangThaiBuoi.ChuaHoc);
        model.Entity<KetQuaBuoiHoc>().Property(x => x.KhongKiemTra).HasDefaultValue(false);
        model.Entity<LoaiLoi>().Property(x => x.LaLoiDacBiet).HasDefaultValue(false);
        model.Entity<SoHocTap>().Property(x => x.TrangThai).HasDefaultValue(TrangThaiSo.DangLap);
        model.Entity<ChiTietSoHocTap>(b =>
        {
            b.Property(x => x.SoBuoiNghi).HasDefaultValue((short)0);
            b.Property(x => x.SoLoi).HasDefaultValue((short)0);
            b.Property(x => x.SoLoiDacBiet).HasDefaultValue((short)0);
            b.Property(x => x.TangCuong).HasDefaultValue(false);
        });
        model.Entity<PhieuHocPhi>(b =>
        {
            b.Property(x => x.Loai).HasDefaultValue(LoaiPhieu.HangThang);
            b.Property(x => x.MatKhuyenHoc).HasDefaultValue(false);
            b.Property(x => x.DieuChinh).HasDefaultValue(0m);
            b.Property(x => x.TrangThai).HasDefaultValue(TrangThaiPhieu.ChuaNop);
        });
        model.Entity<ChiTietHocPhi>().Property(x => x.PhanTramGiam).HasDefaultValue((short)0);
        model.Entity<ChiTietHocPhi>().Property(x => x.TienGiayKiemTra).HasDefaultValue(0m);
        model.Entity<HoanHocPhi>().Property(x => x.SoTienTra).HasDefaultValue(0m);
        model.Entity<ChamCong>().Property(x => x.DuocTinh).HasDefaultValue(true);
        model.Entity<ChamCong>().Property(x => x.ChoXuLy).HasDefaultValue(false);
        model.Entity<KyLuong>().Property(x => x.TrangThai).HasDefaultValue(TrangThaiKyLuong.DangChamCong);
        model.Entity<BangLuong>().Property(x => x.DieuChinh).HasDefaultValue(0m);
        model.Entity<CanhBao>().Property(x => x.TrangThai).HasDefaultValue(TrangThaiCanhBao.ChuaXuLy);
        model.Entity<CanhBao>().Property(x => x.NgayTao).HasDefaultValueSql("now()");
        model.Entity<HoiDapAi>().Property(x => x.ThoiGian).HasDefaultValueSql("now()");
        model.Entity<NhanXetAi>().Property(x => x.CanChuY).HasDefaultValue(false);
        model.Entity<NhanXetAi>().Property(x => x.ThoiGian).HasDefaultValueSql("now()");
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

            var giaTriMoi = cotBiSua.ToDictionary(p => p.Metadata.GetColumnName(), p => p.CurrentValue);
            if (dong.Entity.LyDoSua != null) giaTriMoi["ly_do_sua"] = dong.Entity.LyDoSua;

            NhatKyThayDoi.Add(new NhatKyThayDoi
            {
                TenBang = dong.Metadata.GetTableName()!,
                BanGhiId = dong.Entity.Id,
                GiaTriCu = JsonSerializer.Serialize(
                    cotBiSua.ToDictionary(p => p.Metadata.GetColumnName(), p => p.OriginalValue), JsonNhatKy),
                GiaTriMoi = JsonSerializer.Serialize(giaTriMoi, JsonNhatKy),
                NguoiSuaId = nguoiDung.IdHoacNull
            });
        }
    }
}
