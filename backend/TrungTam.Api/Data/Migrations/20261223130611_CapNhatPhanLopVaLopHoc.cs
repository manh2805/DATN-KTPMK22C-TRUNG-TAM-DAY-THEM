using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrungTam.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CapNhatPhanLopVaLopHoc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_lich_su_trang_thai_trang_thai",
                table: "lich_su_trang_thai");

            migrationBuilder.DropCheckConstraint(
                name: "ck_hoc_sinh_trang_thai",
                table: "hoc_sinh");

            migrationBuilder.AddColumn<int>(
                name: "nguoi_xac_nhan_dat_id",
                table: "xep_lop",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "diem_dau_vao_den",
                table: "lop_hoc",
                type: "numeric(4,2)",
                precision: 4,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "diem_dau_vao_tu",
                table: "lop_hoc",
                type: "numeric(4,2)",
                precision: 4,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_xep_lop_nguoi_xac_nhan_dat_id",
                table: "xep_lop",
                column: "nguoi_xac_nhan_dat_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lop_hoc_diem_dau_vao_den",
                table: "lop_hoc",
                sql: "diem_dau_vao_den BETWEEN 0 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lop_hoc_diem_dau_vao_tu",
                table: "lop_hoc",
                sql: "diem_dau_vao_tu BETWEEN 0 AND 10");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lop_hoc_khoang_diem",
                table: "lop_hoc",
                sql: "diem_dau_vao_den >= diem_dau_vao_tu");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lop_hoc_phan_hoa",
                table: "lop_hoc",
                sql: "hinh_thuc <> 'PhanHoa' OR si_so_toi_da <= 15");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lich_su_trang_thai_trang_thai",
                table: "lich_su_trang_thai",
                sql: "trang_thai IN ('ChoXepLop', 'DangHoc', 'TamNghi', 'DinhChi', 'NghiHan', 'ChuyenCoSo')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hoc_sinh_trang_thai",
                table: "hoc_sinh",
                sql: "trang_thai IN ('ChoXepLop', 'DangHoc', 'TamNghi', 'DinhChi', 'NghiHan', 'ChuyenCoSo')");

            migrationBuilder.AddForeignKey(
                name: "fk_xep_lop_nhan_su_nguoi_xac_nhan_dat_id",
                table: "xep_lop",
                column: "nguoi_xac_nhan_dat_id",
                principalTable: "nhan_su",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_xep_lop_nhan_su_nguoi_xac_nhan_dat_id",
                table: "xep_lop");

            migrationBuilder.DropIndex(
                name: "ix_xep_lop_nguoi_xac_nhan_dat_id",
                table: "xep_lop");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lop_hoc_diem_dau_vao_den",
                table: "lop_hoc");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lop_hoc_diem_dau_vao_tu",
                table: "lop_hoc");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lop_hoc_khoang_diem",
                table: "lop_hoc");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lop_hoc_phan_hoa",
                table: "lop_hoc");

            migrationBuilder.DropCheckConstraint(
                name: "ck_lich_su_trang_thai_trang_thai",
                table: "lich_su_trang_thai");

            migrationBuilder.DropCheckConstraint(
                name: "ck_hoc_sinh_trang_thai",
                table: "hoc_sinh");

            migrationBuilder.DropColumn(
                name: "nguoi_xac_nhan_dat_id",
                table: "xep_lop");

            migrationBuilder.DropColumn(
                name: "diem_dau_vao_den",
                table: "lop_hoc");

            migrationBuilder.DropColumn(
                name: "diem_dau_vao_tu",
                table: "lop_hoc");

            migrationBuilder.AddCheckConstraint(
                name: "ck_lich_su_trang_thai_trang_thai",
                table: "lich_su_trang_thai",
                sql: "trang_thai IN ('ChoXepLop', 'DangHoc', 'TamNghi', 'NghiHan', 'ChuyenCoSo')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_hoc_sinh_trang_thai",
                table: "hoc_sinh",
                sql: "trang_thai IN ('ChoXepLop', 'DangHoc', 'TamNghi', 'NghiHan', 'ChuyenCoSo')");
        }
    }
}
