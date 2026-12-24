import axios, { AxiosError } from 'axios';
import { message, type FormInstance } from 'antd';
import { API_BASE_URL } from '../config/env';

export const AUTH_TOKEN_KEY = 'datn_auth_token_v1';

export interface ApiProblemError {
  status: number;
  title: string;
  errors?: Record<string, string[]>;
}

/** Đối tượng lỗi chuẩn hóa khi máy chủ trả 400, 401, 403, 409 hoặc mất kết nối */
export class ApiRequestError extends Error {
  status: number;
  title: string;
  errors?: Record<string, string[]>;

  constructor(problem: ApiProblemError) {
    super(problem.title);
    this.status = problem.status;
    this.title = problem.title;
    this.errors = problem.errors;
  }
}

export function getStoredToken(): string | null {
  try {
    return sessionStorage.getItem(AUTH_TOKEN_KEY);
  } catch {
    return null;
  }
}

export function setStoredToken(token: string | null): void {
  try {
    if (token) {
      sessionStorage.setItem(AUTH_TOKEN_KEY, token);
    } else {
      sessionStorage.removeItem(AUTH_TOKEN_KEY);
    }
  } catch {
    // Bỏ qua nếu sessionStorage bị chặn
  }
}

// Cấu hình axios dùng chung khi kết nối Core API
export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  timeout: 15000, // Thời gian chờ tối đa 15 giây
  headers: {
    'Content-Type': 'application/json',
  },
});

apiClient.interceptors.request.use((config) => {
  const token = getStoredToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

function extractProblem(err: AxiosError): ApiProblemError {
  if (!err.response) {
    return { status: 0, title: 'Không kết nối được máy chủ' };
  }

  const status = err.response.status;
  const data = err.response.data as
    | { title?: string; message?: string; detail?: string; errors?: Record<string, string[]> }
    | string
    | undefined;

  if (typeof data === 'string' && data.trim()) {
    return { status, title: data };
  }

  if (data && typeof data === 'object') {
    const title =
      data.title ||
      data.detail ||
      data.message ||
      (status === 403
        ? 'Bạn không có quyền thực hiện thao tác này.'
        : status === 401
          ? 'Tên đăng nhập hoặc mật khẩu không đúng.'
          : 'Yêu cầu không hợp lệ.');
    return { status, title, errors: data.errors };
  }

  return {
    status,
    title:
      status === 403
        ? 'Bạn không có quyền thực hiện thao tác này.'
        : status === 401
          ? 'Tên đăng nhập hoặc mật khẩu không đúng.'
          : 'Yêu cầu không hợp lệ.',
  };
}

let unauthorizedHandler: (() => void) | null = null;
export function registerUnauthorizedHandler(handler: () => void): void {
  unauthorizedHandler = handler;
}

apiClient.interceptors.response.use(
  (res) => res,
  (err: AxiosError) => {
    const problem = extractProblem(err);
    const reqUrl = err.config?.url ?? '';
    const isLoginRequest = reqUrl.includes('/xac-thuc/dang-nhap');

    // 401 khi đang dùng phiên (không phải lúc bấm đăng nhập) -> xóa token, về đăng nhập
    if (problem.status === 401 && !isLoginRequest) {
      setStoredToken(null);
      message.error({ key: 'het-phien', content: 'Phiên đăng nhập đã hết hạn' });
      if (unauthorizedHandler) {
        unauthorizedHandler();
      } else if (window.location.pathname !== '/dang-nhap') {
        window.location.href = '/dang-nhap';
      }
    }

    return Promise.reject(new ApiRequestError(problem));
  },
);

/** Lấy câu báo lỗi để hiện trên màn hình */
export function getErrorText(error: unknown): string {
  return error instanceof Error && error.message ? error.message : 'Có lỗi xảy ra';
}

/**
 * Hiện câu báo lỗi. Dùng nội dung làm key nên nhiều lệnh gọi cùng lỗi chỉ hiện một dòng.
 * Lỗi 401 đã được báo ở bộ chặn phía trên nên bỏ qua.
 */
export function showApiError(error: unknown): string {
  const text = getErrorText(error);
  if (!(error instanceof ApiRequestError && error.status === 401)) {
    message.error({ key: text, content: text });
  }
  return text;
}

/** Chuyển khóa lỗi dạng "phuHuynh[0].soDienThoai" hoặc "PhuHuynh[0].SoDienThoai" sang path của Ant Design Form */
function toCamelSegment(seg: string): string {
  return seg ? seg.charAt(0).toLowerCase() + seg.slice(1) : seg;
}

function toAntdFieldName(key: string): (string | number)[] {
  const parts: (string | number)[] = [];
  const segments = key.split('.');
  for (const seg of segments) {
    const match = /^([A-Za-z0-9_]+)\[(\d+)\]$/.exec(seg);
    if (match) {
      parts.push(toCamelSegment(match[1]), Number(match[2]));
    } else {
      parts.push(toCamelSegment(seg));
    }
  }
  return parts;
}

/**
 * Đổ lỗi 400/409 từ máy chủ vào đúng các ô nhập của Ant Design Form.
 * Nếu không có trường lỗi chi tiết thì hiện thông báo title.
 */
export function applyServerErrorsToForm(
  form: FormInstance,
  error: unknown,
  fieldAliasMap?: Record<string, string>,
): string {
  if (error instanceof ApiRequestError && error.errors && Object.keys(error.errors).length > 0) {
    const fields = Object.entries(error.errors).map(([rawKey, msgs]) => {
      const mappedKey = fieldAliasMap?.[rawKey] ?? rawKey;
      const namePath = toAntdFieldName(mappedKey);
      return {
        name: namePath.length === 1 ? namePath[0] : namePath,
        errors: msgs,
      };
    });
    form.setFields(fields);
  }

  return showApiError(error);
}
