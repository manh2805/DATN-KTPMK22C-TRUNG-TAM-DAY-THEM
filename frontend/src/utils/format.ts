import dayjs from 'dayjs';
import utc from 'dayjs/plugin/utc';
import timezone from 'dayjs/plugin/timezone';
import customParseFormat from 'dayjs/plugin/customParseFormat';

// Cấu hình múi giờ Việt Nam
dayjs.extend(utc);
dayjs.extend(timezone);
dayjs.extend(customParseFormat);
dayjs.tz.setDefault('Asia/Ho_Chi_Minh');

/** Định dạng ngày chuẩn dd/MM/yyyy theo múi giờ Việt Nam */
export function formatDateVN(dateInput?: string | Date | dayjs.Dayjs): string {
  if (!dateInput) {
    return dayjs().tz('Asia/Ho_Chi_Minh').format('DD/MM/YYYY');
  }
  if (typeof dateInput === 'string' && /^\d{2}\/\d{2}\/\d{4}$/.test(dateInput)) {
    return dateInput;
  }
  if (typeof dateInput === 'string' && /^\d{4}-\d{2}-\d{2}/.test(dateInput)) {
    return dayjs(dateInput.slice(0, 10), 'YYYY-MM-DD').format('DD/MM/YYYY');
  }
  return dayjs(dateInput).tz('Asia/Ho_Chi_Minh').format('DD/MM/YYYY');
}

/** Chuyển ngày dd/MM/yyyy hoặc Dayjs sang yyyy-MM-dd để gửi lên API */
export function toApiDate(dateInput?: string | Date | dayjs.Dayjs): string {
  if (!dateInput) {
    return dayjs().tz('Asia/Ho_Chi_Minh').format('YYYY-MM-DD');
  }
  if (typeof dateInput === 'string') {
    if (/^\d{4}-\d{2}-\d{2}/.test(dateInput)) return dateInput.slice(0, 10);
    if (/^\d{2}\/\d{2}\/\d{4}$/.test(dateInput)) {
      return dayjs(dateInput, 'DD/MM/YYYY').format('YYYY-MM-DD');
    }
  }
  return dayjs(dateInput).tz('Asia/Ho_Chi_Minh').format('YYYY-MM-DD');
}

/** Chuyển ngày yyyy-MM-dd từ API sang dd/MM/yyyy để hiển thị */
export function fromApiDate(apiDate?: string | null): string {
  if (!apiDate) return '';
  return formatDateVN(apiDate);
}

/** Chuyển giờ HH:mm sang HH:mm:ss để gửi lên API */
export function toApiTime(timeHHMM: string): string {
  const trimmed = timeHHMM.trim();
  if (/^\d{2}:\d{2}:\d{2}$/.test(trimmed)) return trimmed;
  if (/^\d{2}:\d{2}$/.test(trimmed)) return `${trimmed}:00`;
  return '18:00:00';
}

/** Chuyển giờ HH:mm:ss từ API sang HH:mm để hiển thị */
export function fromApiTime(apiTime?: string | null): string {
  if (!apiTime) return '';
  return apiTime.slice(0, 5);
}

/** Định dạng tiền tệ VNĐ dạng 1.250.000đ */
export function formatCurrencyVND(amount: number): string {
  const rounded = Math.round(amount);
  return `${rounded.toLocaleString('vi-VN')}đ`;
}

/** Hiển thị số thập phân bằng dấu phẩy theo chuẩn Việt Nam (ví dụ 8,17) */
export function formatScoreVN(
  value: number | string | null | undefined,
  fixedDecimals?: number,
): string {
  if (value === null || value === undefined || value === '') return '-';
  if (typeof value === 'string') {
    return value.replace('.', ',');
  }
  if (Number.isNaN(value)) return '-';
  const formatted = fixedDecimals !== undefined ? value.toFixed(fixedDecimals) : String(value);
  return formatted.replace('.', ',');
}

/** Ghi khoảng điểm đầu vào của lớp, ví dụ "7 đến 8,5". Lớp không đặt khoảng điểm thì trả chuỗi rỗng. */
export function formatEntranceRange(from?: number | null, to?: number | null): string {
  const hasFrom = from !== null && from !== undefined;
  const hasTo = to !== null && to !== undefined;
  if (hasFrom && hasTo) return `${formatScoreVN(from)} đến ${formatScoreVN(to)}`;
  if (hasFrom) return `từ ${formatScoreVN(from)}`;
  if (hasTo) return `đến ${formatScoreVN(to)}`;
  return '';
}

/**
 * Chuẩn hóa chuỗi điểm thập phân: nhận cả dấu phẩy và dấu chấm (UC4, UC7).
 * Trả về số hợp lệ trong khoảng từ 0 đến 10 hoặc thông báo lỗi tại ô.
 */
export function parseDecimalScore(rawValue: string): {
  valid: boolean;
  value?: number;
  error?: string;
} {
  const trimmed = rawValue.trim();
  if (!trimmed) {
    return { valid: false, error: 'Chưa nhập điểm' };
  }

  const normalized = trimmed.replace(',', '.');
  if (!/^-?\d+(\.\d+)?$/.test(normalized)) {
    return { valid: false, error: 'Điểm phải là số (vd: 7,5 hoặc 7.5)' };
  }

  const num = Number(normalized);
  if (Number.isNaN(num) || num < 0 || num > 10) {
    return { valid: false, error: 'Điểm phải từ 0 đến 10' };
  }

  return { valid: true, value: Math.round(num * 100) / 100 };
}
