import type { ApiChiTietSoNhapDto, ApiSoHocTapDto } from '../types/api';
import { apiClient } from './client';

const duongDan = (lopHocId: number, nam: number, thang: number) =>
  `/lop-hoc/${lopHocId}/so-hoc-tap/${nam}/${thang}`;

export async function laySoHocTap(
  lopHocId: number,
  nam: number,
  thang: number,
): Promise<ApiSoHocTapDto> {
  const res = await apiClient.get<ApiSoHocTapDto>(duongDan(lopHocId, nam, thang));
  return res.data;
}

/** Lưu nháp đánh giá, chỉ cần gửi những học sinh vừa sửa (UC9) */
export async function luuSoHocTap(
  lopHocId: number,
  nam: number,
  thang: number,
  danhSach: ApiChiTietSoNhapDto[],
): Promise<ApiSoHocTapDto> {
  const res = await apiClient.put<ApiSoHocTapDto>(duongDan(lopHocId, nam, thang), danhSach);
  return res.data;
}

export async function chotSoHocTap(
  lopHocId: number,
  nam: number,
  thang: number,
): Promise<ApiSoHocTapDto> {
  const res = await apiClient.post<ApiSoHocTapDto>(`${duongDan(lopHocId, nam, thang)}/chot`);
  return res.data;
}

export async function moLaiSoHocTap(
  lopHocId: number,
  nam: number,
  thang: number,
  lyDo: string,
): Promise<ApiSoHocTapDto> {
  const res = await apiClient.post<ApiSoHocTapDto>(`${duongDan(lopHocId, nam, thang)}/mo-lai`, {
    lyDo,
  });
  return res.data;
}
