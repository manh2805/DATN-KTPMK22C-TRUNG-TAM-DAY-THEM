using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TrungTam.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ThemHocPhi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "giam_hoc_phi",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    dang_ky_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    loai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    phan_tram = table.Column<short>(type: "smallint", nullable: false),
                    ly_do = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tu_ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    den_ngay = table.Column<DateOnly>(type: "date", nullable: true),
                    nguoi_duyet_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_giam_hoc_phi", x => x.id);
                    table.CheckConstraint("ck_giam_hoc_phi_loai", "loai IN ('KhuyenHoc', 'MienHocPhi')");
                    table.CheckConstraint("ck_giam_hoc_phi_mien", "loai = 'KhuyenHoc' OR phan_tram = 100");
                    table.CheckConstraint("ck_giam_hoc_phi_ngay", "den_ngay IS NULL OR den_ngay >= tu_ngay");
                    table.CheckConstraint("ck_giam_hoc_phi_phan_tram", "phan_tram BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "fk_giam_hoc_phi_dang_ky_hoc_dang_ky_hoc_id",
                        column: x => x.dang_ky_hoc_id,
                        principalTable: "dang_ky_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_giam_hoc_phi_nhan_su_nguoi_duyet_id",
                        column: x => x.nguoi_duyet_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "phieu_hoc_phi",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    so_phieu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    loai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "HangThang"),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: false),
                    co_so_id = table.Column<int>(type: "integer", nullable: false),
                    thang = table.Column<short>(type: "smallint", nullable: false),
                    nam = table.Column<short>(type: "smallint", nullable: false),
                    ngay_phat_hanh = table.Column<DateOnly>(type: "date", nullable: false),
                    han_nop = table.Column<DateOnly>(type: "date", nullable: false),
                    mat_khuyen_hoc = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    dieu_chinh = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false, defaultValue: 0m),
                    ly_do_dieu_chinh = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChuaNop"),
                    nguoi_lap_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_phieu_hoc_phi", x => x.id);
                    table.CheckConstraint("ck_phieu_hoc_phi_dieu_chinh", "dieu_chinh = 0 OR ly_do_dieu_chinh IS NOT NULL");
                    table.CheckConstraint("ck_phieu_hoc_phi_loai", "loai IN ('HangThang', 'HocDuoi')");
                    table.CheckConstraint("ck_phieu_hoc_phi_nam", "nam BETWEEN 2020 AND 2100");
                    table.CheckConstraint("ck_phieu_hoc_phi_thang", "thang BETWEEN 1 AND 12");
                    table.CheckConstraint("ck_phieu_hoc_phi_trang_thai", "trang_thai IN ('ChuaNop', 'NopMotPhan', 'DaNop')");
                    table.ForeignKey(
                        name: "fk_phieu_hoc_phi_co_so_co_so_id",
                        column: x => x.co_so_id,
                        principalTable: "co_so",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_phieu_hoc_phi_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_phieu_hoc_phi_nhan_su_nguoi_lap_id",
                        column: x => x.nguoi_lap_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "chi_tiet_hoc_phi",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    phieu_hoc_phi_id = table.Column<int>(type: "integer", nullable: false),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    so_buoi = table.Column<short>(type: "smallint", nullable: false),
                    don_gia = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    giam_hoc_phi_id = table.Column<int>(type: "integer", nullable: true),
                    phan_tram_giam = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    tien_giay_kiem_tra = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chi_tiet_hoc_phi", x => x.id);
                    table.CheckConstraint("ck_chi_tiet_hoc_phi_don_gia", "don_gia >= 0");
                    table.CheckConstraint("ck_chi_tiet_hoc_phi_giam", "phan_tram_giam BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_chi_tiet_hoc_phi_giay", "tien_giay_kiem_tra >= 0");
                    table.CheckConstraint("ck_chi_tiet_hoc_phi_so_buoi", "so_buoi >= 0");
                    table.ForeignKey(
                        name: "fk_chi_tiet_hoc_phi_giam_hoc_phi_giam_hoc_phi_id",
                        column: x => x.giam_hoc_phi_id,
                        principalTable: "giam_hoc_phi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_chi_tiet_hoc_phi_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_chi_tiet_hoc_phi_phieu_hoc_phi_phieu_hoc_phi_id",
                        column: x => x.phieu_hoc_phi_id,
                        principalTable: "phieu_hoc_phi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hoan_hoc_phi",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    phieu_hoc_phi_id = table.Column<int>(type: "integer", nullable: false),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    ly_do = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    so_buoi = table.Column<short>(type: "smallint", nullable: false),
                    don_gia = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    so_tien = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    ngay_hoan = table.Column<DateOnly>(type: "date", nullable: false),
                    so_tien_tra = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false, defaultValue: 0m),
                    nguoi_hoan_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hoan_hoc_phi", x => x.id);
                    table.CheckConstraint("ck_hoan_hoc_phi_don_gia", "don_gia > 0");
                    table.CheckConstraint("ck_hoan_hoc_phi_ly_do", "ly_do IN ('NghiHan', 'HocDuoi')");
                    table.CheckConstraint("ck_hoan_hoc_phi_so_buoi", "so_buoi > 0");
                    table.CheckConstraint("ck_hoan_hoc_phi_so_tien", "so_tien > 0");
                    table.CheckConstraint("ck_hoan_hoc_phi_so_tien_tra", "so_tien_tra >= 0");
                    table.CheckConstraint("ck_hoan_hoc_phi_tich", "so_tien = so_buoi * don_gia");
                    table.CheckConstraint("ck_hoan_hoc_phi_tra_khong_qua", "so_tien_tra <= so_tien");
                    table.ForeignKey(
                        name: "fk_hoan_hoc_phi_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hoan_hoc_phi_nhan_su_nguoi_hoan_id",
                        column: x => x.nguoi_hoan_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hoan_hoc_phi_phieu_hoc_phi_phieu_hoc_phi_id",
                        column: x => x.phieu_hoc_phi_id,
                        principalTable: "phieu_hoc_phi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "thanh_toan",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    phieu_hoc_phi_id = table.Column<int>(type: "integer", nullable: false),
                    so_tien = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    ngay_nop = table.Column<DateOnly>(type: "date", nullable: false),
                    hinh_thuc = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    dat_coc_id = table.Column<int>(type: "integer", nullable: true),
                    hoan_hoc_phi_id = table.Column<int>(type: "integer", nullable: true),
                    nguoi_thu_id = table.Column<int>(type: "integer", nullable: false),
                    ghi_chu = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_thanh_toan", x => x.id);
                    table.CheckConstraint("ck_thanh_toan_hinh_thuc", "hinh_thuc IN ('TienMat', 'ChuyenKhoan', 'TruCoc', 'TruHoanPhi')");
                    table.CheckConstraint("ck_thanh_toan_so_tien", "so_tien > 0");
                    table.CheckConstraint("ck_thanh_toan_tru_coc", "(hinh_thuc = 'TruCoc') = (dat_coc_id IS NOT NULL)");
                    table.CheckConstraint("ck_thanh_toan_tru_hoan_phi", "(hinh_thuc = 'TruHoanPhi') = (hoan_hoc_phi_id IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_thanh_toan_dat_coc_dat_coc_id",
                        column: x => x.dat_coc_id,
                        principalTable: "dat_coc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_thanh_toan_hoan_hoc_phi_hoan_hoc_phi_id",
                        column: x => x.hoan_hoc_phi_id,
                        principalTable: "hoan_hoc_phi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_thanh_toan_nhan_su_nguoi_thu_id",
                        column: x => x.nguoi_thu_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_thanh_toan_phieu_hoc_phi_phieu_hoc_phi_id",
                        column: x => x.phieu_hoc_phi_id,
                        principalTable: "phieu_hoc_phi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_chi_tiet_hoc_phi_giam_hoc_phi_id",
                table: "chi_tiet_hoc_phi",
                column: "giam_hoc_phi_id");

            migrationBuilder.CreateIndex(
                name: "ix_chi_tiet_hoc_phi_lop_hoc_id",
                table: "chi_tiet_hoc_phi",
                column: "lop_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_chi_tiet_hoc_phi_phieu_hoc_phi_id_lop_hoc_id_don_gia",
                table: "chi_tiet_hoc_phi",
                columns: new[] { "phieu_hoc_phi_id", "lop_hoc_id", "don_gia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_giam_hoc_phi_dang_ky_hoc_id",
                table: "giam_hoc_phi",
                column: "dang_ky_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_giam_hoc_phi_nguoi_duyet_id",
                table: "giam_hoc_phi",
                column: "nguoi_duyet_id");

            migrationBuilder.CreateIndex(
                name: "ix_hoan_hoc_phi_lop_hoc_id",
                table: "hoan_hoc_phi",
                column: "lop_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_hoan_hoc_phi_nguoi_hoan_id",
                table: "hoan_hoc_phi",
                column: "nguoi_hoan_id");

            migrationBuilder.CreateIndex(
                name: "ix_hoan_hoc_phi_phieu_hoc_phi_id_lop_hoc_id_don_gia",
                table: "hoan_hoc_phi",
                columns: new[] { "phieu_hoc_phi_id", "lop_hoc_id", "don_gia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_phieu_hoc_phi_co_so_id",
                table: "phieu_hoc_phi",
                column: "co_so_id");

            migrationBuilder.CreateIndex(
                name: "ix_phieu_hoc_phi_hoc_sinh_id_co_so_id_thang_nam_loai",
                table: "phieu_hoc_phi",
                columns: new[] { "hoc_sinh_id", "co_so_id", "thang", "nam", "loai" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_phieu_hoc_phi_nguoi_lap_id",
                table: "phieu_hoc_phi",
                column: "nguoi_lap_id");

            migrationBuilder.CreateIndex(
                name: "ix_phieu_hoc_phi_so_phieu",
                table: "phieu_hoc_phi",
                column: "so_phieu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_thanh_toan_dat_coc_id",
                table: "thanh_toan",
                column: "dat_coc_id");

            migrationBuilder.CreateIndex(
                name: "ix_thanh_toan_hoan_hoc_phi_id",
                table: "thanh_toan",
                column: "hoan_hoc_phi_id");

            migrationBuilder.CreateIndex(
                name: "ix_thanh_toan_nguoi_thu_id",
                table: "thanh_toan",
                column: "nguoi_thu_id");

            migrationBuilder.CreateIndex(
                name: "ix_thanh_toan_phieu_hoc_phi_id",
                table: "thanh_toan",
                column: "phieu_hoc_phi_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chi_tiet_hoc_phi");

            migrationBuilder.DropTable(
                name: "thanh_toan");

            migrationBuilder.DropTable(
                name: "giam_hoc_phi");

            migrationBuilder.DropTable(
                name: "hoan_hoc_phi");

            migrationBuilder.DropTable(
                name: "phieu_hoc_phi");
        }
    }
}
