// Kiểu dữ liệu gửi lên và trả về của máy chủ API

export type ApiHinhThucLop = 'ChinhKhoa' | 'PhanHoa' | 'TangCuong' | 'HocDuoi';
export type ApiHinhThucNop = 'TienMat' | 'ChuyenKhoan';
export type ApiLoaiXepLop = 'HocChinh' | 'HocDuoi';
export type ApiNhiemVu = 'GiaoVienChinh' | 'GiaoVienDayThay' | 'QuanSinh';
export type ApiQuanHe = 'Bo' | 'Me' | 'Khac';
export type ApiTrangThaiDangKy = 'DangKy' | 'DaDung';
export type ApiTrangThaiHocSinh =
  | 'ChoXepLop'
  | 'DangHoc'
  | 'TamNghi'
  | 'DinhChi'
  | 'NghiHan'
  | 'ChuyenCoSo';
export type ApiTrangThaiLop = 'DangMo' | 'DaDong';
export type ApiTrangThaiTaiKhoan = 'HoatDong' | 'DaKhoa';

export interface ApiCoSo {
  id: number;
  maCoSo: string | null;
  tenCoSo: string | null;
  diaChi: string | null;
  soDienThoai: string | null;
}

export interface ApiMonHoc {
  id: number;
  maMon: string | null;
  tenMon: string | null;
}

export interface ApiVaiTro {
  id: number;
  maVaiTro: string | null;
  tenVaiTro: string | null;
}

export interface ApiNhanSuDto {
  id: number;
  hoTen: string | null;
}

export interface ApiVaiTroCoSoDto {
  maVaiTro: string | null;
  tenVaiTro: string | null;
  coSoId: number | null;
  tenCoSo: string | null;
}

export interface ApiNguoiDungDto {
  id: number;
  hoTen: string | null;
  tenDangNhap: string | null;
  phaiDoiMatKhau: boolean;
  vaiTro: ApiVaiTroCoSoDto[] | null;
}

export interface ApiDangNhapDto {
  tenDangNhap: string;
  matKhau: string;
}

export interface ApiKetQuaDangNhapDto {
  token: string | null;
  hetHan: string;
  nguoiDung: ApiNguoiDungDto;
}

export interface ApiDoiMatKhauDto {
  matKhauCu: string;
  matKhauMoi: string;
}

export interface ApiGanVaiTroDto {
  maVaiTro: string;
  coSoId: number | null;
}

export interface ApiTaiKhoanDto {
  id: number;
  hoTen: string | null;
  soDienThoai: string | null;
  tenDangNhap: string | null;
  trangThai: ApiTrangThaiTaiKhoan;
  phaiDoiMatKhau: boolean;
  vaiTro: ApiVaiTroCoSoDto[] | null;
}

export interface ApiTaiKhoanTaoDto {
  hoTen: string;
  soDienThoai?: string | null;
  vaiTro: ApiGanVaiTroDto[];
  tenDangNhap: string;
}

export interface ApiTaiKhoanSuaDto {
  hoTen: string;
  soDienThoai?: string | null;
  vaiTro: ApiGanVaiTroDto[];
}

export interface ApiMatKhauTamDto {
  id: number;
  tenDangNhap: string | null;
  matKhauTam: string | null;
}

export interface ApiTrangKetQua<T> {
  duLieu: T[] | null;
  tongSo: number;
  trang: number;
  soDong: number;
}

export interface ApiPhuHuynhDto {
  id: number;
  hoTen: string | null;
  soDienThoai: string | null;
  quanHe: ApiQuanHe;
}

export interface ApiPhuHuynhNhapDto {
  id?: number | null;
  hoTen: string;
  soDienThoai: string;
  quanHe: ApiQuanHe;
}

export interface ApiDatCocDto {
  id: number;
  soTien: number;
  ngayNop: string;
  hinhThuc: ApiHinhThucNop;
  nguoiThu: string | null;
  ngayTra: string | null;
  soTienTra: number | null;
}

export interface ApiDatCocNhapDto {
  soTien: number;
  ngayNop: string;
  hinhThuc: ApiHinhThucNop;
}

export interface ApiLopDangHocDto {
  xepLopId: number;
  lopHocId: number;
  tenLop: string | null;
  hinhThuc: ApiHinhThucLop;
  loai: ApiLoaiXepLop;
  ngayBatDau: string;
  ngayKetThuc: string | null;
}

export interface ApiDangKyHocDto {
  id: number;
  monHocId: number;
  tenMon: string | null;
  ngayDangKy: string;
  diemDauVao: number | null;
  trangThai: ApiTrangThaiDangKy;
  lop: ApiLopDangHocDto[] | null;
}

export interface ApiLichSuTrangThaiDto {
  trangThai: ApiTrangThaiHocSinh;
  tenCoSo: string | null;
  ngayApDung: string;
  lyDo: string | null;
  nguoiCapNhat: string | null;
}

export interface ApiHocSinhDongDto {
  id: number;
  maHs: string | null;
  hoTen: string | null;
  khoi: number;
  truong: string | null;
  coSoId: number;
  tenCoSo: string | null;
  trangThai: ApiTrangThaiHocSinh;
  daDatCoc: boolean;
  monHoc: string[] | null;
}

export interface ApiHocSinhChiTietDto {
  id: number;
  maHs: string | null;
  hoTen: string | null;
  khoi: number;
  truong: string | null;
  diaChi: string | null;
  coSoId: number;
  tenCoSo: string | null;
  ngayDangKy: string;
  trangThai: ApiTrangThaiHocSinh;
  ghiChu: string | null;
  phuHuynh: ApiPhuHuynhDto[] | null;
  monDangKy: ApiDangKyHocDto[] | null;
  datCoc: ApiDatCocDto[] | null;
  lichSu: ApiLichSuTrangThaiDto[] | null;
}

export interface ApiHocSinhTaoDto {
  hoTen: string;
  truong?: string | null;
  khoi: number;
  diaChi?: string | null;
  ghiChu?: string | null;
  phuHuynh: ApiPhuHuynhNhapDto[];
  coSoId: number;
  ngayDangKy?: string | null;
  monHocIds: number[];
  hocPhanHoa: boolean;
  datCoc?: ApiDatCocNhapDto;
  xacNhanTrung: boolean;
}

export interface ApiHocSinhSuaDto {
  hoTen: string;
  truong?: string | null;
  khoi: number;
  diaChi?: string | null;
  ghiChu?: string | null;
  phuHuynh: ApiPhuHuynhNhapDto[];
}

export interface ApiDoiTrangThaiDto {
  trangThai: ApiTrangThaiHocSinh;
  ngayApDung: string;
  lyDo: string;
  coSoMoiId?: number | null;
}

export interface ApiKetQuaDoiTrangThaiDto {
  trangThai: ApiTrangThaiHocSinh;
  tienCocChoQuyetToan: number | null;
}

export interface ApiLichHocDto {
  thu: number;
  gioBatDau: string;
  gioKetThuc: string;
  phong: string | null;
}

export interface ApiLichHocNhapDto {
  thu: number;
  gioBatDau: string;
  gioKetThuc: string;
  phong?: string | null;
}

export interface ApiPhanCongDto {
  id: number;
  nhanSuId: number;
  hoTen: string | null;
  nhiemVu: ApiNhiemVu;
  tuNgay: string;
  denNgay: string | null;
}

export interface ApiPhanCongNhapDto {
  nhanSuId: number;
  nhiemVu: ApiNhiemVu;
  tuNgay: string;
  denNgay?: string | null;
}

export interface ApiLopHocDongDto {
  id: number;
  maLop: string | null;
  tenLop: string | null;
  khoi: number;
  monHocId: number;
  tenMon: string | null;
  coSoId: number;
  tenCoSo: string | null;
  namHoc: string | null;
  hinhThuc: ApiHinhThucLop;
  siSo: number;
  siSoToiDa: number;
  trangThai: ApiTrangThaiLop;
  giaoVien: string[] | null;
  quanSinh: string[] | null;
}

export interface ApiLopHocChiTietDto {
  id: number;
  maLop: string | null;
  tenLop: string | null;
  khoi: number;
  monHocId: number;
  tenMon: string | null;
  coSoId: number;
  tenCoSo: string | null;
  namHoc: string | null;
  hinhThuc: ApiHinhThucLop;
  siSo: number;
  siSoToiDa: number;
  diemDauVaoTu: number | null;
  diemDauVaoDen: number | null;
  diemChuan: number;
  diemQuaKscl: number;
  donGia: number | null;
  ngayKhaiGiang: string;
  trangThai: ApiTrangThaiLop;
  lichHoc: ApiLichHocDto[] | null;
  phanCong: ApiPhanCongDto[] | null;
}

export interface ApiLopHocTaoDto {
  tenLop: string;
  siSoToiDa: number;
  diemDauVaoTu?: number | null;
  diemDauVaoDen?: number | null;
  diemChuan: number;
  diemQuaKscl: number;
  donGia?: number | null;
  ngayKhaiGiang: string;
  lichHoc: ApiLichHocNhapDto[];
  coSoId: number;
  monHocId: number;
  khoi: number;
  namHoc: string;
  hinhThuc: ApiHinhThucLop;
}

export interface ApiLopHocSuaDto {
  tenLop: string;
  siSoToiDa: number;
  diemDauVaoTu?: number | null;
  diemDauVaoDen?: number | null;
  diemChuan: number;
  diemQuaKscl: number;
  donGia?: number | null;
  ngayKhaiGiang: string;
  lichHoc: ApiLichHocNhapDto[];
}

export interface ApiHocSinhTrongLopDto {
  xepLopId: number;
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  truong: string | null;
  trangThai: ApiTrangThaiHocSinh;
  loai: ApiLoaiXepLop;
  ngayBatDau: string;
  daXacNhanDat: boolean;
}

export interface ApiHocSinhChoLopDto {
  dangKyHocId: number;
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  truong: string | null;
  trangThai: ApiTrangThaiHocSinh;
  diemDauVao: number | null;
  diemXepLop: number | null;
}

export interface ApiLopConChoDto {
  id: number;
  maLop: string | null;
  tenLop: string | null;
  hinhThuc: ApiHinhThucLop;
  siSo: number;
  siSoToiDa: number;
  diemDauVaoTu: number | null;
  diemDauVaoDen: number | null;
  ngayKhaiGiang: string;
  daHocHon2Tuan: boolean;
  lichHoc: ApiLichHocDto[] | null;
  conTrong: number;
}

export interface ApiHocDuoiDto {
  xepLopId: number;
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  lopHocId: number;
  tenLop: string | null;
  ngayBatDau: string;
  nguoiXacNhanDat: string | null;
  lopHocDuoi: string | null; // Lớp học đuổi đang học, null là chưa xếp
  dangKyHocId: number;
}

export interface ApiNhapDiemDto {
  dangKyHocId: number;
  diem: number | null;
}

export interface ApiXepLopDto {
  dangKyHocId: number;
  lopHocId: number;
  ngayBatDau: string;
}

export interface ApiChuyenLopDto {
  lopHocId: number;
  ngayChuyen: string;
}

export interface ApiKetQuaXepLopDto {
  xepLopId: number;
  loai: ApiLoaiXepLop;
  thongBao: string | null;
}

// ----- Buổi học, điểm danh, kết quả buổi học -----

export type ApiTrangThaiBuoi = 'ChuaHoc' | 'DaHoc' | 'DaHuy';
export type ApiTrangThaiDiemDanh = 'CoMat' | 'Nghi' | 'HocBu';
export type ApiYThuc = 'Tot' | 'BinhThuong' | 'ChuaTot';
export type ApiGioVe = 'DungGio' | 'GiuLai' | 'TangCuong';

export interface ApiBuoiHocDto {
  id: number;
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  ngay: string;
  gioBatDau: string;
  gioKetThuc: string;
  phong: string | null;
  coKiemTra: boolean;
  trangThai: ApiTrangThaiBuoi;
  soCoMat: number;
  soNghi: number;
  thieuKetQua: boolean;
}

export interface ApiBuoiHocSuaDto {
  gioBatDau: string;
  gioKetThuc: string;
  phong: string | null;
  coKiemTra: boolean;
}

export interface ApiBuoiHocThemDto extends ApiBuoiHocSuaDto {
  ngay: string;
}

export interface ApiLienHeDto {
  hoTen: string | null;
  soDienThoai: string | null;
  quanHe: ApiQuanHe;
}

export interface ApiDiemDanhDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  trangThai: ApiTrangThaiDiemDanh | null; // null là chưa điểm danh
  lyDoNghi: string | null; // Nghỉ mà để trống là chưa xin phép
  ngayHocBu: string | null;
  nguoiDayBuId: number | null;
  nguoiDayBu: string | null;
  phuHuynh: ApiLienHeDto[];
}

export interface ApiBangDiemDanhDto {
  buoi: ApiBuoiHocDto;
  duocSua: boolean;
  hocSinh: ApiDiemDanhDto[];
}

export interface ApiDiemDanhNhapDto {
  hocSinhId: number;
  trangThai: ApiTrangThaiDiemDanh;
  lyDoNghi: string | null;
  ngayHocBu: string | null;
  nguoiDayBuId: number | null;
}

export interface ApiLoaiLoi {
  id: number;
  maLoi: string | null;
  tenLoi: string | null;
  laLoiDacBiet: boolean;
}

export interface ApiKetQuaDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  diemDanh: ApiTrangThaiDiemDanh;
  diemKiemTra: number | null;
  khongKiemTra: boolean;
  yThuc: ApiYThuc | null;
  gioVe: ApiGioVe | null;
  nguoiTraoDoi: string | null;
  ghiChu: string | null;
  loaiLoiIds: number[];
  duoiDiemChuan: boolean;
  canGoiPhuHuynh: boolean;
  baoQuanLy: boolean;
  diemTrungBinhThang: number | null;
}

export interface ApiBangKetQuaDto {
  buoi: ApiBuoiHocDto;
  duocSua: boolean;
  diemChuan: number;
  hocSinh: ApiKetQuaDto[];
}

export interface ApiKetQuaNhapDto {
  hocSinhId: number;
  diemKiemTra: number | null;
  khongKiemTra: boolean;
  yThuc: ApiYThuc | null;
  gioVe: ApiGioVe | null;
  nguoiTraoDoi: string | null;
  ghiChu: string | null;
  loaiLoiIds: number[];
}

// ----- Khảo sát chất lượng theo chương -----

export interface ApiChuongDto {
  id: number;
  monHocId: number;
  khoi: number;
  thuTu: number;
  tenChuong: string | null;
}

export interface ApiChuongNhapDto {
  monHocId: number;
  khoi: number;
  thuTu: number;
  tenChuong: string;
}

export interface ApiLanThiDto {
  id: number;
  lanThi: number;
  ngayThi: string;
  diemQua: number;
  soHocSinh: number;
  soDaNhap: number;
}

export interface ApiKsclChuongDto {
  chuongId: number;
  thuTu: number;
  tenChuong: string | null;
  lanThi: ApiLanThiDto[];
  soDat: number;
  soChuaDat: number;
}

export interface ApiDiemKsclDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  diem: number | null;
  vang: boolean;
  dat: boolean | null;
  daDatChuong: boolean;
}

export interface ApiBangKsclDto {
  id: number;
  lopHocId: number;
  tenLop: string | null;
  chuongId: number;
  tenChuong: string | null;
  lanThi: number;
  ngayThi: string;
  diemQua: number;
  duocSua: boolean;
  hocSinh: ApiDiemKsclDto[];
}

export interface ApiDiemKsclNhapDto {
  hocSinhId: number;
  diem: number | null;
  vang: boolean;
}

// ----- Sổ học tập tháng -----

export type ApiTrangThaiSo = 'DangLap' | 'DaChot';
export type ApiMucTiepThu = 'RatCham' | 'Cham' | 'BinhThuong' | 'Nhanh';
export type ApiMucQuanTam = 'RatQuanTam' | 'CoQuanTam' | 'BinhThuong' | 'KhongQuanTam';

/** Phần đánh giá do giáo viên, quản sinh nhập trong sổ tháng */
export interface ApiChiTietSoNhapDto {
  hocSinhId: number;
  mucTiepThu: ApiMucTiepThu | null;
  tangCuong: boolean;
  nhanXet: string | null;
  giaiPhap: string | null;
  nguoiTraoDoi: string | null;
  ngayTraoDoi: string | null;
  noiDungTraoDoi: string | null;
  mucQuanTam: ApiMucQuanTam | null;
  yKienPhuHuynh: string | null;
  lyDoKhongLienLac: string | null;
}

export interface ApiChiTietSoDto extends ApiChiTietSoNhapDto {
  maHs: string | null;
  hoTen: string | null;
  phuHuynh: ApiLienHeDto[];
  diemTrungBinh: number | null;
  soBuoiNghi: number;
  soLoi: number;
  soLoiDacBiet: number;
  xepHang: number | null;
  goiYYeu: boolean; // Điểm thấp liên tục, nên cho học tăng cường
}

export interface ApiSoHocTapDto {
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  thang: number;
  nam: number;
  trangThai: ApiTrangThaiSo;
  nguoiChot: string | null;
  ngayChot: string | null;
  duocSua: boolean;
  buoiThieu: ApiBuoiHocDto[];
  hocSinh: ApiChiTietSoDto[];
}

// ----- Học phí -----

export type ApiLoaiGiam = 'KhuyenHoc' | 'MienHocPhi';
export type ApiLoaiPhieu = 'HangThang' | 'HocDuoi';
export type ApiTrangThaiPhieu = 'ChuaNop' | 'NopMotPhan' | 'DaNop';
export type ApiHinhThucThanhToan = 'TienMat' | 'ChuyenKhoan' | 'TruCoc' | 'TruHoanPhi';

export interface ApiGiamHocPhiDto {
  id: number;
  dangKyHocId: number;
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  tenMon: string | null;
  loai: ApiLoaiGiam;
  phanTram: number;
  lyDo: string | null;
  tuNgay: string;
  denNgay: string | null;
  nguoiDuyet: string | null;
}

export interface ApiGiamHocPhiNhapDto {
  dangKyHocId: number;
  loai: ApiLoaiGiam;
  phanTram: number;
  lyDo: string;
  tuNgay: string;
  denNgay: string | null;
}

export interface ApiChiTietHocPhiDto {
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  soBuoi: number;
  donGia: number;
  loaiGiam: ApiLoaiGiam | null;
  phanTramGiam: number;
  tienGiayKiemTra: number;
  thanhTien: number;
}

export interface ApiThanhToanDto {
  id: number;
  soTien: number;
  ngayNop: string;
  hinhThuc: ApiHinhThucThanhToan;
  nguoiThu: string | null;
  ghiChu: string | null;
}

export interface ApiPhieuHocPhiDto {
  id: number; // Bằng 0 là phiếu xem trước, chưa phát hành
  soPhieu: string | null;
  loai: ApiLoaiPhieu;
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  khoi: number;
  coSoId: number;
  thang: number;
  nam: number;
  ngayPhatHanh: string;
  hanNop: string;
  chiTiet: ApiChiTietHocPhiDto[];
  dieuChinh: number;
  lyDoDieuChinh: string | null;
  matKhuyenHoc: boolean; // Quá hạn mà chưa nộp đủ nên bỏ khuyến học
  tongTien: number;
  daNop: number;
  conNo: number;
  trangThai: ApiTrangThaiPhieu;
  noThangTruoc: number; // Chỉ để nhắc, không cộng vào tổng tiền
  thanhToan: ApiThanhToanDto[];
}

export interface ApiTongHopHocPhiDto {
  soPhieu: number;
  soPhieuDaNop: number;
  phaiThu: number;
  daThu: number;
  conNo: number;
}

export interface ApiHocDuoiHocPhiDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  ngayBatDau: string;
  daHocXong: boolean;
  soBuoiCoMat: number;
  phieuId: number | null;
}

export interface ApiTinhLaiHocDuoiDto {
  phieu: ApiPhieuHocPhiDto;
  truVaoNo: number;
  thuaTien: number;
  thieuTien: number;
}

export interface ApiThuTienDto {
  soTien: number;
  ngayNop: string;
  hinhThuc: 'TienMat' | 'ChuyenKhoan';
  ghiChu: string | null;
}

export interface ApiKetQuaThuTienDto {
  phieu: ApiPhieuHocPhiDto;
  daMoDinhChi: boolean;
}

export interface ApiCongNoDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  khoi: number;
  trangThai: ApiTrangThaiHocSinh;
  soPhieuNo: number;
  tongNo: number;
  hanNopCuNhat: string | null;
  noQuaHaiThang: boolean;
}

export interface ApiHocPhiHocSinhDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  trangThai: ApiTrangThaiHocSinh;
  phuHuynh: ApiLienHeDto[];
  tongNo: number;
  tienCoc: number | null;
  phieu: ApiPhieuHocPhiDto[];
}

export interface ApiKhoanHoanDto {
  soPhieu: string | null;
  tenLop: string | null;
  tenMon: string | null;
  soBuoi: number;
  donGia: number;
  soTien: number;
}

export interface ApiQuyetToanDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  ngayNghi: string;
  khoanHoan: ApiKhoanHoanDto[];
  tongHoan: number;
  tienCoc: number;
  tongNo: number;
  traPhuHuynh: number;
  conPhaiNop: number;
  luuY: string | null;
}

// ----- Rà soát dữ liệu nhập thiếu -----

export type ApiLoaiCanhBao =
  | 'ThieuDiemDanh'
  | 'ThieuKetQua'
  | 'ThieuDiemKscl'
  | 'ChuaChotSo'
  | 'ThieuThongTin'
  | 'NghiQuaNua';
export type ApiTrangThaiCanhBao = 'ChuaXuLy' | 'DaXuLy';

export interface ApiCanhBaoDto {
  id: number;
  loai: ApiLoaiCanhBao;
  noiDung: string | null;
  trangThai: ApiTrangThaiCanhBao;
  ngayTao: string;
  ngayXuLy: string | null;
  // Các mã để mở đúng màn hình nhập bổ sung
  lopHocId: number | null;
  tenLop: string | null;
  buoiHocId: number | null;
  baiKsclId: number | null;
  thang: number | null;
  nam: number | null;
  hocSinhId: number | null;
}

export interface ApiKetQuaRaSoatDto {
  soMoi: number;
  soDaDong: number;
  soConLai: number;
}

// ----- Báo cáo học tập -----

export interface ApiBaoCaoLopDto {
  lopHocId: number;
  tenLop: string | null;
  khoi: number;
  tenMon: string | null;
  giaoVien: string[];
  soHocSinh: number;
  soBuoi: number;
  tyLeDiHoc: number | null;
  diemTrungBinh: number | null;
  soLoi: number;
  soLoiDacBiet: number;
  soEmYeu: number;
  trangThaiSo: ApiTrangThaiSo;
}

export interface ApiBaoCaoCoSoDto {
  coSoId: number;
  tenCoSo: string | null;
  thang: number;
  nam: number;
  soLop: number;
  soHocSinh: number;
  tyLeDiHoc: number | null;
  diemTrungBinh: number | null;
  soLoiDacBiet: number;
  soEmYeu: number;
  soSoChuaChot: number;
  soCanhBao: number;
  lop: ApiBaoCaoLopDto[];
}

export interface ApiNhanXetAiDto {
  hocSinhId: number | null; // Để trống là nhận xét chung cả lớp
  maHs: string | null;
  hoTen: string | null;
  noiDung: string | null;
  canChuY: boolean;
  thoiGian: string;
}

export interface ApiBaoCaoChiTietLopDto {
  so: ApiSoHocTapDto;
  kscl: ApiKsclChuongDto[];
  nhanXetAi: ApiNhanXetAiDto[];
}

export interface ApiBuoiCuaHocSinhDto {
  ngay: string;
  trangThai: ApiTrangThaiDiemDanh;
  lyDoNghi: string | null;
  diem: number | null;
  yThuc: ApiYThuc | null;
  loi: string[];
  ghiChu: string | null;
}

export interface ApiKsclCuaHocSinhDto {
  tenChuong: string | null;
  lanThi: number;
  ngayThi: string;
  diem: number | null;
  diemQua: number;
  dat: boolean;
}

export interface ApiHocTapMonDto {
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  tongKet: ApiChiTietSoDto | null;
  buoi: ApiBuoiCuaHocSinhDto[];
  kscl: ApiKsclCuaHocSinhDto[];
  nhanXetAi: string | null;
}

export interface ApiBaoCaoHocSinhDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  khoi: number;
  tenCoSo: string | null;
  trangThai: ApiTrangThaiHocSinh;
  thang: number;
  nam: number;
  mon: ApiHocTapMonDto[];
}

export interface ApiHocSinhCanChuYDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  coSoId: number;
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  diemTrungBinh: number | null;
  soBuoi: number;
  soBuoiNghi: number;
  soLoi: number;
  soLoiDacBiet: number;
  lyDo: string[];
}

export interface ApiViecCanXemDto {
  thoiGian: string;
  noiDung: string | null;
  hocSinhId: number | null;
  lopHocId: number | null;
}

export interface ApiDanhBaHocSinhDto {
  hocSinhId: number;
  maHs: string | null;
  hoTen: string | null;
  lop: string[];
}

// ----- Trợ lý AI -----

export interface ApiHoiDapAiDto {
  id: number;
  cauHoi: string | null;
  cauTraLoi: string | null; // Để trống khi dịch vụ AI bị lỗi
  thoiGian: string;
}

/** Câu trả lời của dịch vụ trợ lý AI */
export interface ApiTraLoiAiDto {
  id: number | null; // Để trống khi không lưu được vào lịch sử
  cauTraLoi: string;
  nguon: string[]; // Số liệu đã dùng để trả lời
  bang?: ApiDongSoLieuAiDto[]; // Có dòng khi câu hỏi tìm theo danh sách học sinh
}

export interface ApiDongSoLieuAiDto {
  maHs: string;
  hoTen: string | null;
  coSo: string;
  lop: string;
  mon: string;
  diemTrungBinh: number | null;
  soBuoiNghi: number;
  soLoiDacBiet: number;
}

// ----- Chấm công, lương (UC15, UC16) -----

export type ApiLoaiCong = 'DayChinh' | 'DayThay' | 'DayBu' | 'QuanSinh';
export type ApiTrangThaiKyLuong = 'DangChamCong' | 'DaDuyetCong' | 'DaChot';

export interface ApiKyLuongDto {
  coSoId: number;
  tenCoSo: string | null;
  thang: number;
  nam: number;
  trangThai: ApiTrangThaiKyLuong;
  nguoiDuyet: string | null;
  ngayDuyet: string | null;
  nguoiChot: string | null;
  ngayChot: string | null;
  lyDoMoLai: string | null;
  soCongPhatSinh: number; // Buổi công có thêm sau khi đã duyệt nên chưa nằm trong kỳ
}

export interface ApiChamCongDto {
  id: number;
  nhanSuId: number;
  hoTen: string | null;
  buoiHocId: number;
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  tenCoSo: string | null;
  loai: ApiLoaiCong;
  ngay: string;
  ngayBuoiHoc: string; // Khác ngay khi là dạy bù
  gioBatDau: string;
  gioKetThuc: string;
  duocTinh: boolean;
  baoSai: string | null;
  choXuLy: boolean;
  ghiChu: string | null;
  nguoiSua: string | null;
}

export interface ApiBangCongDto {
  ky: ApiKyLuongDto;
  soBuoiChuaDiemDanh: number;
  cong: ApiChamCongDto[];
}

export interface ApiChamCongThemDto {
  buoiHocId: number;
  nhanSuId: number;
  loai: ApiLoaiCong;
  ghiChu: string;
}

export interface ApiMucLuongDto {
  nhanSuId: number;
  hoTen: string | null;
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  loai: ApiLoaiCong;
  soBuoi: number;
  donGia: number | null;
  apDungTu: string | null;
  soBuoiThieuMuc: number;
}

export interface ApiMucLuongNhapDto {
  nhanSuId: number;
  lopHocId: number;
  loai: ApiLoaiCong;
  donGia: number;
  apDungTu: string;
}

export interface ApiChiTietLuongDto {
  lopHocId: number;
  tenLop: string | null;
  tenMon: string | null;
  loai: ApiLoaiCong;
  soBuoi: number;
  donGia: number | null;
  thanhTien: number;
}

export interface ApiBangLuongDto {
  nhanSuId: number;
  hoTen: string | null;
  soBuoi: number;
  chiTiet: ApiChiTietLuongDto[];
  tienCong: number;
  dieuChinh: number;
  lyDoDieuChinh: string | null;
  tongTien: number;
  thieuMucLuong: boolean;
}

export interface ApiBangLuongThangDto {
  ky: ApiKyLuongDto;
  nhanSu: ApiBangLuongDto[];
  tongTien: number;
}

export interface ApiCongCuaToiDto {
  ky: ApiKyLuongDto;
  cong: ApiChamCongDto[];
  luong: ApiBangLuongDto | null; // Chỉ có khi kỳ đã chốt
}

export interface ApiLuongNhanSuDto {
  nhanSuId: number;
  hoTen: string | null;
  coSo: { coSoId: number; tenCoSo: string | null; soBuoi: number; tongTien: number }[];
  soBuoi: number;
  tongTien: number;
  thieuMucLuong: boolean;
}

export interface ApiTongHopLuongDto {
  ky: ApiKyLuongDto[];
  nhanSu: ApiLuongNhanSuDto[];
  tongTien: number;
}
