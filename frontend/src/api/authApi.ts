import type {
  ApiDangNhapDto,
  ApiDoiMatKhauDto,
  ApiKetQuaDangNhapDto,
  ApiNguoiDungDto,
} from '../types/api';
import type { Campus, CampusRoleEntry, RoleKey, UserSession } from '../types';
import { apiClient, setStoredToken } from './client';
import { fetchDanhMucCoSo } from './danhMucApi';

/** Chuẩn hóa mã vai trò từ máy chủ sang RoleKey của giao diện */
export function normalizeApiRoleCode(maVaiTro?: string | null): RoleKey | null {
  switch (maVaiTro?.trim().toUpperCase()) {
    case 'QLTT':
      return 'QLtt';
    case 'QLCS':
      return 'QLcs';
    case 'GV':
      return 'GV';
    case 'QS':
      return 'QS';
    case 'KT':
      return 'Ketoan';
    default:
      return null;
  }
}

/** Chuyển mã cơ sở dạng chuỗi sang số khi gọi API */
export function toNumericCampusId(campusId?: string | null): number {
  return Number(campusId) || 1;
}

/** Tính hợp các vai trò ở cơ sở đang chọn (QLTT không gắn cơ sở nên luôn có mặt) */
export function computeRolesForCampus(campusRoles: CampusRoleEntry[], campusId: string): RoleKey[] {
  const matched = campusRoles
    .filter((item) => item.role === 'QLtt' || item.campusId === null || item.campusId === campusId)
    .map((item) => item.role);
  return Array.from(new Set(matched));
}

/** Đổi danh sách vai trò của máy chủ sang dạng dùng ở giao diện, bỏ vai trò lạ */
export function toCampusRoles(vaiTro: ApiNguoiDungDto['vaiTro']): CampusRoleEntry[] {
  return (vaiTro ?? []).flatMap((vt) => {
    const role = normalizeApiRoleCode(vt.maVaiTro);
    if (!role) return [];
    return [
      {
        role,
        campusId: vt.coSoId === null || vt.coSoId === undefined ? null : String(vt.coSoId),
        campusName: vt.tenCoSo,
      },
    ];
  });
}

/** Quản lý trung tâm xem được mọi cơ sở, vai trò khác chỉ thấy cơ sở được gán */
async function layCoSoCuaNguoiDung(campusRoles: CampusRoleEntry[]): Promise<Campus[]> {
  if (campusRoles.some((r) => r.role === 'QLtt')) {
    const dsCoSo = await fetchDanhMucCoSo();
    return dsCoSo.map((c) => ({
      id: String(c.id),
      name: c.tenCoSo ?? c.maCoSo ?? `Cơ sở ${c.id}`,
    }));
  }

  const theoId = new Map<string, Campus>();
  for (const r of campusRoles) {
    if (r.campusId) {
      theoId.set(r.campusId, { id: r.campusId, name: r.campusName ?? `Cơ sở ${r.campusId}` });
    }
  }
  return Array.from(theoId.values());
}

export interface KetQuaPhien {
  session: UserSession;
  campuses: Campus[];
}

async function taoPhien(user: ApiNguoiDungDto): Promise<KetQuaPhien> {
  const campusRoles = toCampusRoles(user.vaiTro);
  const campuses = await layCoSoCuaNguoiDung(campusRoles);
  const currentCampusId = campuses[0]?.id ?? '';
  return {
    campuses,
    session: {
      userId: String(user.id),
      displayName: user.hoTen ?? user.tenDangNhap ?? 'Nhân sự',
      roles: computeRolesForCampus(campusRoles, currentCampusId),
      campusRoles,
      assignedCampusIds: campuses.map((c) => c.id),
      currentCampusId,
      mustChangePassword: Boolean(user.phaiDoiMatKhau),
    },
  };
}

/** Đăng nhập (UC1) */
export async function loginWithCredentials(payload: ApiDangNhapDto): Promise<KetQuaPhien> {
  const res = await apiClient.post<ApiKetQuaDangNhapDto>('/xac-thuc/dang-nhap', payload);
  setStoredToken(res.data.token ?? '');
  return taoPhien(res.data.nguoiDung);
}

/** Lấy lại thông tin người dùng khi tải lại trang */
export async function fetchCurrentUser(): Promise<KetQuaPhien> {
  const res = await apiClient.get<ApiNguoiDungDto>('/xac-thuc/toi');
  return taoPhien(res.data);
}

/** Đổi mật khẩu (UC1) */
export async function changePassword(payload: ApiDoiMatKhauDto): Promise<void> {
  await apiClient.put('/xac-thuc/mat-khau', payload);
}
