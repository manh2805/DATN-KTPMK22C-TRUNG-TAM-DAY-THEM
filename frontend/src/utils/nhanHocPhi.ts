import type {
  ApiHinhThucThanhToan,
  ApiLoaiGiam,
  ApiLoaiPhieu,
  ApiPhieuHocPhiDto,
  ApiTrangThaiPhieu,
} from '../types/api';

// Chữ hiện trên màn hình cho các giá trị máy chủ trả về trong phần học phí

export const NHAN_LOAI_PHIEU: Record<ApiLoaiPhieu, string> = {
  HangThang: 'Phiếu tháng',
  HocDuoi: 'Phiếu học đuổi',
};

export const NHAN_TRANG_THAI_PHIEU: Record<ApiTrangThaiPhieu, string> = {
  ChuaNop: 'Chưa nộp',
  NopMotPhan: 'Nộp một phần',
  DaNop: 'Đã nộp',
};

export const MAU_TRANG_THAI_PHIEU: Record<ApiTrangThaiPhieu, string> = {
  ChuaNop: 'orange',
  NopMotPhan: 'blue',
  DaNop: 'green',
};

export const NHAN_LOAI_GIAM: Record<ApiLoaiGiam, string> = {
  KhuyenHoc: 'Khuyến học',
  MienHocPhi: 'Miễn học phí',
};

export const NHAN_HINH_THUC: Record<ApiHinhThucThanhToan, string> = {
  TienMat: 'Tiền mặt',
  ChuyenKhoan: 'Chuyển khoản',
  TruCoc: 'Trừ vào tiền cọc',
  TruHoanPhi: 'Trừ vào tiền hoàn',
};

/** Hai hình thức kế toán được chọn khi thu tiền */
export const HINH_THUC_NOP = [
  { value: 'TienMat', label: NHAN_HINH_THUC.TienMat },
  { value: 'ChuyenKhoan', label: NHAN_HINH_THUC.ChuyenKhoan },
];

/** Tên phiếu, ví dụ "Phiếu tháng 12/2026" */
export function ghiTenPhieu(p: ApiPhieuHocPhiDto): string {
  return `${p.loai === 'HangThang' ? 'Phiếu tháng' : 'Phiếu học đuổi tháng'} ${p.thang}/${p.nam}`;
}

/**
 * Số còn nợ nếu phụ huynh nộp vào ngày đã chọn. Nộp trong hạn thì được giữ khuyến học,
 * kể cả khi hôm nay kế toán mới nhập.
 */
export function tinhConNoTheoNgay(p: ApiPhieuHocPhiDto, ngayNop: string): number {
  if (!p.matKhuyenHoc || ngayNop > p.hanNop) return p.conNo;
  const khuyenHoc = p.chiTiet
    .filter((c) => c.loaiGiam === 'KhuyenHoc')
    .reduce((tong, c) => {
      const donGiaSauGiam = Math.round((c.donGia * (100 - c.phanTramGiam)) / 100);
      return tong + c.soBuoi * (c.donGia - donGiaSauGiam);
    }, 0);
  return Math.max(p.conNo - khuyenHoc, 0);
}
