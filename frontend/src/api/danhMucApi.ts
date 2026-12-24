import type {
  ApiCoSo,
  ApiLoaiLoi,
  ApiMonHoc,
  ApiNhanSuDto,
  ApiNhiemVu,
  ApiVaiTro,
} from '../types/api';
import { apiClient } from './client';

export async function fetchDanhMucCoSo(): Promise<ApiCoSo[]> {
  const res = await apiClient.get<ApiCoSo[]>('/danh-muc/co-so');
  return res.data;
}

export async function fetchDanhMucMonHoc(): Promise<ApiMonHoc[]> {
  const res = await apiClient.get<ApiMonHoc[]>('/danh-muc/mon-hoc');
  return res.data;
}

export async function fetchDanhMucVaiTro(): Promise<ApiVaiTro[]> {
  const res = await apiClient.get<ApiVaiTro[]>('/danh-muc/vai-tro');
  return res.data;
}

export async function fetchDanhMucNhanSu(
  coSoId: number,
  nhiemVu: ApiNhiemVu,
): Promise<ApiNhanSuDto[]> {
  const res = await apiClient.get<ApiNhanSuDto[]>('/danh-muc/nhan-su', {
    params: { coSoId, nhiemVu },
  });
  return res.data;
}

/** 12 loại lỗi học tập dùng khi nhập kết quả buổi học (UC7) */
export async function fetchDanhMucLoaiLoi(): Promise<ApiLoaiLoi[]> {
  const res = await apiClient.get<ApiLoaiLoi[]>('/danh-muc/loai-loi');
  return res.data;
}
