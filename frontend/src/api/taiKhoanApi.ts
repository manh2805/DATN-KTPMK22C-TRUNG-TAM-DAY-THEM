import type {
  ApiGanVaiTroDto,
  ApiMatKhauTamDto,
  ApiTaiKhoanDto,
  ApiTaiKhoanSuaDto,
  ApiTaiKhoanTaoDto,
  ApiTrangKetQua,
} from '../types/api';
import type { StaffAccount } from '../types';
import { normalizeApiRoleCode, toCampusRoles, toNumericCampusId } from './authApi';
import { apiClient } from './client';

function mapApiAccount(dto: ApiTaiKhoanDto): StaffAccount {
  return {
    id: String(dto.id),
    fullName: dto.hoTen ?? '',
    phone: dto.soDienThoai,
    username: dto.tenDangNhap ?? '',
    campusRoles: toCampusRoles(dto.vaiTro),
    status: dto.trangThai === 'DaKhoa' ? 'Đã khóa' : 'Hoạt động',
    mustChangePassword: dto.phaiDoiMatKhau,
  };
}

export interface StaffAccountListParams {
  tuKhoa?: string;
  coSoId?: string;
  trang?: number;
  soDong?: number;
}

export interface StaffAccountPageResult {
  items: StaffAccount[];
  total: number;
  page: number;
  pageSize: number;
}

/** Lấy danh sách tài khoản phân trang phía máy chủ (UC2) */
export async function fetchStaffAccountsPage(
  params: StaffAccountListParams,
): Promise<StaffAccountPageResult> {
  const page = params.trang ?? 1;
  const pageSize = params.soDong ?? 10;

  const res = await apiClient.get<ApiTrangKetQua<ApiTaiKhoanDto>>('/tai-khoan', {
    params: {
      tuKhoa: params.tuKhoa || undefined,
      coSoId: params.coSoId ? toNumericCampusId(params.coSoId) : undefined,
      Trang: page,
      SoDong: pageSize,
    },
  });

  return {
    items: (res.data.duLieu ?? []).map(mapApiAccount),
    total: res.data.tongSo,
    page: res.data.trang,
    pageSize: res.data.soDong,
  };
}

export interface StaffRoleInput {
  roleCode: string; // maVaiTro lấy từ danh mục vai trò
  campusId?: string | null;
}

/** Gửi đúng maVaiTro của danh mục. Quản lý trung tâm không gắn cơ sở. */
function toApiRoleAssignments(list: StaffRoleInput[]): ApiGanVaiTroDto[] {
  return list.map((ra) => ({
    maVaiTro: ra.roleCode,
    coSoId: normalizeApiRoleCode(ra.roleCode) === 'QLtt' ? null : toNumericCampusId(ra.campusId),
  }));
}

export async function createStaffAccount(input: {
  fullName: string;
  phone?: string;
  username: string;
  roleAssignments: StaffRoleInput[];
}): Promise<{ ok: boolean; message: string; tempPassword?: string; username?: string }> {
  const body: ApiTaiKhoanTaoDto = {
    hoTen: input.fullName.trim(),
    soDienThoai: input.phone?.trim() || null,
    tenDangNhap: input.username.trim(),
    vaiTro: toApiRoleAssignments(input.roleAssignments),
  };

  const res = await apiClient.post<ApiMatKhauTamDto>('/tai-khoan', body);
  return {
    ok: true,
    tempPassword: res.data.matKhauTam ?? undefined,
    username: res.data.tenDangNhap ?? input.username.trim(),
    message: `Đã tạo tài khoản ${res.data.tenDangNhap ?? input.username}.`,
  };
}

export async function updateStaffAccount(
  accountId: string,
  input: {
    fullName: string;
    phone?: string;
    roleAssignments: StaffRoleInput[];
  },
): Promise<{ ok: boolean; message: string }> {
  const body: ApiTaiKhoanSuaDto = {
    hoTen: input.fullName.trim(),
    soDienThoai: input.phone?.trim() || null,
    vaiTro: toApiRoleAssignments(input.roleAssignments),
  };

  await apiClient.put(`/tai-khoan/${accountId}`, body);
  return { ok: true, message: 'Đã cập nhật thông tin tài khoản.' };
}

/** Khóa hoặc mở khóa tài khoản (chặn tự khóa tài khoản đang đăng nhập) (UC2) */
export async function toggleLockStaffAccount(
  accountId: string,
  currentUserId?: string,
  currentStatus?: StaffAccount['status'],
): Promise<{ ok: boolean; message?: string; newStatus: StaffAccount['status'] }> {
  if (currentUserId && accountId === currentUserId) {
    return {
      ok: false,
      newStatus: 'Hoạt động',
      message: 'Không thể tự khóa tài khoản đang đăng nhập.',
    };
  }

  const locking = currentStatus !== 'Đã khóa';
  if (locking) {
    await apiClient.post(`/tai-khoan/${accountId}/khoa`);
  } else {
    await apiClient.post(`/tai-khoan/${accountId}/mo-khoa`);
  }
  return { ok: true, newStatus: locking ? 'Đã khóa' : 'Hoạt động' };
}

/** Đặt lại mật khẩu tạm mới cho nhân sự quên mật khẩu (UC2) */
export async function resetStaffPassword(
  accountId: string,
): Promise<{ username: string; tempPassword: string }> {
  const res = await apiClient.post<ApiMatKhauTamDto>(`/tai-khoan/${accountId}/dat-lai-mat-khau`);
  return {
    username: res.data.tenDangNhap ?? '',
    tempPassword: res.data.matKhauTam ?? '',
  };
}
