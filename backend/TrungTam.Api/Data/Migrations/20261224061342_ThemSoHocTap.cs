using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TrungTam.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ThemSoHocTap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "buoi_hoc",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    gio_bat_dau = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    gio_ket_thuc = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    phong = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    co_kiem_tra = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChuaHoc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_buoi_hoc", x => x.id);
                    table.CheckConstraint("ck_buoi_hoc_gio", "gio_ket_thuc > gio_bat_dau");
                    table.CheckConstraint("ck_buoi_hoc_trang_thai", "trang_thai IN ('ChuaHoc', 'DaHoc', 'DaHuy')");
                    table.ForeignKey(
                        name: "fk_buoi_hoc_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "chuong",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    mon_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    khoi = table.Column<short>(type: "smallint", nullable: false),
                    thu_tu = table.Column<short>(type: "smallint", nullable: false),
                    ten_chuong = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chuong", x => x.id);
                    table.CheckConstraint("ck_chuong_khoi", "khoi BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "fk_chuong_mon_hoc_mon_hoc_id",
                        column: x => x.mon_hoc_id,
                        principalTable: "mon_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loai_loi",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ma_loi = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ten_loi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    la_loi_dac_biet = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_loai_loi", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "so_hoc_tap",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    thang = table.Column<short>(type: "smallint", nullable: false),
                    nam = table.Column<short>(type: "smallint", nullable: false),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "DangLap"),
                    nguoi_chot_id = table.Column<int>(type: "integer", nullable: true),
                    ngay_chot = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_so_hoc_tap", x => x.id);
                    table.CheckConstraint("ck_so_hoc_tap_chot", "trang_thai <> 'DaChot' OR (nguoi_chot_id IS NOT NULL AND ngay_chot IS NOT NULL)");
                    table.CheckConstraint("ck_so_hoc_tap_nam", "nam BETWEEN 2020 AND 2100");
                    table.CheckConstraint("ck_so_hoc_tap_thang", "thang BETWEEN 1 AND 12");
                    table.CheckConstraint("ck_so_hoc_tap_trang_thai", "trang_thai IN ('DangLap', 'DaChot')");
                    table.ForeignKey(
                        name: "fk_so_hoc_tap_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_so_hoc_tap_nhan_su_nguoi_chot_id",
                        column: x => x.nguoi_chot_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "diem_danh",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    buoi_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: false),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ly_do_nghi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ngay_hoc_bu = table.Column<DateOnly>(type: "date", nullable: true),
                    nguoi_day_bu_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_diem_danh", x => x.id);
                    table.CheckConstraint("ck_diem_danh_hoc_bu", "trang_thai <> 'HocBu' OR nguoi_day_bu_id IS NOT NULL");
                    table.CheckConstraint("ck_diem_danh_trang_thai", "trang_thai IN ('CoMat', 'Nghi', 'HocBu')");
                    table.ForeignKey(
                        name: "fk_diem_danh_buoi_hoc_buoi_hoc_id",
                        column: x => x.buoi_hoc_id,
                        principalTable: "buoi_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_diem_danh_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_diem_danh_nhan_su_nguoi_day_bu_id",
                        column: x => x.nguoi_day_bu_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bai_kscl",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    chuong_id = table.Column<int>(type: "integer", nullable: false),
                    lan_thi = table.Column<short>(type: "smallint", nullable: false),
                    ngay_thi = table.Column<DateOnly>(type: "date", nullable: false),
                    diem_qua = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bai_kscl", x => x.id);
                    table.CheckConstraint("ck_bai_kscl_diem_qua", "diem_qua BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_bai_kscl_lan_thi", "lan_thi >= 1");
                    table.ForeignKey(
                        name: "fk_bai_kscl_chuong_chuong_id",
                        column: x => x.chuong_id,
                        principalTable: "chuong",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_bai_kscl_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "chi_tiet_so_hoc_tap",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    so_hoc_tap_id = table.Column<int>(type: "integer", nullable: false),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: false),
                    diem_trung_binh = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    so_buoi_nghi = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    so_loi = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    so_loi_dac_biet = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    xep_hang = table.Column<short>(type: "smallint", nullable: true),
                    muc_tiep_thu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    tang_cuong = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    nhan_xet = table.Column<string>(type: "text", nullable: true),
                    giai_phap = table.Column<string>(type: "text", nullable: true),
                    nguoi_trao_doi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ngay_trao_doi = table.Column<DateOnly>(type: "date", nullable: true),
                    noi_dung_trao_doi = table.Column<string>(type: "text", nullable: true),
                    muc_quan_tam = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    y_kien_phu_huynh = table.Column<string>(type: "text", nullable: true),
                    ly_do_khong_lien_lac = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chi_tiet_so_hoc_tap", x => x.id);
                    table.CheckConstraint("ck_chi_tiet_so_hoc_tap_diem", "diem_trung_binh BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_chi_tiet_so_hoc_tap_loi", "so_loi >= 0");
                    table.CheckConstraint("ck_chi_tiet_so_hoc_tap_loi_dac_biet", "so_loi_dac_biet >= 0");
                    table.CheckConstraint("ck_chi_tiet_so_hoc_tap_muc_quan_tam", "muc_quan_tam IN ('RatQuanTam', 'CoQuanTam', 'BinhThuong', 'KhongQuanTam')");
                    table.CheckConstraint("ck_chi_tiet_so_hoc_tap_muc_tiep_thu", "muc_tiep_thu IN ('RatCham', 'Cham', 'BinhThuong', 'Nhanh')");
                    table.CheckConstraint("ck_chi_tiet_so_hoc_tap_nghi", "so_buoi_nghi >= 0");
                    table.CheckConstraint("ck_chi_tiet_so_hoc_tap_xep_hang", "xep_hang >= 1");
                    table.ForeignKey(
                        name: "fk_chi_tiet_so_hoc_tap_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_chi_tiet_so_hoc_tap_so_hoc_tap_so_hoc_tap_id",
                        column: x => x.so_hoc_tap_id,
                        principalTable: "so_hoc_tap",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ket_qua_buoi_hoc",
                columns: table => new
                {
                    diem_danh_id = table.Column<int>(type: "integer", nullable: false),
                    diem_kiem_tra = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    khong_kiem_tra = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    y_thuc = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    gio_ve = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    nguoi_trao_doi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ghi_chu = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ket_qua_buoi_hoc", x => x.diem_danh_id);
                    table.CheckConstraint("ck_ket_qua_buoi_hoc_diem", "diem_kiem_tra BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_ket_qua_buoi_hoc_gio_ve", "gio_ve IN ('DungGio', 'GiuLai', 'TangCuong')");
                    table.CheckConstraint("ck_ket_qua_buoi_hoc_khong_kiem_tra", "NOT khong_kiem_tra OR diem_kiem_tra IS NULL");
                    table.CheckConstraint("ck_ket_qua_buoi_hoc_y_thuc", "y_thuc IN ('Tot', 'BinhThuong', 'ChuaTot')");
                    table.ForeignKey(
                        name: "fk_ket_qua_buoi_hoc_diem_danh_diem_danh_id",
                        column: x => x.diem_danh_id,
                        principalTable: "diem_danh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loi_buoi_hoc",
                columns: table => new
                {
                    diem_danh_id = table.Column<int>(type: "integer", nullable: false),
                    loai_loi_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_loi_buoi_hoc", x => new { x.diem_danh_id, x.loai_loi_id });
                    table.ForeignKey(
                        name: "fk_loi_buoi_hoc_diem_danh_diem_danh_id",
                        column: x => x.diem_danh_id,
                        principalTable: "diem_danh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_loi_buoi_hoc_loai_loi_loai_loi_id",
                        column: x => x.loai_loi_id,
                        principalTable: "loai_loi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "diem_kscl",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    bai_kscl_id = table.Column<int>(type: "integer", nullable: false),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: false),
                    diem = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_diem_kscl", x => x.id);
                    table.CheckConstraint("ck_diem_kscl_diem", "diem BETWEEN 0 AND 10");
                    table.ForeignKey(
                        name: "fk_diem_kscl_bai_kscl_bai_kscl_id",
                        column: x => x.bai_kscl_id,
                        principalTable: "bai_kscl",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_diem_kscl_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "loai_loi",
                columns: new[] { "id", "la_loi_dac_biet", "ma_loi", "ten_loi" },
                values: new object[] { 1, true, "KHONG_BTVN", "Không làm bài tập về nhà" });

            migrationBuilder.InsertData(
                table: "loai_loi",
                columns: new[] { "id", "ma_loi", "ten_loi" },
                values: new object[,]
                {
                    { 2, "BTVN30", "Bài tập về nhà ≤ 30%" },
                    { 3, "BTVN50", "Bài tập về nhà ≤ 50%" },
                    { 4, "BTVN70", "Bài tập về nhà ≤ 70%" }
                });

            migrationBuilder.InsertData(
                table: "loai_loi",
                columns: new[] { "id", "la_loi_dac_biet", "ma_loi", "ten_loi" },
                values: new object[,]
                {
                    { 5, true, "THIEU_KY_BTVN", "Thiếu xác nhận bài tập về nhà" },
                    { 6, true, "THIEU_KY_BKT", "Thiếu xác nhận bài kiểm tra" },
                    { 7, true, "BKT3", "Bài kiểm tra ≤ 3 (cấp 2, cấp 3)" },
                    { 8, true, "BKT6", "Bài kiểm tra ≤ 6 (tiểu học)" }
                });

            migrationBuilder.InsertData(
                table: "loai_loi",
                columns: new[] { "id", "ma_loi", "ten_loi" },
                values: new object[,]
                {
                    { 9, "KHONG_LT", "Không học lý thuyết" },
                    { 10, "KHONG_BTBS", "Không làm BTBS" },
                    { 11, "KHONG_BTC", "Không làm BTC" },
                    { 12, "TU_MOI", "Không đạt từ mới" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_bai_kscl_chuong_id",
                table: "bai_kscl",
                column: "chuong_id");

            migrationBuilder.CreateIndex(
                name: "ix_bai_kscl_lop_hoc_id_chuong_id_lan_thi",
                table: "bai_kscl",
                columns: new[] { "lop_hoc_id", "chuong_id", "lan_thi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_buoi_hoc_lop_hoc_id_ngay_gio_bat_dau",
                table: "buoi_hoc",
                columns: new[] { "lop_hoc_id", "ngay", "gio_bat_dau" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_chi_tiet_so_hoc_tap_hoc_sinh_id",
                table: "chi_tiet_so_hoc_tap",
                column: "hoc_sinh_id");

            migrationBuilder.CreateIndex(
                name: "ix_chi_tiet_so_hoc_tap_so_hoc_tap_id_hoc_sinh_id",
                table: "chi_tiet_so_hoc_tap",
                columns: new[] { "so_hoc_tap_id", "hoc_sinh_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_chuong_mon_hoc_id_khoi_thu_tu",
                table: "chuong",
                columns: new[] { "mon_hoc_id", "khoi", "thu_tu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_diem_danh_buoi_hoc_id_hoc_sinh_id",
                table: "diem_danh",
                columns: new[] { "buoi_hoc_id", "hoc_sinh_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_diem_danh_hoc_sinh_id",
                table: "diem_danh",
                column: "hoc_sinh_id");

            migrationBuilder.CreateIndex(
                name: "ix_diem_danh_nguoi_day_bu_id",
                table: "diem_danh",
                column: "nguoi_day_bu_id");

            migrationBuilder.CreateIndex(
                name: "ix_diem_kscl_bai_kscl_id_hoc_sinh_id",
                table: "diem_kscl",
                columns: new[] { "bai_kscl_id", "hoc_sinh_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_diem_kscl_hoc_sinh_id",
                table: "diem_kscl",
                column: "hoc_sinh_id");

            migrationBuilder.CreateIndex(
                name: "ix_loai_loi_ma_loi",
                table: "loai_loi",
                column: "ma_loi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_loi_buoi_hoc_loai_loi_id",
                table: "loi_buoi_hoc",
                column: "loai_loi_id");

            migrationBuilder.CreateIndex(
                name: "ix_so_hoc_tap_lop_hoc_id_thang_nam",
                table: "so_hoc_tap",
                columns: new[] { "lop_hoc_id", "thang", "nam" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_so_hoc_tap_nguoi_chot_id",
                table: "so_hoc_tap",
                column: "nguoi_chot_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chi_tiet_so_hoc_tap");

            migrationBuilder.DropTable(
                name: "diem_kscl");

            migrationBuilder.DropTable(
                name: "ket_qua_buoi_hoc");

            migrationBuilder.DropTable(
                name: "loi_buoi_hoc");

            migrationBuilder.DropTable(
                name: "so_hoc_tap");

            migrationBuilder.DropTable(
                name: "bai_kscl");

            migrationBuilder.DropTable(
                name: "diem_danh");

            migrationBuilder.DropTable(
                name: "loai_loi");

            migrationBuilder.DropTable(
                name: "chuong");

            migrationBuilder.DropTable(
                name: "buoi_hoc");
        }
    }
}
