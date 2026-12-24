import type {
  ApiBangCongDto,
  ApiBangLuongThangDto,
  ApiChamCongThemDto,
  ApiCongCuaToiDto,
  ApiMucLuongDto,
  ApiMucLuongNhapDto,
  ApiTongHopLuongDto,
} from '../types/api';
import { apiClient } from './client';

/** Kỳ lương của một cơ sở trong một tháng */
export interface KyLuong {
  coSoId: number;
  thang: number;
  nam: number;
}

// ----- Chấm công (UC15) -----

export async function layBangCong(ky: KyLuong): Promise<ApiBangCongDto> {
  const res = await apiClient.get<ApiBangCongDto>('/cham-cong', { params: ky });
  return res.data;
}

/** Công của người đang đăng nhập ở mọi cơ sở, kèm lương nếu kỳ đã chốt */
export async function layCongCuaToi(thang: number, nam: number): Promise<ApiCongCuaToiDto[]> {
  const res = await apiClient.get<ApiCongCuaToiDto[]>('/cham-cong/cua-toi', {
    params: { thang, nam },
  });
  return res.data;
}

export async function baoSaiCong(congId: number, noiDung: string): Promise<void> {
  await apiClient.post(`/cham-cong/${congId}/bao-sai`, { noiDung });
}

export async function suaCong(congId: number, duocTinh: boolean, ghiChu: string): Promise<void> {
  await apiClient.put(`/cham-cong/${congId}`, { duocTinh, ghiChu });
}

export async function themCong(dto: ApiChamCongThemDto): Promise<void> {
  await apiClient.post('/cham-cong', dto);
}

export async function duyetCong(ky: KyLuong): Promise<void> {
  await apiClient.post('/cham-cong/duyet', ky);
}

/** Trả công đã duyệt về để quản lý cơ sở sửa */
export async function traLaiCong(ky: KyLuong, lyDo: string): Promise<void> {
  await apiClient.post('/cham-cong/tra-lai', { ...ky, lyDo });
}

// ----- Lương (UC16) -----

export async function layMucLuong(ky: KyLuong): Promise<ApiMucLuongDto[]> {
  const res = await apiClient.get<ApiMucLuongDto[]>('/luong/muc', { params: ky });
  return res.data;
}

export async function luuMucLuong(danhSach: ApiMucLuongNhapDto[]): Promise<void> {
  await apiClient.put('/luong/muc', danhSach);
}

export async function layBangLuong(ky: KyLuong): Promise<ApiBangLuongThangDto> {
  const res = await apiClient.get<ApiBangLuongThangDto>('/luong/bang', { params: ky });
  return res.data;
}

/** Cộng thêm hoặc trừ lương của một người, số âm là trừ */
export async function dieuChinhLuong(
  ky: KyLuong,
  nhanSuId: number,
  soTien: number,
  lyDo: string,
): Promise<void> {
  await apiClient.put('/luong/dieu-chinh', { ...ky, nhanSuId, soTien, lyDo });
}

export async function chotLuong(ky: KyLuong): Promise<void> {
  await apiClient.post('/luong/chot', ky);
}

export async function moLaiKyLuong(ky: KyLuong, lyDo: string): Promise<void> {
  await apiClient.post('/luong/mo-lai', { ...ky, lyDo });
}

/** Lương của từng người cộng từ mọi cơ sở, dành cho quản lý trung tâm */
export async function layTongHopLuong(thang: number, nam: number): Promise<ApiTongHopLuongDto> {
  const res = await apiClient.get<ApiTongHopLuongDto>('/luong/tong-hop', {
    params: { thang, nam },
  });
  return res.data;
}
