namespace TrungTam.Api.Entities;

// Các danh sách giá trị cố định. Trong CSDL lưu bằng chữ, ví dụ 'DangHoc'.

public enum TrangThaiTaiKhoan { HoatDong, DaKhoa }

public enum HinhThucLop { ChinhKhoa, PhanHoa, TangCuong, HocDuoi }

public enum TrangThaiLop { DangMo, DaDong }

public enum NhiemVu { GiaoVienChinh, GiaoVienDayThay, QuanSinh }

public enum TrangThaiHocSinh { ChoXepLop, DangHoc, TamNghi, DinhChi, NghiHan, ChuyenCoSo }

public enum QuanHe { Bo, Me, Khac }

public enum HinhThucNop { TienMat, ChuyenKhoan }

public enum TrangThaiDangKy { DangKy, DaDung }

public enum LoaiXepLop { HocChinh, HocDuoi }

public enum LoaiPhi { ChinhKhoa, PhanHoa, HocDuoi, GiayKiemTra, DatCoc }

public enum TrangThaiBuoi { ChuaHoc, DaHoc, DaHuy }

public enum TrangThaiDiemDanh { CoMat, Nghi, HocBu }

public enum YThuc { Tot, BinhThuong, ChuaTot }

/// <summary>Về đúng giờ, giữ lại hoàn thiện lỗi, ở lại tăng cường.</summary>
public enum GioVe { DungGio, GiuLai, TangCuong }

public enum TrangThaiSo { DangLap, DaChot }

public enum MucTiepThu { RatCham, Cham, BinhThuong, Nhanh }

/// <summary>Mức độ quan tâm của phụ huynh.</summary>
public enum MucQuanTam { RatQuanTam, CoQuanTam, BinhThuong, KhongQuanTam }
