using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TrungTam.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ThemCanhBaoTroLyAi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "canh_bao",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    loai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    buoi_hoc_id = table.Column<int>(type: "integer", nullable: true),
                    bai_kscl_id = table.Column<int>(type: "integer", nullable: true),
                    so_hoc_tap_id = table.Column<int>(type: "integer", nullable: true),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: true),
                    noi_dung = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    trang_thai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChuaXuLy"),
                    ngay_tao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngay_xu_ly = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_canh_bao", x => x.id);
                    table.CheckConstraint("ck_canh_bao_loai", "loai IN ('ThieuDiemDanh', 'ThieuKetQua', 'ThieuDiemKscl', 'ChuaChotSo', 'ThieuThongTin', 'NghiQuaNua')");
                    table.CheckConstraint("ck_canh_bao_mot_doi_tuong", "num_nonnulls(buoi_hoc_id, bai_kscl_id, so_hoc_tap_id, hoc_sinh_id) = 1");
                    table.CheckConstraint("ck_canh_bao_trang_thai", "trang_thai IN ('ChuaXuLy', 'DaXuLy')");
                    table.ForeignKey(
                        name: "fk_canh_bao_bai_kscl_bai_kscl_id",
                        column: x => x.bai_kscl_id,
                        principalTable: "bai_kscl",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_canh_bao_buoi_hoc_buoi_hoc_id",
                        column: x => x.buoi_hoc_id,
                        principalTable: "buoi_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_canh_bao_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_canh_bao_so_hoc_tap_so_hoc_tap_id",
                        column: x => x.so_hoc_tap_id,
                        principalTable: "so_hoc_tap",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hoi_dap_ai",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nhan_su_id = table.Column<int>(type: "integer", nullable: false),
                    cau_hoi = table.Column<string>(type: "text", nullable: false),
                    cau_tra_loi = table.Column<string>(type: "text", nullable: true),
                    thoi_gian = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hoi_dap_ai", x => x.id);
                    table.ForeignKey(
                        name: "fk_hoi_dap_ai_nhan_su_nhan_su_id",
                        column: x => x.nhan_su_id,
                        principalTable: "nhan_su",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "nhan_xet_ai",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    lop_hoc_id = table.Column<int>(type: "integer", nullable: false),
                    hoc_sinh_id = table.Column<int>(type: "integer", nullable: true),
                    thang = table.Column<short>(type: "smallint", nullable: false),
                    nam = table.Column<short>(type: "smallint", nullable: false),
                    noi_dung = table.Column<string>(type: "text", nullable: false),
                    can_chu_y = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    thoi_gian = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nhan_xet_ai", x => x.id);
                    table.CheckConstraint("ck_nhan_xet_ai_nam", "nam BETWEEN 2020 AND 2100");
                    table.CheckConstraint("ck_nhan_xet_ai_thang", "thang BETWEEN 1 AND 12");
                    table.ForeignKey(
                        name: "fk_nhan_xet_ai_hoc_sinh_hoc_sinh_id",
                        column: x => x.hoc_sinh_id,
                        principalTable: "hoc_sinh",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_nhan_xet_ai_lop_hoc_lop_hoc_id",
                        column: x => x.lop_hoc_id,
                        principalTable: "lop_hoc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_canh_bao_bai_kscl_id",
                table: "canh_bao",
                column: "bai_kscl_id");

            migrationBuilder.CreateIndex(
                name: "ix_canh_bao_buoi_hoc_id",
                table: "canh_bao",
                column: "buoi_hoc_id");

            migrationBuilder.CreateIndex(
                name: "ix_canh_bao_hoc_sinh_id",
                table: "canh_bao",
                column: "hoc_sinh_id");

            migrationBuilder.CreateIndex(
                name: "ix_canh_bao_loai_buoi_hoc_id_bai_kscl_id_so_hoc_tap_id_hoc_sin",
                table: "canh_bao",
                columns: new[] { "loai", "buoi_hoc_id", "bai_kscl_id", "so_hoc_tap_id", "hoc_sinh_id" },
                unique: true,
                filter: "trang_thai = 'ChuaXuLy'")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_canh_bao_so_hoc_tap_id",
                table: "canh_bao",
                column: "so_hoc_tap_id");

            migrationBuilder.CreateIndex(
                name: "ix_hoi_dap_ai_nhan_su_id",
                table: "hoi_dap_ai",
                column: "nhan_su_id");

            migrationBuilder.CreateIndex(
                name: "ix_nhan_xet_ai_hoc_sinh_id",
                table: "nhan_xet_ai",
                column: "hoc_sinh_id");

            migrationBuilder.CreateIndex(
                name: "ix_nhan_xet_ai_lop_hoc_id_hoc_sinh_id_thang_nam",
                table: "nhan_xet_ai",
                columns: new[] { "lop_hoc_id", "hoc_sinh_id", "thang", "nam" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "canh_bao");

            migrationBuilder.DropTable(
                name: "hoi_dap_ai");

            migrationBuilder.DropTable(
                name: "nhan_xet_ai");
        }
    }
}
