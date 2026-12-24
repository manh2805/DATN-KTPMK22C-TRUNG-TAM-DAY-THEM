import { TRO_LY_AI_URL } from '../config/env';
import type { ApiHoiDapAiDto, ApiTraLoiAiDto, ApiTrangKetQua } from '../types/api';
import { apiClient } from './client';

/** Lịch sử câu hỏi của chính người đang đăng nhập, câu mới nhất đứng trước (UC14) */
export async function layLichSuHoiDap(trang: number): Promise<ApiTrangKetQua<ApiHoiDapAiDto>> {
  const res = await apiClient.get<ApiTrangKetQua<ApiHoiDapAiDto>>('/hoi-dap-ai', {
    params: { Trang: trang, SoDong: 10 },
  });
  return res.data;
}

/** Gửi câu hỏi sang dịch vụ trợ lý AI, dịch vụ tự lưu câu hỏi và câu trả lời vào lịch sử */
export async function hoiTroLyAi(cauHoi: string): Promise<ApiTraLoiAiDto> {
  const res = await apiClient.post<ApiTraLoiAiDto>(
    '/hoi-dap',
    { cauHoi },
    { baseURL: TRO_LY_AI_URL, timeout: 20000 },
  );
  return res.data;
}
