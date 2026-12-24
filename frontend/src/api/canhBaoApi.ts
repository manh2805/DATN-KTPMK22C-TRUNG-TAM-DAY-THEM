import type {
  ApiCanhBaoDto,
  ApiKetQuaRaSoatDto,
  ApiLoaiCanhBao,
  ApiTrangKetQua,
  ApiTrangThaiCanhBao,
  ApiViecCanXemDto,
} from '../types/api';
import { apiClient } from './client';

/** Cảnh báo nhập thiếu của các lớp mình phụ trách, quản lý cơ sở thấy cả cơ sở (UC12) */
export async function layCanhBao(loc: {
  coSoId: number;
  loai?: ApiLoaiCanhBao;
  trangThai: ApiTrangThaiCanhBao;
  Trang: number;
  SoDong: number;
}): Promise<ApiTrangKetQua<ApiCanhBaoDto>> {
  const res = await apiClient.get<ApiTrangKetQua<ApiCanhBaoDto>>('/canh-bao', { params: loc });
  return res.data;
}

/** Rà soát ngay, không chờ đến giờ hẹn */
export async function raSoatNgay(coSoId: number): Promise<ApiKetQuaRaSoatDto> {
  const res = await apiClient.post<ApiKetQuaRaSoatDto>('/canh-bao/ra-soat', { coSoId });
  return res.data;
}

/** Đánh dấu đã xem xét em nghỉ quá nửa số buổi */
export async function danhDauDaXuLy(canhBaoId: number): Promise<void> {
  await apiClient.post(`/canh-bao/${canhBaoId}/da-xu-ly`);
}

/** Các việc hệ thống báo cho quản lý cơ sở trong 30 ngày gần đây */
export async function layViecCanXem(coSoId: number): Promise<ApiViecCanXemDto[]> {
  const res = await apiClient.get<ApiViecCanXemDto[]>('/bao-cao/viec-can-xem', {
    params: { CoSoId: coSoId },
  });
  return res.data;
}
