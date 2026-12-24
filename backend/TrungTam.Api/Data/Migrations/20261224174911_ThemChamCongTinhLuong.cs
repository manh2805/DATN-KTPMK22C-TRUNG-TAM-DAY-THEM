using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TrungTam.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ThemChamCongTinhLuong : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cham_cong",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    buoi_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    nhan_su_id = table.Column<int>(type: "integer", nullable: false),
                    loai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    duoc_tinh = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    bao_sai = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cho_xu_ly = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ghi_chu = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    nguoi_sua_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cham_cong", x => x.id);
                    table.CheckConstraint("ck_cham_cong_bao_sai", "NOT cho_xu_ly OR bao_sai IS NOT NULL");
                    table.CheckConstraint("ck_cham_cong_loai", "loai IN ('DayChinh', 'DayThay', 'DayBu', 'QuanSinh')");
                    table.ForeignKey(
                        name: "fk_cham_cong_buoi_hoc_buoi_hoc_id",
                        column: x => x.buoi_hoc_id,
                        principalTable: "buoi_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cham_cong_nhan_su_nguoi_sua_id",
                        column: x => x.nguoi_sua_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cham_cong_nhan_su_nhan_su_id",
                        column: x => x.nhan_su_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ky_luong",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    co_so_id = table.Column<int>(type: "integer", nullable: false),
                    thang = table.Column<short>(type: "smallint", nullable: false),
                    nam = table.Column<short>(type: "smallint", nullable: false),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "DangChamCong"),
                    nguoi_duyet_id = table.Column<int>(type: "integer", nullable: true),
                    ngay_duyet = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    nguoi_chot_id = table.Column<int>(type: "integer", nullable: true),
                    ngay_chot = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ly_do_mo_lai = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ky_luong", x => x.id);
                    table.CheckConstraint("ck_ky_luong_chot", "trang_thai <> 'DaChot' OR (nguoi_chot_id IS NOT NULL AND ngay_chot IS NOT NULL)");
                    table.CheckConstraint("ck_ky_luong_duyet", "trang_thai = 'DangChamCong' OR (nguoi_duyet_id IS NOT NULL AND ngay_duyet IS NOT NULL)");
                    table.CheckConstraint("ck_ky_luong_nam", "nam BETWEEN 2020 AND 2100");
                    table.CheckConstraint("ck_ky_luong_thang", "thang BETWEEN 1 AND 12");
                    table.CheckConstraint("ck_ky_luong_trang_thai", "trang_thai IN ('DangChamCong', 'DaDuyetCong', 'DaChot')");
                    table.ForeignKey(
                        name: "fk_ky_luong_co_so_co_so_id",
                        column: x => x.co_so_id,
                        principalTable: "co_so",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_ky_luong_nhan_su_nguoi_chot_id",
                        column: x => x.nguoi_chot_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_ky_luong_nhan_su_nguoi_duyet_id",
                        column: x => x.nguoi_duyet_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "muc_luong",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nhan_su_id = table.Column<int>(type: "integer", nullable: false),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    loai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    don_gia = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    ap_dung_tu = table.Column<DateOnly>(type: "date", nullable: false),
                    nguoi_dat_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_muc_luong", x => x.id);
                    table.CheckConstraint("ck_muc_luong_don_gia", "don_gia >= 0");
                    table.CheckConstraint("ck_muc_luong_loai", "loai IN ('DayChinh', 'DayThay', 'DayBu', 'QuanSinh')");
                    table.ForeignKey(
                        name: "fk_muc_luong_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_muc_luong_nhan_su_nguoi_dat_id",
                        column: x => x.nguoi_dat_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_muc_luong_nhan_su_nhan_su_id",
                        column: x => x.nhan_su_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bang_luong",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ky_luong_id = table.Column<int>(type: "integer", nullable: false),
                    nhan_su_id = table.Column<int>(type: "integer", nullable: false),
                    dieu_chinh = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false, defaultValue: 0m),
                    ly_do_dieu_chinh = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bang_luong", x => x.id);
                    table.CheckConstraint("ck_bang_luong_dieu_chinh", "dieu_chinh = 0 OR ly_do_dieu_chinh IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_bang_luong_ky_luong_ky_luong_id",
                        column: x => x.ky_luong_id,
                        principalTable: "ky_luong",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_bang_luong_nhan_su_nhan_su_id",
                        column: x => x.nhan_su_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "chi_tiet_luong",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    bang_luong_id = table.Column<int>(type: "integer", nullable: false),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    loai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    so_buoi = table.Column<short>(type: "smallint", nullable: false),
                    don_gia = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_chi_tiet_luong", x => x.id);
                    table.CheckConstraint("ck_chi_tiet_luong_don_gia", "don_gia >= 0");
                    table.CheckConstraint("ck_chi_tiet_luong_loai", "loai IN ('DayChinh', 'DayThay', 'DayBu', 'QuanSinh')");
                    table.CheckConstraint("ck_chi_tiet_luong_so_buoi", "so_buoi > 0");
                    table.ForeignKey(
                        name: "fk_chi_tiet_luong_bang_luong_bang_luong_id",
                        column: x => x.bang_luong_id,
                        principalTable: "bang_luong",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_chi_tiet_luong_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_bang_luong_ky_luong_id_nhan_su_id",
                table: "bang_luong",
                columns: new[] { "ky_luong_id", "nhan_su_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bang_luong_nhan_su_id",
                table: "bang_luong",
                column: "nhan_su_id");

            migrationBuilder.CreateIndex(
                name: "ix_cham_cong_buoi_hoc_id_nhan_su_id_loai_ngay",
                table: "cham_cong",
                columns: new[] { "buoi_hoc_id", "nhan_su_id", "loai", "ngay" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cham_cong_ngay",
                table: "cham_cong",
                column: "ngay");

            migrationBuilder.CreateIndex(
                name: "ix_cham_cong_nguoi_sua_id",
                table: "cham_cong",
                column: "nguoi_sua_id");

            migrationBuilder.CreateIndex(
                name: "ix_cham_cong_nhan_su_id",
                table: "cham_cong",
                column: "nhan_su_id");

            migrationBuilder.CreateIndex(
                name: "ix_chi_tiet_luong_bang_luong_id_lop_hoc_id_loai_don_gia",
                table: "chi_tiet_luong",
                columns: new[] { "bang_luong_id", "lop_hoc_id", "loai", "don_gia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_chi_tiet_luong_lop_hoc_id",
                table: "chi_tiet_luong",
                column: "lop_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_ky_luong_co_so_id_thang_nam",
                table: "ky_luong",
                columns: new[] { "co_so_id", "thang", "nam" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ky_luong_nguoi_chot_id",
                table: "ky_luong",
                column: "nguoi_chot_id");

            migrationBuilder.CreateIndex(
                name: "ix_ky_luong_nguoi_duyet_id",
                table: "ky_luong",
                column: "nguoi_duyet_id");

            migrationBuilder.CreateIndex(
                name: "ix_muc_luong_lop_hoc_id",
                table: "muc_luong",
                column: "lop_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_muc_luong_nguoi_dat_id",
                table: "muc_luong",
                column: "nguoi_dat_id");

            migrationBuilder.CreateIndex(
                name: "ix_muc_luong_nhan_su_id_lop_hoc_id_loai_ap_dung_tu",
                table: "muc_luong",
                columns: new[] { "nhan_su_id", "lop_hoc_id", "loai", "ap_dung_tu" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cham_cong");

            migrationBuilder.DropTable(
                name: "chi_tiet_luong");

            migrationBuilder.DropTable(
                name: "muc_luong");

            migrationBuilder.DropTable(
                name: "bang_luong");

            migrationBuilder.DropTable(
                name: "ky_luong");
        }
    }
}
