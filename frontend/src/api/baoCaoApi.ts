import type {
  ApiBaoCaoChiTietLopDto,
  ApiBaoCaoCoSoDto,
  ApiBaoCaoHocSinhDto,
  ApiDanhBaHocSinhDto,
  ApiHocSinhCanChuYDto,
} from '../types/api';
import { apiClient } from './client';

// Báo cáo học tập theo tháng (UC13). Giáo viên chỉ xem được lớp mình phụ trách.

/** So sánh các cơ sở, chỉ quản lý trung tâm xem được */
export async function layBaoCaoTrungTam(thang: number, nam: number): Promise<ApiBaoCaoCoSoDto[]> {
  const res = await apiClient.get<ApiBaoCaoCoSoDto[]>('/bao-cao/trung-tam', {
    params: { Thang: thang, Nam: nam },
  });
  return res.data;
}

export async function layBaoCaoCoSo(
  coSoId: number,
  thang: number,
  nam: number,
): Promise<ApiBaoCaoCoSoDto> {
  const res = await apiClient.get<ApiBaoCaoCoSoDto>(`/bao-cao/co-so/${coSoId}`, {
    params: { Thang: thang, Nam: nam },
  });
  return res.data;
}

export async function layBaoCaoLop(
  lopHocId: number,
  thang: number,
  nam: number,
): Promise<ApiBaoCaoChiTietLopDto> {
  const res = await apiClient.get<ApiBaoCaoChiTietLopDto>(`/bao-cao/lop/${lopHocId}`, {
    params: { Thang: thang, Nam: nam },
  });
  return res.data;
}

export async function layBaoCaoHocSinh(
  hocSinhId: number,
  thang: number,
  nam: number,
): Promise<ApiBaoCaoHocSinhDto> {
  const res = await apiClient.get<ApiBaoCaoHocSinhDto>(`/bao-cao/hoc-sinh/${hocSinhId}`, {
    params: { Thang: thang, Nam: nam },
  });
  return res.data;
}

export async function layHocSinhCanChuY(
  coSoId: number,
  thang: number,
  nam: number,
): Promise<ApiHocSinhCanChuYDto[]> {
  const res = await apiClient.get<ApiHocSinhCanChuYDto[]>('/bao-cao/can-chu-y', {
    params: { coSoId, Thang: thang, Nam: nam },
  });
  return res.data;
}

/** Mã, họ tên, lớp của các học sinh được xem, dùng cho ô chọn học sinh */
export async function layDanhBaHocSinh(coSoId: number): Promise<ApiDanhBaHocSinhDto[]> {
  const res = await apiClient.get<ApiDanhBaHocSinhDto[]>('/bao-cao/danh-ba', {
    params: { coSoId },
  });
  return res.data;
}
