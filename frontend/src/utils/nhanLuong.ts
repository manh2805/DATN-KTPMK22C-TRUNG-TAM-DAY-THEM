import type { ApiLoaiCong, ApiTrangThaiKyLuong } from '../types/api';

// Chữ hiện trên màn hình cho các giá trị máy chủ trả về trong phần chấm công, lương

export const NHAN_LOAI_CONG: Record<ApiLoaiCong, string> = {
  DayChinh: 'Dạy chính',
  DayThay: 'Dạy thay',
  DayBu: 'Dạy bù',
  QuanSinh: 'Quản sinh',
};

export const NHAN_KY_LUONG: Record<ApiTrangThaiKyLuong, string> = {
  DangChamCong: 'Đang chấm công',
  DaDuyetCong: 'Đã duyệt công',
  DaChot: 'Đã chốt lương',
};

export const MAU_KY_LUONG: Record<ApiTrangThaiKyLuong, string> = {
  DangChamCong: 'orange',
  DaDuyetCong: 'blue',
  DaChot: 'green',
};
