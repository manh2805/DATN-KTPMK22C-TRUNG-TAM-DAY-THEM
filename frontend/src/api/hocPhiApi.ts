import type {
  ApiCongNoDto,
  ApiGiamHocPhiDto,
  ApiGiamHocPhiNhapDto,
  ApiHocDuoiHocPhiDto,
  ApiHocPhiHocSinhDto,
  ApiKetQuaThuTienDto,
  ApiLoaiPhieu,
  ApiPhieuHocPhiDto,
  ApiQuyetToanDto,
  ApiThuTienDto,
  ApiTinhLaiHocDuoiDto,
  ApiTongHopHocPhiDto,
  ApiTrangKetQua,
  ApiTrangThaiPhieu,
} from '../types/api';
import { apiClient } from './client';

// ----- Phiếu học phí (UC10) -----

export async function layPhieu(loc: {
  coSoId: number;
  thang: number;
  nam: number;
  loai?: ApiLoaiPhieu;
  trangThai?: ApiTrangThaiPhieu;
  tuKhoa?: string;
  Trang: number;
  SoDong: number;
}): Promise<ApiTrangKetQua<ApiPhieuHocPhiDto>> {
  const res = await apiClient.get<ApiTrangKetQua<ApiPhieuHocPhiDto>>('/hoc-phi/phieu', {
    params: loc,
  });
  return res.data;
}

export async function layMotPhieu(phieuId: number): Promise<ApiPhieuHocPhiDto> {
  const res = await apiClient.get<ApiPhieuHocPhiDto>(`/hoc-phi/phieu/${phieuId}`);
  return res.data;
}

/** Tổng phải thu, đã thu, còn nợ của một tháng */
export async function layTongHopHocPhi(
  coSoId: number,
  thang: number,
  nam: number,
): Promise<ApiTongHopHocPhiDto> {
  const res = await apiClient.get<ApiTongHopHocPhiDto>('/hoc-phi/tong-hop', {
    params: { coSoId, Thang: thang, Nam: nam },
  });
  return res.data;
}

/** Tính thử phiếu của những em, những môn chưa có phiếu trong tháng, chưa lưu */
export async function xemTruocPhieuThang(
  coSoId: number,
  thang: number,
  nam: number,
): Promise<ApiPhieuHocPhiDto[]> {
  const res = await apiClient.post<ApiPhieuHocPhiDto[]>('/hoc-phi/phieu-thang/xem-truoc', {
    coSoId,
    thang,
    nam,
  });
  return res.data;
}

/** Phát hành phiếu tháng, trả về số phiếu. Không gửi hocSinhIds là phát hành cho mọi em. */
export async function phatHanhPhieuThang(
  coSoId: number,
  thang: number,
  nam: number,
  hocSinhIds?: number[],
): Promise<number> {
  const res = await apiClient.post<number>('/hoc-phi/phieu-thang/phat-hanh', {
    coSoId,
    thang,
    nam,
    hocSinhIds,
  });
  return res.data;
}

/** Cộng thêm hoặc bớt tiền của phiếu, số âm là bớt */
export async function dieuChinhPhieu(
  phieuId: number,
  soTien: number,
  lyDo: string,
): Promise<ApiPhieuHocPhiDto> {
  const res = await apiClient.put<ApiPhieuHocPhiDto>(`/hoc-phi/phieu/${phieuId}/dieu-chinh`, {
    soTien,
    lyDo,
  });
  return res.data;
}

// ----- Giảm học phí -----

export async function layGiamHocPhi(
  coSoId: number,
  conApDung: boolean,
): Promise<ApiGiamHocPhiDto[]> {
  const res = await apiClient.get<ApiGiamHocPhiDto[]>('/hoc-phi/giam', {
    params: { coSoId, conApDung },
  });
  return res.data;
}

export async function themGiamHocPhi(dto: ApiGiamHocPhiNhapDto): Promise<void> {
  await apiClient.post('/hoc-phi/giam', dto);
}

/** Dừng khoản giảm, ngày gửi lên là ngày cuối cùng còn giảm */
export async function dungGiamHocPhi(giamId: number, ngay: string): Promise<void> {
  await apiClient.post(`/hoc-phi/giam/${giamId}/dung`, { ngay });
}

// ----- Học đuổi -----

export async function layHocDuoiHocPhi(coSoId: number): Promise<ApiHocDuoiHocPhiDto[]> {
  const res = await apiClient.get<ApiHocDuoiHocPhiDto[]>('/hoc-phi/hoc-duoi', {
    params: { coSoId },
  });
  return res.data;
}

/** Lập phiếu thu trước theo số buổi học đuổi ước lượng */
export async function lapPhieuHocDuoi(
  hocSinhId: number,
  lopHocId: number,
  soBuoi: number,
): Promise<ApiPhieuHocPhiDto> {
  const res = await apiClient.post<ApiPhieuHocPhiDto>('/hoc-phi/phieu-hoc-duoi', {
    hocSinhId,
    lopHocId,
    soBuoi,
  });
  return res.data;
}

export async function xemTinhLaiHocDuoi(
  phieuId: number,
  lopHocId: number,
): Promise<ApiTinhLaiHocDuoiDto> {
  const res = await apiClient.get<ApiTinhLaiHocDuoiDto>(
    `/hoc-phi/phieu/${phieuId}/hoc-duoi/${lopHocId}/tinh-lai`,
  );
  return res.data;
}

export async function tinhLaiHocDuoi(phieuId: number, lopHocId: number): Promise<void> {
  await apiClient.post(`/hoc-phi/phieu/${phieuId}/hoc-duoi/${lopHocId}/tinh-lai`);
}

// ----- Thu tiền, công nợ, quyết toán (UC11) -----

export async function layCongNo(loc: {
  coSoId: number;
  tuKhoa?: string;
  chiConNo?: boolean;
  noQuaHaiThang?: boolean;
  Trang: number;
  SoDong: number;
}): Promise<ApiTrangKetQua<ApiCongNoDto>> {
  const res = await apiClient.get<ApiTrangKetQua<ApiCongNoDto>>('/hoc-phi/cong-no', {
    params: loc,
  });
  return res.data;
}

export async function layHocPhiHocSinh(hocSinhId: number): Promise<ApiHocPhiHocSinhDto> {
  const res = await apiClient.get<ApiHocPhiHocSinhDto>(`/hoc-phi/hoc-sinh/${hocSinhId}`);
  return res.data;
}

export async function thuTien(phieuId: number, dto: ApiThuTienDto): Promise<ApiKetQuaThuTienDto> {
  const res = await apiClient.post<ApiKetQuaThuTienDto>(`/hoc-phi/phieu/${phieuId}/thu-tien`, dto);
  return res.data;
}

/** Học sinh đã nghỉ hẳn mà còn tiền cọc, còn nợ hoặc còn học phí phải hoàn */
export async function layChoQuyetToan(coSoId: number): Promise<ApiQuyetToanDto[]> {
  const res = await apiClient.get<ApiQuyetToanDto[]>('/hoc-phi/quyet-toan', { params: { coSoId } });
  return res.data;
}

export async function quyetToan(hocSinhId: number): Promise<ApiQuyetToanDto> {
  const res = await apiClient.post<ApiQuyetToanDto>(`/hoc-phi/quyet-toan/${hocSinhId}`);
  return res.data;
}
