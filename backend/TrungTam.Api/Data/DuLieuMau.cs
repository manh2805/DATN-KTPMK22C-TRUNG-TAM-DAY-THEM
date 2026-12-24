using Bogus;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Data;

/// <summary>
/// Tạo dữ liệu giả để chạy thử và trình bày. Tên người ghép ngẫu nhiên, số điện thoại là số giả dạng 09000xxxxx.
/// </summary>
public static class DuLieuMau
{
    private const int SoHocSinhMoiCoSo = 170;

    private static readonly string[] Ho = ["Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Vũ", "Đỗ", "Bùi", "Dương", "Ngô", "Lý", "Hà"];
    private static readonly string[] Dem = ["Văn", "Thị", "Minh", "Đức", "Thu", "Ngọc", "Quang", "Hải", "Thanh", "Gia"];
    private static readonly string[] Ten = ["An", "Bình", "Chi", "Dũng", "Giang", "Hà", "Huy", "Khánh", "Lan", "Linh", "Long", "Mai",
        "Nam", "Nga", "Phong", "Phúc", "Quân", "Sơn", "Trang", "Tuấn", "Vy", "Yến"];
    private static readonly string[] Truong = ["THCS Số 1", "THCS Số 2", "THCS Số 3"];

    // Mỗi lớp học 2 buổi một tuần, 9 lớp liền nhau không trùng giờ.
    private static readonly short[][] CapThu = [[2, 5], [3, 6], [4, 7]];
    private static readonly TimeOnly[] GioVao = [new(7, 30), new(14, 0), new(17, 0)];

    private static int soDienThoaiTiepTheo = 1;

    public static async Task Tao(IServiceProvider services, IConfiguration cauHinh)
    {
        using var phamVi = services.CreateScope();
        var db = phamVi.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        if (await db.CoSo.AnyAsync())
        {
            Console.WriteLine("CSDL đã có dữ liệu nên không tạo thêm.");
            return;
        }

        var matKhau = cauHinh["DuLieuMau:MatKhau"];
        if (string.IsNullOrEmpty(matKhau) || matKhau.Length < 8)
            throw new InvalidOperationException("Chưa đặt DuLieuMau:MatKhau (ít nhất 8 ký tự). Xem README.md.");
        var matKhauMaHoa = BCrypt.Net.BCrypt.HashPassword(matKhau);

        Randomizer.Seed = new Random(2026); // cùng một hạt giống thì lần nào cũng ra dữ liệu giống nhau
        var faker = new Faker();
        var vaiTro = await db.VaiTro.ToDictionaryAsync(x => x.MaVaiTro);
        var monHoc = await db.MonHoc.ToDictionaryAsync(x => x.MaMon);

        NhanSu TaoNhanSu(string tenDangNhap, CoSo? coSo, params string[] maVaiTro)
        {
            var nhanSu = new NhanSu
            {
                HoTen = TaoTen(faker),
                SoDienThoai = TaoSoDienThoai(),
                TenDangNhap = tenDangNhap,
                MatKhau = matKhauMaHoa,
                PhaiDoiMatKhau = false,
                VaiTro = maVaiTro.Select(m => new NhanSuVaiTro { VaiTro = vaiTro[m], CoSo = coSo }).ToList()
            };
            db.NhanSu.Add(nhanSu);
            return nhanSu;
        }

        TaoNhanSu("quanly", null, MaVaiTro.QuanLyTrungTam);
        for (var so = 1; so <= 3; so++)
        {
            var coSo = new CoSo { MaCoSo = $"CS{so}", TenCoSo = $"Cơ sở {so}", DiaChi = $"Địa chỉ mẫu {so}" };
            var quanLy = TaoNhanSu($"qlcs{so}", coSo, MaVaiTro.QuanLyCoSo);
            TaoNhanSu($"ketoan{so}", coSo, MaVaiTro.KeToan);

            // Mỗi môn hai giáo viên: gv.toan1 dạy khối 8, 9; gv.toan1b dạy khối 7.
            var cacMon = new[] { MaMonHoc.Toan, "VAN", "ANH", MaMonHoc.Ly, "HOA" };
            var giaoVien = cacMon.ToDictionary(m => m, m => TaoNhanSu($"gv.{m.ToLower()}{so}", coSo, MaVaiTro.GiaoVien));
            foreach (var m in cacMon)
                giaoVien[m + "7"] = TaoNhanSu($"gv.{m.ToLower()}{so}b", coSo, MaVaiTro.GiaoVien);
            var quanSinh = new[]
            {
                TaoNhanSu($"quansinh{so}a", coSo, MaVaiTro.QuanSinh),
                TaoNhanSu($"quansinh{so}b", coSo, MaVaiTro.QuanSinh),
                TaoNhanSu($"quansinh{so}c", coSo, MaVaiTro.QuanSinh),
                TaoNhanSu($"quansinh{so}d", coSo, MaVaiTro.QuanSinh),
                TaoNhanSu($"gvqs{so}", coSo, MaVaiTro.GiaoVien, MaVaiTro.QuanSinh) // vừa là giáo viên vừa là quản sinh
            };

            var lopHoc = TaoLopHoc(coSo, monHoc, giaoVien, quanSinh);
            db.LopHoc.AddRange(lopHoc);
            for (var i = 0; i < SoHocSinhMoiCoSo; i++)
                db.HocSinh.Add(TaoHocSinh(faker, i, coSo, quanLy, monHoc, lopHoc));
        }

        await db.SaveChangesAsync();
        await DuLieuMauHocTap.Tao(db, faker);
        await DuLieuMauHocPhi.Tao(db, faker);
        await DuLieuMauLuong.Tao(db, faker, phamVi.ServiceProvider.GetRequiredService<ChamCongService>(),
            phamVi.ServiceProvider.GetRequiredService<LuongService>());
        Console.WriteLine($"Đã tạo {await db.HocSinh.CountAsync()} học sinh, {await db.LopHoc.CountAsync()} lớp, " +
            $"{await db.NhanSu.CountAsync()} tài khoản, {await db.DiemDanh.CountAsync()} lượt điểm danh, " +
            $"{await db.PhieuHocPhi.CountAsync()} phiếu học phí, {await db.ChamCong.CountAsync()} buổi công.");
        Console.WriteLine("Tài khoản dùng thử: quanly, qlcs1, quansinh1a, gv.toan1, gvqs1, ketoan1.");
        Console.WriteLine("Mật khẩu là giá trị đã đặt ở DuLieuMau:MatKhau.");
    }

    private static List<LopHoc> TaoLopHoc(CoSo coSo, Dictionary<string, MonHoc> monHoc,
        Dictionary<string, NhanSu> giaoVien, NhanSu[] quanSinh)
    {
        var homNay = NgayGio.HomNay();
        var khaiGiang = KhaiGiang(homNay);
        var ketQua = new List<LopHoc>();

        LopHoc ThemLop(string tenLop, short khoi, string maMon, HinhThucLop hinhThuc, DateOnly ngayKhaiGiang,
            NhanSu giaoVienChinh, NhanSu? quanSinhLop, List<LichHoc> lichHoc)
        {
            var namHoc = TinhNamHoc(homNay);
            var lop = new LopHoc
            {
                MaLop = QuyDinh.TaoMaLop(coSo.MaCoSo, tenLop, maMon, namHoc),
                TenLop = tenLop,
                CoSo = coSo,
                MonHoc = monHoc[maMon],
                Khoi = khoi,
                NamHoc = namHoc,
                HinhThuc = hinhThuc,
                SiSoToiDa = 30,
                DiemDauVaoTu = tenLop.EndsWith("A1") ? 6 : null,
                DiemDauVaoDen = tenLop.EndsWith("A2") ? 5.75m : null,
                DiemChuan = tenLop.EndsWith('1') ? 8 : 7,
                DiemQuaKscl = 6,
                DonGia = hinhThuc switch { HinhThucLop.TangCuong => 0, HinhThucLop.HocDuoi => null, _ => 50_000 },
                NgayKhaiGiang = ngayKhaiGiang,
                LichHoc = lichHoc,
                PhanCong = [new PhanCong { NhanSu = giaoVienChinh, NhiemVu = NhiemVu.GiaoVienChinh, TuNgay = ngayKhaiGiang }]
            };
            if (quanSinhLop != null)
                lop.PhanCong.Add(new PhanCong { NhanSu = quanSinhLop, NhiemVu = NhiemVu.QuanSinh, TuNgay = ngayKhaiGiang });
            ketQua.Add(lop);
            return lop;
        }

        var danhSach = new[]
        {
            ("A1", MaMonHoc.Toan), ("A2", MaMonHoc.Toan), ("A1", "VAN"), ("A1", "ANH"), ("A1", MaMonHoc.Ly), ("A1", "HOA")
        };
        var thuTu = 0;
        foreach (var khoi in new short[] { 7, 8, 9 })
            foreach (var (ten, maMon) in danhSach)
            {
                var gioVao = GioVao[thuTu % 9 / 3];
                var lich = CapThu[thuTu % 3].Select(thu => TaoLich(thu, gioVao, $"P{thuTu + 1}")).ToList();
                var giaoVienLop = giaoVien[khoi == 7 ? maMon + "7" : maMon];
                ThemLop($"{khoi}{ten}", khoi, maMon, HinhThucLop.ChinhKhoa, khaiGiang, giaoVienLop, quanSinh[thuTu / 4], lich);
                thuTu++;
            }

        // Lớp sắp khai giảng để thử xếp học sinh vào thẳng, lớp tăng cường do người vừa là GV vừa là QS dạy.
        ThemLop("9B1", 9, MaMonHoc.Toan, HinhThucLop.ChinhKhoa, homNay.AddDays(3), giaoVien[MaMonHoc.Toan], null,
            [TaoLich(8, GioVao[0], "P19")]);
        ThemLop("TC9", 9, MaMonHoc.Toan, HinhThucLop.TangCuong, khaiGiang, quanSinh[4], null,
            [TaoLich(8, GioVao[1], "P20")]);
        // Lớp học đuổi cho các em vào muộn, giá tính theo số em có mặt nên không có đơn giá.
        ThemLop("9D1", 9, MaMonHoc.Toan, HinhThucLop.HocDuoi, homNay.AddDays(-12), giaoVien[MaMonHoc.Toan + "7"], null,
            [TaoLich(4, GioVao[0], "P21"), TaoLich(7, GioVao[0], "P21")]);
        return ketQua;
    }

    private static HocSinh TaoHocSinh(Faker faker, int thuTu, CoSo coSo, NhanSu quanLy,
        Dictionary<string, MonHoc> monHoc, List<LopHoc> lopHoc)
    {
        // 15 em cuối vừa đăng ký, đang chờ xếp lớp; 3 em trước đó đang học đuổi môn Toán.
        var laHocSinhMoi = thuTu >= SoHocSinhMoiCoSo - 15;
        var laHocDuoi = !laHocSinhMoi && thuTu >= SoHocSinhMoiCoSo - 18;
        var homNay = NgayGio.HomNay();
        var ngayDangKy = homNay.AddDays(laHocSinhMoi ? -faker.Random.Int(0, 7) : laHocDuoi ? -15
            : KhaiGiang(homNay).DayNumber - homNay.DayNumber - faker.Random.Int(5, 60));
        var khoi = laHocDuoi ? (short)9 : (short)faker.Random.Int(7, 9);
        var ho = faker.PickRandom(Ho);

        var hocSinh = new HocSinh
        {
            HoTen = $"{ho} {faker.PickRandom(Dem)} {faker.PickRandom(Ten)}",
            Khoi = khoi,
            Truong = faker.PickRandom(Truong),
            DiaChi = $"Tổ {faker.Random.Int(1, 20)}, phường mẫu {faker.Random.Int(1, 5)}",
            CoSo = coSo,
            NgayDangKy = ngayDangKy,
            PhuHuynh =
            [
                new HocSinhPhuHuynh
                {
                    QuanHe = QuanHe.Bo,
                    PhuHuynh = new PhuHuynh { HoTen = $"{ho} Văn {faker.PickRandom(Ten)}", SoDienThoai = TaoSoDienThoai() }
                },
                new HocSinhPhuHuynh
                {
                    QuanHe = QuanHe.Me,
                    PhuHuynh = new PhuHuynh { HoTen = $"{faker.PickRandom(Ho)} Thị {faker.PickRandom(Ten)}", SoDienThoai = TaoSoDienThoai() }
                }
            ]
        };
        GhiLichSu(hocSinh, TrangThaiHocSinh.ChoXepLop, ngayDangKy, "Lập hồ sơ", quanLy);

        if (faker.Random.Bool(0.9f))
            hocSinh.DatCoc.Add(new DatCoc
            {
                SoTien = 1_000_000,
                NgayNop = ngayDangKy,
                HinhThuc = faker.PickRandom<HinhThucNop>(),
                NguoiThu = quanLy
            });
        else
            hocSinh.GhiChu = "Chưa đặt cọc";

        var cacMon = new List<string> { MaMonHoc.Toan };
        cacMon.AddRange(faker.PickRandom(new[] { "VAN", "ANH", MaMonHoc.Ly, "HOA" }, faker.Random.Int(1, 2)));
        foreach (var maMon in cacMon)
        {
            // Lý xếp theo điểm Toán nên không có điểm riêng; học sinh mới có em chưa thi.
            var coDiem = maMon != MaMonHoc.Ly && (!laHocSinhMoi || thuTu % 2 == 0);
            var dangKy = new DangKyHoc
            {
                MonHoc = monHoc[maMon],
                NgayDangKy = ngayDangKy,
                DiemDauVao = coDiem ? faker.Random.Int(8, 40) / 4m : null
            };
            hocSinh.DangKyHoc.Add(dangKy);
            if (laHocSinhMoi) continue;

            var ngayVaoLop = laHocDuoi ? homNay.AddDays(-10) : KhaiGiang(homNay);
            var tenLop = maMon == MaMonHoc.Toan && dangKy.DiemDauVao < 6 ? $"{khoi}A2" : $"{khoi}A1";
            var lop = lopHoc.First(x => x.TenLop == tenLop && x.MonHoc.MaMon == maMon);
            var loai = laHocDuoi ? LoaiXepLop.HocDuoi : LoaiXepLop.HocChinh;
            if (loai == LoaiXepLop.HocChinh && lop.XepLop.Count(x => x.Loai == loai) >= lop.SiSoToiDa) continue;

            var xepLop = new XepLop { LopHoc = lop, Loai = loai, NgayBatDau = ngayVaoLop };
            dangKy.XepLop.Add(xepLop);
            if (laHocDuoi && thuTu % 3 == 0) xepLop.NguoiXacNhanDat = lop.PhanCong[0].NhanSu; // đã đạt, chờ xếp vào lớp
            lop.XepLop.Add(xepLop);
            if (laHocDuoi && maMon == MaMonHoc.Toan)
                lopHoc.First(x => x.HinhThuc == HinhThucLop.HocDuoi).XepLop.Add(new XepLop
                {
                    DangKyHoc = dangKy, Loai = LoaiXepLop.HocDuoi, NgayBatDau = ngayVaoLop, NguoiXacNhanDat = xepLop.NguoiXacNhanDat
                });
            if (loai == LoaiXepLop.HocChinh && hocSinh.TrangThai == TrangThaiHocSinh.ChoXepLop)
                GhiLichSu(hocSinh, TrangThaiHocSinh.DangHoc, ngayVaoLop, $"Vào lớp {lop.TenLop}", quanLy);
        }
        // Hai em đầu của mỗi cơ sở vừa nghỉ hẳn, đang chờ kế toán quyết toán.
        if (thuTu < 2)
        {
            var ngayNghi = homNay.AddDays(-7);
            foreach (var xepLop in hocSinh.DangKyHoc.SelectMany(x => x.XepLop)) xepLop.NgayKetThuc = ngayNghi;
            hocSinh.DangKyHoc.ForEach(x => x.TrangThai = TrangThaiDangKy.DaDung);
            GhiLichSu(hocSinh, TrangThaiHocSinh.NghiHan, ngayNghi, "Gia đình chuyển nơi ở", quanLy);
        }
        return hocSinh;
    }

    /// <summary>Các lớp khai giảng từ đầu tháng trước nữa, nên có hai tháng học trọn vẹn và tháng này.</summary>
    private static DateOnly KhaiGiang(DateOnly homNay) => NgayGio.DauThang(homNay.Year, homNay.Month).AddMonths(-2);

    private static void GhiLichSu(HocSinh hocSinh, TrangThaiHocSinh trangThai, DateOnly ngay, string lyDo, NhanSu nguoiCapNhat)
    {
        hocSinh.TrangThai = trangThai;
        hocSinh.LichSuTrangThai.Add(new LichSuTrangThai
        {
            TrangThai = trangThai,
            CoSo = hocSinh.CoSo,
            NgayApDung = ngay,
            LyDo = lyDo,
            NguoiCapNhat = nguoiCapNhat
        });
    }

    private static LichHoc TaoLich(short thu, TimeOnly gioVao, string phong) =>
        new() { Thu = thu, GioBatDau = gioVao, GioKetThuc = gioVao.AddMinutes(165), Phong = phong };

    private static string TaoTen(Faker faker) =>
        $"{faker.PickRandom(Ho)} {faker.PickRandom(Dem)} {faker.PickRandom(Ten)}";

    private static string TaoSoDienThoai() => $"09{soDienThoaiTiepTheo++:D8}";

    private static string TinhNamHoc(DateOnly ngay)
    {
        var namDau = ngay.Month >= 6 ? ngay.Year : ngay.Year - 1;
        return $"{namDau}-{namDau + 1}";
    }
}
