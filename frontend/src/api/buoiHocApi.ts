import type {
  ApiBangDiemDanhDto,
  ApiBangKetQuaDto,
  ApiBuoiHocDto,
  ApiBuoiHocSuaDto,
  ApiBuoiHocThemDto,
  ApiDiemDanhNhapDto,
  ApiKetQuaNhapDto,
  ApiNhanSuDto,
} from '../types/api';
import { apiClient } from './client';

/** Các buổi học trong một ngày của những lớp mình phụ trách. Ngày dạng yyyy-MM-dd. */
export async function layBuoiTheoNgay(ngay: string): Promise<ApiBuoiHocDto[]> {
  const res = await apiClient.get<ApiBuoiHocDto[]>('/buoi-hoc', { params: { ngay } });
  return res.data;
}

export async function layBuoiTheoThang(
  lopHocId: number,
  thang: number,
  nam: number,
): Promise<ApiBuoiHocDto[]> {
  const res = await apiClient.get<ApiBuoiHocDto[]>(`/lop-hoc/${lopHocId}/buoi-hoc`, {
    params: { Thang: thang, Nam: nam },
  });
  return res.data;
}

export async function themBuoi(lopHocId: number, dto: ApiBuoiHocThemDto): Promise<void> {
  await apiClient.post(`/lop-hoc/${lopHocId}/buoi-hoc`, dto);
}

export async function suaBuoi(buoiId: number, dto: ApiBuoiHocSuaDto): Promise<void> {
  await apiClient.put(`/buoi-hoc/${buoiId}`, dto);
}

export async function huyBuoi(buoiId: number): Promise<void> {
  await apiClient.post(`/buoi-hoc/${buoiId}/huy`);
}

/** Tạo buổi học cả tháng cho mọi lớp đang mở của cơ sở, trả về số buổi đã thêm */
export async function taoBuoiTheoLich(coSoId: number, thang: number, nam: number): Promise<number> {
  const res = await apiClient.post<number>('/buoi-hoc/tao-theo-lich', { coSoId, thang, nam });
  return res.data;
}

export async function layNguoiDayBu(lopHocId: number): Promise<ApiNhanSuDto[]> {
  const res = await apiClient.get<ApiNhanSuDto[]>(`/lop-hoc/${lopHocId}/nguoi-day-bu`);
  return res.data;
}

export async function layDiemDanh(buoiId: number): Promise<ApiBangDiemDanhDto> {
  const res = await apiClient.get<ApiBangDiemDanhDto>(`/buoi-hoc/${buoiId}/diem-danh`);
  return res.data;
}

/** Lưu điểm danh của cả lớp, phải gửi đủ mọi học sinh (UC6) */
export async function luuDiemDanh(
  buoiId: number,
  danhSach: ApiDiemDanhNhapDto[],
): Promise<ApiBangDiemDanhDto> {
  const res = await apiClient.put<ApiBangDiemDanhDto>(`/buoi-hoc/${buoiId}/diem-danh`, danhSach);
  return res.data;
}

export async function layKetQua(buoiId: number): Promise<ApiBangKetQuaDto> {
  const res = await apiClient.get<ApiBangKetQuaDto>(`/buoi-hoc/${buoiId}/ket-qua`);
  return res.data;
}

/** Lưu kết quả buổi học, chỉ cần gửi những học sinh vừa sửa (UC7) */
export async function luuKetQua(
  buoiId: number,
  danhSach: ApiKetQuaNhapDto[],
): Promise<ApiBangKetQuaDto> {
  const res = await apiClient.put<ApiBangKetQuaDto>(`/buoi-hoc/${buoiId}/ket-qua`, danhSach);
  return res.data;
}
