import dayjs from 'dayjs';
import type { ApiBuoiHocDto } from '../types/api';
import { formatDateVN, toApiDate } from './format';

/** Giờ học của buổi, ví dụ "14:00 - 16:45" */
export function ghiGioHoc(b: ApiBuoiHocDto): string {
  return `${b.gioBatDau.slice(0, 5)} - ${b.gioKetThuc.slice(0, 5)}`;
}

/** Ngày của buổi kèm thứ, ví dụ "Thứ 2, 07/12/2026" */
export function ghiNgayHoc(ngay: string): string {
  const thu = dayjs(ngay).day();
  return `${thu === 0 ? 'Chủ nhật' : `Thứ ${thu + 1}`}, ${formatDateVN(ngay)}`;
}

/** Trạng thái của buổi để hiện thẻ màu */
export function ghiTrangThaiBuoi(b: ApiBuoiHocDto): { chu: string; mau: string } {
  if (b.trangThai === 'DaHuy') return { chu: 'Đã hủy', mau: 'default' };
  if (b.trangThai === 'ChuaHoc') {
    return b.ngay > toApiDate()
      ? { chu: 'Chưa đến ngày', mau: 'default' }
      : { chu: 'Chưa điểm danh', mau: 'gold' };
  }
  if (b.thieuKetQua) return { chu: 'Còn thiếu điểm', mau: 'orange' };
  return { chu: 'Đã đủ', mau: 'green' };
}

/** Đường dẫn mở đúng buổi học ở màn hình Điểm danh */
export function duongDanDiemDanh(b: ApiBuoiHocDto): string {
  return `/diem-danh-ket-qua?ngay=${b.ngay}&buoi=${b.id}`;
}
