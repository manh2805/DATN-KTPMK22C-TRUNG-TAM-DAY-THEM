using Bogus;
using Microsoft.EntityFrameworkCore;
using TrungTam.Api.Common;
using TrungTam.Api.Entities;
using TrungTam.Api.Services;

namespace TrungTam.Api.Data;

/// <summary>Dữ liệu giả về học tập: buổi học, điểm danh, điểm kiểm tra, lỗi, khảo sát, sổ tháng.</summary>
public static class DuLieuMauHocTap
{
    private static readonly string[] TenChuong = ["Ôn tập đầu năm", "Kiến thức trọng tâm giữa kỳ", "Ôn tập cuối học kỳ I"];
    private static readonly string[] LyDoNghi = ["Ốm", "Việc gia đình", "Trùng lịch học ở trường"];
    private static readonly string[] LoiThuongGap = ["KHONG_BTVN", "BTVN50", "BTVN70", "THIEU_KY_BTVN", "KHONG_LT", "KHONG_BTBS"];

    public static async Task Tao(AppDbContext db, Faker faker)
    {
        var homNay = NgayGio.HomNay();
        var loaiLoi = await db.LoaiLoi.ToDictionaryAsync(x => x.MaLoi);
        var loiDacBiet = loaiLoi.Values.Where(x => x.LaLoiDacBiet).Select(x => x.Id).ToHashSet();
        var nangLuc = new Dictionary<int, double>(); // điểm trung bình "thật" của từng học sinh

        var monKhoi = await db.LopHoc.Select(x => new { x.MonHocId, x.Khoi }).Distinct().ToListAsync();
        var chuong = monKhoi.SelectMany(x => TenChuong.Select((ten, i) => new Chuong
        {
            MonHocId = x.MonHocId, Khoi = x.Khoi, ThuTu = (short)(i + 1), TenChuong = ten
        })).ToList();
        db.Chuong.AddRange(chuong);
        await db.SaveChangesAsync();

        var danhSachLop = await db.LopHoc.AsNoTracking().Include(x => x.LichHoc).Include(x => x.PhanCong)
            .Include(x => x.XepLop).ThenInclude(x => x.DangKyHoc).AsSplitQuery().OrderBy(x => x.Id).ToListAsync();
        foreach (var lop in danhSachLop)
        {
            var xepLop = lop.XepLop.Where(x => x.Loai == LoaiXepLop.HocChinh || lop.HinhThuc == HinhThucLop.HocDuoi).ToList();
            var hocSinhIds = xepLop.Select(x => x.DangKyHoc.HocSinhId).ToList();
            foreach (var id in hocSinhIds)
                nangLuc.TryAdd(id, faker.Random.Double(3, 9.5));

            var cacBuoi = BuoiHocService.TinhBuoiTheoLich(lop, lop.NgayKhaiGiang, NgayGio.CuoiThang(homNay.Year, homNay.Month)).ToList();
            var daQua = cacBuoi.Where(x => x.Ngay < homNay).ToList();
            foreach (var buoi in cacBuoi)
            {
                buoi.LopHocId = lop.Id;
                db.BuoiHoc.Add(buoi);
            }
            // Vài lớp cố ý để thiếu buổi gần nhất để thử chức năng rà soát.
            var thieuDiemDanh = lop.Id % 9 == 0;
            var thieuDiem = lop.Id % 7 == 0;
            foreach (var buoi in hocSinhIds.Count == 0 ? [] : daQua)
            {
                var laBuoiCuoi = buoi == daQua[^1];
                if (laBuoiCuoi && thieuDiemDanh) continue;
                buoi.TrangThai = TrangThaiBuoi.DaHoc;
                foreach (var id in xepLop.Where(x => x.NgayBatDau <= buoi.Ngay && (x.NgayKetThuc == null || x.NgayKetThuc >= buoi.Ngay))
                             .Select(x => x.DangKyHoc.HocSinhId))
                    buoi.DiemDanh.Add(TaoDiemDanh(faker, id, nangLuc[id], lop, buoi, loaiLoi, laBuoiCuoi && thieuDiem));
            }
            if (hocSinhIds.Count > 0 && lop.HinhThuc == HinhThucLop.ChinhKhoa)
            {
                TaoKhaoSat(db, faker, lop, hocSinhIds, nangLuc, daQua, chuong);
                TaoSoThang(db, faker, lop, hocSinhIds, daQua, homNay, loiDacBiet);
            }
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear(); // lưu xong lớp nào thì bỏ khỏi bộ nhớ lớp đó
        }
    }

    private static DiemDanh TaoDiemDanh(Faker faker, int hocSinhId, double nangLuc, LopHoc lop, BuoiHoc buoi,
        Dictionary<string, LoaiLoi> loaiLoi, bool thieuDiem)
    {
        // Em học yếu hay nghỉ hơn một chút.
        if (faker.Random.Bool(nangLuc < 4.5 ? 0.15f : 0.05f))
            return new DiemDanh
            {
                HocSinhId = hocSinhId,
                TrangThai = TrangThaiDiemDanh.Nghi,
                LyDoNghi = faker.Random.Bool(0.7f) ? faker.PickRandom(LyDoNghi) : null
            };

        var diem = !buoi.CoKiemTra || thieuDiem ? (decimal?)null : TaoDiem(faker, nangLuc);
        var maLoi = new List<string>();
        if (faker.Random.Bool(nangLuc < 5 ? 0.3f : 0.1f)) maLoi.Add(faker.PickRandom(LoiThuongGap));
        if (TinhDiem.LoiDiemThap(lop.Khoi, diem) is { } loiDiem) maLoi.Add(loiDiem);
        return new DiemDanh
        {
            HocSinhId = hocSinhId,
            TrangThai = TrangThaiDiemDanh.CoMat,
            KetQua = thieuDiem ? null : new KetQuaBuoiHoc
            {
                DiemKiemTra = diem,
                YThuc = nangLuc < 4 ? faker.PickRandom<YThuc>() : faker.Random.Bool(0.7f) ? YThuc.Tot : YThuc.BinhThuong,
                GioVe = diem < lop.DiemChuan ? faker.PickRandom(GioVe.DungGio, GioVe.GiuLai) : GioVe.DungGio
            },
            Loi = maLoi.Select(m => new LoiBuoiHoc { LoaiLoiId = loaiLoi[m].Id }).ToList()
        };
    }

    /// <summary>Điểm dao động quanh năng lực của em, làm tròn đến 0,25.</summary>
    private static decimal TaoDiem(Faker faker, double nangLuc) =>
        (decimal)(Math.Round(Math.Clamp(nangLuc + faker.Random.Double(-1.8, 1.8), 0, 10) * 4) / 4);

    private static void TaoKhaoSat(AppDbContext db, Faker faker, LopHoc lop, List<int> hocSinhIds, Dictionary<int, double> nangLuc,
        List<BuoiHoc> daQua, List<Chuong> chuong)
    {
        var chuongCuaLop = chuong.Where(x => x.MonHocId == lop.MonHocId && x.Khoi == lop.Khoi).OrderBy(x => x.ThuTu).ToList();
        // Chương 1 thi hai lần, chương 2 thi một lần, chương 3 chưa thi.
        foreach (var (thuTuChuong, lanThi, thuTuBuoi) in new[] { (0, 1, 5), (0, 2, 7), (1, 1, 13) })
        {
            if (thuTuBuoi >= daQua.Count) continue;
            db.BaiKscl.Add(new BaiKscl
            {
                LopHocId = lop.Id,
                ChuongId = chuongCuaLop[thuTuChuong].Id,
                LanThi = (short)lanThi,
                NgayThi = daQua[thuTuBuoi].Ngay,
                DiemQua = lop.DiemQuaKscl,
                Diem = hocSinhIds.Select(id => new DiemKscl
                {
                    HocSinhId = id,
                    Diem = faker.Random.Bool(0.05f) ? null : TaoDiem(faker, nangLuc[id] + lanThi - 1)
                }).ToList()
            });
        }
    }

    /// <summary>Sổ hai tháng trước đã chốt, trừ vài lớp còn quên. Sổ tháng này đang lập.</summary>
    private static void TaoSoThang(AppDbContext db, Faker faker, LopHoc lop, List<int> hocSinhIds, List<BuoiHoc> daQua,
        DateOnly homNay, HashSet<int> loiDacBiet)
    {
        for (var i = -2; i <= 0; i++)
        {
            var thang = NgayGio.DauThang(homNay.Year, homNay.Month).AddMonths(i);
            var so = new SoHocTap { LopHocId = lop.Id, Thang = (short)thang.Month, Nam = (short)thang.Year };
            db.SoHocTap.Add(so);
            var quenChot = i == -1 && lop.Id % 8 == 0;
            if (i == 0 || quenChot) continue;

            var diemDanh = daQua.Where(x => x.Ngay.Month == thang.Month).SelectMany(x => x.DiemDanh).ToLookup(x => x.HocSinhId);
            var trungBinh = hocSinhIds.ToDictionary(id => id, id => TinhDiem.TrungBinh(diemDanh[id].Select(x => x.KetQua?.DiemKiemTra)));
            so.TrangThai = TrangThaiSo.DaChot;
            so.NguoiChotId = lop.PhanCong[0].NhanSuId;
            so.NgayChot = DateTime.SpecifyKind(thang.AddMonths(1).AddDays(1).ToDateTime(new TimeOnly(3, 0)), DateTimeKind.Utc);
            so.ChiTiet = hocSinhIds.Select(id =>
            {
                var diem = trungBinh[id];
                var yeu = diem < 4.5m;
                return new ChiTietSoHocTap
                {
                    HocSinhId = id,
                    DiemTrungBinh = diem,
                    SoBuoiNghi = (short)diemDanh[id].Count(x => x.TrangThai == TrangThaiDiemDanh.Nghi),
                    SoLoi = (short)diemDanh[id].Sum(x => x.Loi.Count),
                    SoLoiDacBiet = (short)diemDanh[id].Sum(x => x.Loi.Count(l => loiDacBiet.Contains(l.LoaiLoiId))),
                    XepHang = TinhDiem.XepHang(diem, trungBinh.Values),
                    MucTiepThu = diem < 3.5m ? MucTiepThu.RatCham : yeu ? MucTiepThu.Cham : diem >= 8 ? MucTiepThu.Nhanh : MucTiepThu.BinhThuong,
                    TangCuong = yeu,
                    NhanXet = yeu ? "Còn hổng kiến thức cơ bản, làm bài chậm." : null,
                    GiaiPhap = yeu ? "Học lớp tăng cường, giáo viên kiểm tra lại lý thuyết đầu buổi." : null,
                    NguoiTraoDoi = yeu ? "Quản sinh của lớp" : null,
                    NgayTraoDoi = yeu ? thang.AddMonths(1).AddDays(-1) : null,
                    NoiDungTraoDoi = yeu ? "Báo tình hình điểm và đề nghị phụ huynh nhắc con làm bài tập." : null,
                    MucQuanTam = yeu ? faker.PickRandom<MucQuanTam>() : null
                };
            }).ToList();
        }
    }
}
