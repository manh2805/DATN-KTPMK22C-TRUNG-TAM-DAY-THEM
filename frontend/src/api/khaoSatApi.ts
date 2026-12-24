import type {
  ApiBangKsclDto,
  ApiChuongDto,
  ApiChuongNhapDto,
  ApiDiemKsclNhapDto,
  ApiKsclChuongDto,
} from '../types/api';
import { apiClient } from './client';

export async function layChuong(monHocId: number, khoi: number): Promise<ApiChuongDto[]> {
  const res = await apiClient.get<ApiChuongDto[]>('/chuong', { params: { monHocId, khoi } });
  return res.data;
}

/** Thêm chương mới, hoặc sửa chương khi có id */
export async function luuChuong(id: number | null, dto: ApiChuongNhapDto): Promise<void> {
  if (id === null) {
    await apiClient.post('/chuong', dto);
  } else {
    await apiClient.put(`/chuong/${id}`, dto);
  }
}

/** Các chương của lớp, các lần thi và số học sinh đạt (UC8) */
export async function layKhaoSatCuaLop(lopHocId: number): Promise<ApiKsclChuongDto[]> {
  const res = await apiClient.get<ApiKsclChuongDto[]>(`/lop-hoc/${lopHocId}/kscl`);
  return res.data;
}

/** Xếp lịch lần thi tiếp theo của một chương. Ngày dạng yyyy-MM-dd. */
export async function themLanThi(
  lopHocId: number,
  chuongId: number,
  ngayThi: string,
): Promise<ApiBangKsclDto> {
  const res = await apiClient.post<ApiBangKsclDto>(`/lop-hoc/${lopHocId}/kscl`, {
    chuongId,
    ngayThi,
  });
  return res.data;
}

/** Xóa lần thi xếp nhầm, chỉ được khi chưa có điểm */
export async function xoaLanThi(id: number): Promise<void> {
  await apiClient.delete(`/kscl/${id}`);
}

export async function layDiemKhaoSat(id: number): Promise<ApiBangKsclDto> {
  const res = await apiClient.get<ApiBangKsclDto>(`/kscl/${id}`);
  return res.data;
}

export async function luuDiemKhaoSat(
  id: number,
  danhSach: ApiDiemKsclNhapDto[],
): Promise<ApiBangKsclDto> {
  const res = await apiClient.put<ApiBangKsclDto>(`/kscl/${id}/diem`, danhSach);
  return res.data;
}
