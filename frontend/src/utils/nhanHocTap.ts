import type {
  ApiGioVe,
  ApiLienHeDto,
  ApiMucQuanTam,
  ApiMucTiepThu,
  ApiQuanHe,
  ApiTrangThaiDiemDanh,
  ApiYThuc,
} from '../types/api';

// Chữ hiện trên màn hình cho các giá trị máy chủ trả về trong phần sổ học tập

export const NHAN_DIEM_DANH: Record<ApiTrangThaiDiemDanh, string> = {
  CoMat: 'Có mặt',
  Nghi: 'Nghỉ',
  HocBu: 'Học bù',
};

export const NHAN_Y_THUC: Record<ApiYThuc, string> = {
  Tot: 'Tốt',
  BinhThuong: 'Bình thường',
  ChuaTot: 'Chưa tốt',
};

export const NHAN_GIO_VE: Record<ApiGioVe, string> = {
  DungGio: 'Về đúng giờ',
  GiuLai: 'Giữ lại',
  TangCuong: 'Học tăng cường',
};

export const NHAN_TIEP_THU: Record<ApiMucTiepThu, string> = {
  Nhanh: 'Nhanh',
  BinhThuong: 'Bình thường',
  Cham: 'Chậm',
  RatCham: 'Rất chậm',
};

export const NHAN_QUAN_TAM: Record<ApiMucQuanTam, string> = {
  RatQuanTam: 'Rất quan tâm',
  CoQuanTam: 'Có quan tâm',
  BinhThuong: 'Bình thường',
  KhongQuanTam: 'Không quan tâm',
};

const NHAN_QUAN_HE: Record<ApiQuanHe, string> = { Bo: 'Bố', Me: 'Mẹ', Khac: 'Người thân' };

/** Đổi bảng nhãn thành danh sách lựa chọn cho ô Select hoặc Radio */
export function taoLuaChon<K extends string>(
  nhan: Record<K, string>,
): { value: K; label: string }[] {
  return (Object.keys(nhan) as K[]).map((value) => ({ value, label: nhan[value] }));
}

/** Ghi liên hệ phụ huynh, ví dụ "Mẹ Nguyễn Thị A: 0900000001" */
export function ghiLienHe(p: ApiLienHeDto): string {
  return `${NHAN_QUAN_HE[p.quanHe]} ${p.hoTen ?? ''}: ${p.soDienThoai ?? ''}`;
}

/** Ghi tỉ lệ phần trăm, ví dụ "93,9%" */
export function ghiPhanTram(tyLe: number | null): string {
  return tyLe === null ? '-' : `${tyLe.toLocaleString('vi-VN')}%`;
}
