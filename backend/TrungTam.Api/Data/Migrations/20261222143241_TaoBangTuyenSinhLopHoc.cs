using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TrungTam.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class TaoBangTuyenSinhLopHoc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "ma_hs_seq");

            migrationBuilder.CreateTable(
                name: "bang_gia",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    loai_phi = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    si_so_tu = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    si_so_den = table.Column<short>(type: "smallint", nullable: true),
                    don_gia = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    ap_dung_tu = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bang_gia", x => x.id);
                    table.CheckConstraint("ck_bang_gia_don_gia", "don_gia >= 0");
                    table.CheckConstraint("ck_bang_gia_loai_phi", "loai_phi IN ('ChinhKhoa', 'PhanHoa', 'HocDuoi', 'GiayKiemTra', 'DatCoc')");
                });

            migrationBuilder.CreateTable(
                name: "co_so",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ma_co_so = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ten_co_so = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    dia_chi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    so_dien_thoai = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_co_so", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "mon_hoc",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ma_mon = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ten_mon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mon_hoc", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "nhan_su",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ho_ten = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    so_dien_thoai = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    ten_dang_nhap = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    mat_khau = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    phai_doi_mat_khau = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "HoatDong")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nhan_su", x => x.id);
                    table.CheckConstraint("ck_nhan_su_trang_thai", "trang_thai IN ('HoatDong', 'DaKhoa')");
                });

            migrationBuilder.CreateTable(
                name: "phu_huynh",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ho_ten = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    so_dien_thoai = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_phu_huynh", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "vai_tro",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ma_vai_tro = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ten_vai_tro = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vai_tro", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "hoc_sinh",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ma_hs = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'HS' || lpad(nextval('ma_hs_seq')::text, 5, '0')"),
                    ho_ten = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    truong = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    khoi = table.Column<short>(type: "smallint", nullable: false),
                    dia_chi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    co_so_id = table.Column<int>(type: "integer", nullable: false),
                    ngay_dang_ky = table.Column<DateOnly>(type: "date", nullable: false),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChoXepLop"),
                    ghi_chu = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hoc_sinh", x => x.id);
                    table.CheckConstraint("ck_hoc_sinh_khoi", "khoi BETWEEN 1 AND 12");
                    table.CheckConstraint("ck_hoc_sinh_trang_thai", "trang_thai IN ('ChoXepLop', 'DangHoc', 'TamNghi', 'NghiHan', 'ChuyenCoSo')");
                    table.ForeignKey(
                        name: "fk_hoc_sinh_co_so_co_so_id",
                        column: x => x.co_so_id,
                        principalTable: "co_so",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lop_hoc",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ma_lop = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ten_lop = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    co_so_id = table.Column<int>(type: "integer", nullable: false),
                    mon_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    khoi = table.Column<short>(type: "smallint", nullable: false),
                    nam_hoc = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    hinh_thuc = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChinhKhoa"),
                    si_so_toi_da = table.Column<short>(type: "smallint", nullable: false),
                    diem_chuan = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false),
                    diem_qua_kscl = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false),
                    don_gia = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: true),
                    ngay_khai_giang = table.Column<DateOnly>(type: "date", nullable: false),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "DangMo")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lop_hoc", x => x.id);
                    table.CheckConstraint("ck_lop_hoc_co_don_gia", "hinh_thuc = 'HocDuoi' OR don_gia IS NOT NULL");
                    table.CheckConstraint("ck_lop_hoc_diem_chuan", "diem_chuan BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_lop_hoc_diem_qua_kscl", "diem_qua_kscl BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_lop_hoc_don_gia", "don_gia >= 0");
                    table.CheckConstraint("ck_lop_hoc_hinh_thuc", "hinh_thuc IN ('ChinhKhoa', 'PhanHoa', 'TangCuong', 'HocDuoi')");
                    table.CheckConstraint("ck_lop_hoc_khoi", "khoi BETWEEN 1 AND 12");
                    table.CheckConstraint("ck_lop_hoc_si_so_toi_da", "si_so_toi_da > 0");
                    table.CheckConstraint("ck_lop_hoc_trang_thai", "trang_thai IN ('DangMo', 'DaDong')");
                    table.ForeignKey(
                        name: "fk_lop_hoc_co_so_co_so_id",
                        column: x => x.co_so_id,
                        principalTable: "co_so",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lop_hoc_mon_hoc_mon_hoc_id",
                        column: x => x.mon_hoc_id,
                        principalTable: "mon_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "nhat_ky_thay_doi",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ten_bang = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ban_ghi_id = table.Column<int>(type: "integer", nullable: false),
                    gia_tri_cu = table.Column<string>(type: "jsonb", nullable: true),
                    gia_tri_moi = table.Column<string>(type: "jsonb", nullable: true),
                    nguoi_sua_id = table.Column<int>(type: "integer", nullable: true),
                    thoi_gian = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nhat_ky_thay_doi", x => x.id);
                    table.ForeignKey(
                        name: "fk_nhat_ky_thay_doi_nhan_su_nguoi_sua_id",
                        column: x => x.nguoi_sua_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "nhan_su_vai_tro",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nhan_su_id = table.Column<int>(type: "integer", nullable: false),
                    vai_tro_id = table.Column<int>(type: "integer", nullable: false),
                    co_so_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nhan_su_vai_tro", x => x.id);
                    table.ForeignKey(
                        name: "fk_nhan_su_vai_tro_co_so_co_so_id",
                        column: x => x.co_so_id,
                        principalTable: "co_so",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_nhan_su_vai_tro_nhan_su_nhan_su_id",
                        column: x => x.nhan_su_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_nhan_su_vai_tro_vai_tro_vai_tro_id",
                        column: x => x.vai_tro_id,
                        principalTable: "vai_tro",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dang_ky_hoc",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: false),
                    mon_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    ngay_dang_ky = table.Column<DateOnly>(type: "date", nullable: false),
                    diem_dau_vao = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "DangKy")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dang_ky_hoc", x => x.id);
                    table.CheckConstraint("ck_dang_ky_hoc_diem", "diem_dau_vao BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_dang_ky_hoc_trang_thai", "trang_thai IN ('DangKy', 'DaDung')");
                    table.ForeignKey(
                        name: "fk_dang_ky_hoc_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_dang_ky_hoc_mon_hoc_mon_hoc_id",
                        column: x => x.mon_hoc_id,
                        principalTable: "mon_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dat_coc",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: false),
                    so_tien = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    ngay_nop = table.Column<DateOnly>(type: "date", nullable: false),
                    hinh_thuc = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    nguoi_thu_id = table.Column<int>(type: "integer", nullable: false),
                    ngay_tra = table.Column<DateOnly>(type: "date", nullable: true),
                    so_tien_tra = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dat_coc", x => x.id);
                    table.CheckConstraint("ck_dat_coc_hinh_thuc", "hinh_thuc IN ('TienMat', 'ChuyenKhoan')");
                    table.CheckConstraint("ck_dat_coc_so_tien", "so_tien > 0");
                    table.CheckConstraint("ck_dat_coc_so_tien_tra", "so_tien_tra BETWEEN 0 AND so_tien");
                    table.CheckConstraint("ck_dat_coc_tra", "(ngay_tra IS NULL) = (so_tien_tra IS NULL)");
                    table.ForeignKey(
                        name: "fk_dat_coc_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_dat_coc_nhan_su_nguoi_thu_id",
                        column: x => x.nguoi_thu_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hoc_sinh_phu_huynh",
                columns: table => new
                {
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: false),
                    phu_huynh_id = table.Column<int>(type: "integer", nullable: false),
                    quan_he = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hoc_sinh_phu_huynh", x => new { x.hoc_sinh_id, x.phu_huynh_id });
                    table.CheckConstraint("ck_hoc_sinh_phu_huynh_quan_he", "quan_he IN ('Bo', 'Me', 'Khac')");
                    table.ForeignKey(
                        name: "fk_hoc_sinh_phu_huynh_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hoc_sinh_phu_huynh_phu_huynh_phu_huynh_id",
                        column: x => x.phu_huynh_id,
                        principalTable: "phu_huynh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lich_su_trang_thai",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: false),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    co_so_id = table.Column<int>(type: "integer", nullable: false),
                    ngay_ap_dung = table.Column<DateOnly>(type: "date", nullable: false),
                    ly_do = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    nguoi_cap_nhat_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lich_su_trang_thai", x => x.id);
                    table.CheckConstraint("ck_lich_su_trang_thai_trang_thai", "trang_thai IN ('ChoXepLop', 'DangHoc', 'TamNghi', 'NghiHan', 'ChuyenCoSo')");
                    table.ForeignKey(
                        name: "fk_lich_su_trang_thai_co_so_co_so_id",
                        column: x => x.co_so_id,
                        principalTable: "co_so",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lich_su_trang_thai_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lich_su_trang_thai_nhan_su_nguoi_cap_nhat_id",
                        column: x => x.nguoi_cap_nhat_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lich_hoc",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    thu = table.Column<short>(type: "smallint", nullable: false),
                    gio_bat_dau = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    gio_ket_thuc = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    phong = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lich_hoc", x => x.id);
                    table.CheckConstraint("ck_lich_hoc_gio", "gio_ket_thuc > gio_bat_dau");
                    table.CheckConstraint("ck_lich_hoc_thu", "thu BETWEEN 2 AND 8");
                    table.ForeignKey(
                        name: "fk_lich_hoc_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "phan_cong",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    nhan_su_id = table.Column<int>(type: "integer", nullable: false),
                    nhiem_vu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tu_ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    den_ngay = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_phan_cong", x => x.id);
                    table.CheckConstraint("ck_phan_cong_ngay", "den_ngay IS NULL OR den_ngay >= tu_ngay");
                    table.CheckConstraint("ck_phan_cong_nhiem_vu", "nhiem_vu IN ('GiaoVienChinh', 'GiaoVienDayThay', 'QuanSinh')");
                    table.ForeignKey(
                        name: "fk_phan_cong_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_phan_cong_nhan_su_nhan_su_id",
                        column: x => x.nhan_su_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "xep_lop",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    dang_ky_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    loai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "HocChinh"),
                    ngay_bat_dau = table.Column<DateOnly>(type: "date", nullable: false),
                    ngay_ket_thuc = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_xep_lop", x => x.id);
                    table.CheckConstraint("ck_xep_lop_loai", "loai IN ('HocChinh', 'HocDuoi')");
                    table.CheckConstraint("ck_xep_lop_ngay", "ngay_ket_thuc IS NULL OR ngay_ket_thuc >= ngay_bat_dau");
                    table.ForeignKey(
                        name: "fk_xep_lop_dang_ky_hoc_dang_ky_hoc_id",
                        column: x => x.dang_ky_hoc_id,
                        principalTable: "dang_ky_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_xep_lop_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "bang_gia",
                columns: new[] { "id", "ap_dung_tu", "don_gia", "loai_phi", "si_so_den", "si_so_tu" },
                values: new object[,]
                {
                    { 1, new DateOnly(2026, 6, 1), 50000m, "ChinhKhoa", null, (short)1 },
                    { 2, new DateOnly(2026, 6, 1), 120000m, "PhanHoa", (short)15, (short)1 },
                    { 3, new DateOnly(2026, 6, 1), 120000m, "HocDuoi", (short)1, (short)1 },
                    { 4, new DateOnly(2026, 6, 1), 100000m, "HocDuoi", (short)3, (short)2 },
                    { 5, new DateOnly(2026, 6, 1), 80000m, "HocDuoi", (short)5, (short)4 },
                    { 6, new DateOnly(2026, 6, 1), 60000m, "HocDuoi", null, (short)6 },
                    { 7, new DateOnly(2026, 6, 1), 10000m, "GiayKiemTra", null, (short)1 },
                    { 8, new DateOnly(2026, 6, 1), 1000000m, "DatCoc", null, (short)1 }
                });

            migrationBuilder.InsertData(
                table: "mon_hoc",
                columns: new[] { "id", "ma_mon", "ten_mon" },
                values: new object[,]
                {
                    { 1, "TOAN", "Toán" },
                    { 2, "VAN", "Ngữ văn" },
                    { 3, "ANH", "Tiếng Anh" },
                    { 4, "LY", "Vật lý" },
                    { 5, "HOA", "Hóa học" },
                    { 6, "SINH", "Sinh học" }
                });

            migrationBuilder.InsertData(
                table: "vai_tro",
                columns: new[] { "id", "ma_vai_tro", "ten_vai_tro" },
                values: new object[,]
                {
                    { 1, "QLTT", "Quản lý trung tâm" },
                    { 2, "QLCS", "Quản lý cơ sở" },
                    { 3, "GV", "Giáo viên" },
                    { 4, "QS", "Quản sinh" },
                    { 5, "KT", "Kế toán" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_bang_gia_loai_phi_si_so_tu_ap_dung_tu",
                table: "bang_gia",
                columns: new[] { "loai_phi", "si_so_tu", "ap_dung_tu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_co_so_ma_co_so",
                table: "co_so",
                column: "ma_co_so",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_dang_ky_hoc_hoc_sinh_id_mon_hoc_id",
                table: "dang_ky_hoc",
                columns: new[] { "hoc_sinh_id", "mon_hoc_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_dang_ky_hoc_mon_hoc_id",
                table: "dang_ky_hoc",
                column: "mon_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_dat_coc_hoc_sinh_id",
                table: "dat_coc",
                column: "hoc_sinh_id");

            migrationBuilder.CreateIndex(
                name: "ix_dat_coc_hoc_sinh_id1",
                table: "dat_coc",
                column: "hoc_sinh_id",
                unique: true,
                filter: "ngay_tra IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_dat_coc_nguoi_thu_id",
                table: "dat_coc",
                column: "nguoi_thu_id");

            migrationBuilder.CreateIndex(
                name: "ix_hoc_sinh_co_so_id",
                table: "hoc_sinh",
                column: "co_so_id");

            migrationBuilder.CreateIndex(
                name: "ix_hoc_sinh_ho_ten",
                table: "hoc_sinh",
                column: "ho_ten");

            migrationBuilder.CreateIndex(
                name: "ix_hoc_sinh_ma_hs",
                table: "hoc_sinh",
                column: "ma_hs",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hoc_sinh_phu_huynh_phu_huynh_id",
                table: "hoc_sinh_phu_huynh",
                column: "phu_huynh_id");

            migrationBuilder.CreateIndex(
                name: "ix_lich_hoc_lop_hoc_id_thu_gio_bat_dau",
                table: "lich_hoc",
                columns: new[] { "lop_hoc_id", "thu", "gio_bat_dau" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lich_su_trang_thai_co_so_id",
                table: "lich_su_trang_thai",
                column: "co_so_id");

            migrationBuilder.CreateIndex(
                name: "ix_lich_su_trang_thai_hoc_sinh_id",
                table: "lich_su_trang_thai",
                column: "hoc_sinh_id");

            migrationBuilder.CreateIndex(
                name: "ix_lich_su_trang_thai_nguoi_cap_nhat_id",
                table: "lich_su_trang_thai",
                column: "nguoi_cap_nhat_id");

            migrationBuilder.CreateIndex(
                name: "ix_lop_hoc_co_so_id",
                table: "lop_hoc",
                column: "co_so_id");

            migrationBuilder.CreateIndex(
                name: "ix_lop_hoc_ma_lop",
                table: "lop_hoc",
                column: "ma_lop",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lop_hoc_mon_hoc_id",
                table: "lop_hoc",
                column: "mon_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_mon_hoc_ma_mon",
                table: "mon_hoc",
                column: "ma_mon",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_nhan_su_ten_dang_nhap",
                table: "nhan_su",
                column: "ten_dang_nhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_nhan_su_vai_tro_co_so_id",
                table: "nhan_su_vai_tro",
                column: "co_so_id");

            migrationBuilder.CreateIndex(
                name: "ix_nhan_su_vai_tro_nhan_su_id_vai_tro_id_co_so_id",
                table: "nhan_su_vai_tro",
                columns: new[] { "nhan_su_id", "vai_tro_id", "co_so_id" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_nhan_su_vai_tro_vai_tro_id",
                table: "nhan_su_vai_tro",
                column: "vai_tro_id");

            migrationBuilder.CreateIndex(
                name: "ix_nhat_ky_thay_doi_nguoi_sua_id",
                table: "nhat_ky_thay_doi",
                column: "nguoi_sua_id");

            migrationBuilder.CreateIndex(
                name: "ix_nhat_ky_thay_doi_ten_bang_ban_ghi_id",
                table: "nhat_ky_thay_doi",
                columns: new[] { "ten_bang", "ban_ghi_id" });

            migrationBuilder.CreateIndex(
                name: "ix_phan_cong_lop_hoc_id_nhan_su_id_nhiem_vu_tu_ngay",
                table: "phan_cong",
                columns: new[] { "lop_hoc_id", "nhan_su_id", "nhiem_vu", "tu_ngay" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_phan_cong_nhan_su_id",
                table: "phan_cong",
                column: "nhan_su_id");

            migrationBuilder.CreateIndex(
                name: "ix_phu_huynh_so_dien_thoai",
                table: "phu_huynh",
                column: "so_dien_thoai");

            migrationBuilder.CreateIndex(
                name: "ix_vai_tro_ma_vai_tro",
                table: "vai_tro",
                column: "ma_vai_tro",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_xep_lop_dang_ky_hoc_id",
                table: "xep_lop",
                column: "dang_ky_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_xep_lop_dang_ky_hoc_id_lop_hoc_id",
                table: "xep_lop",
                columns: new[] { "dang_ky_hoc_id", "lop_hoc_id" },
                unique: true,
                filter: "ngay_ket_thuc IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_xep_lop_lop_hoc_id",
                table: "xep_lop",
                column: "lop_hoc_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bang_gia");

            migrationBuilder.DropTable(
                name: "dat_coc");

            migrationBuilder.DropTable(
                name: "hoc_sinh_phu_huynh");

            migrationBuilder.DropTable(
                name: "lich_hoc");

            migrationBuilder.DropTable(
                name: "lich_su_trang_thai");

            migrationBuilder.DropTable(
                name: "nhan_su_vai_tro");

            migrationBuilder.DropTable(
                name: "nhat_ky_thay_doi");

            migrationBuilder.DropTable(
                name: "phan_cong");

            migrationBuilder.DropTable(
                name: "xep_lop");

            migrationBuilder.DropTable(
                name: "phu_huynh");

            migrationBuilder.DropTable(
                name: "vai_tro");

            migrationBuilder.DropTable(
                name: "nhan_su");

            migrationBuilder.DropTable(
                name: "dang_ky_hoc");

            migrationBuilder.DropTable(
                name: "lop_hoc");

            migrationBuilder.DropTable(
                name: "hoc_sinh");

            migrationBuilder.DropTable(
                name: "mon_hoc");

            migrationBuilder.DropTable(
                name: "co_so");

            migrationBuilder.DropSequence(
                name: "ma_hs_seq");
        }
    }
}
