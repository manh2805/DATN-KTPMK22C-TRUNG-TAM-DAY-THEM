import type { RoleInfo, RoleKey } from '../types';

// 5 vai trò người dùng
export const ROLES: RoleInfo[] = [
  { key: 'QLtt', label: 'Quản lý trung tâm' },
  { key: 'QLcs', label: 'Quản lý cơ sở' },
  { key: 'GV', label: 'Giáo viên' },
  { key: 'QS', label: 'Quản sinh' },
  { key: 'Ketoan', label: 'Kế toán' },
];

export interface NavItemConfig {
  key: string;
  path: string;
  label: string;
  group: string;
  allowedRoles: RoleKey[];
}

// Các mục trên menu và vai trò được mở
export const NAV_ITEMS: NavItemConfig[] = [
  // Hệ thống
  {
    key: 'tai-khoan',
    path: '/tai-khoan',
    label: 'Tài khoản',
    group: 'Hệ thống',
    allowedRoles: ['QLtt'],
  },

  // Tuyển sinh
  {
    key: 'ho-so-hoc-sinh',
    path: '/ho-so-hoc-sinh',
    label: 'Hồ sơ học sinh',
    group: 'Tuyển sinh',
    allowedRoles: ['QLcs', 'QS'],
  },
  {
    key: 'phan-lop',
    path: '/phan-lop',
    label: 'Phân lớp',
    group: 'Tuyển sinh',
    allowedRoles: ['QLcs'],
  },

  // Lớp học
  {
    key: 'lop-hoc',
    path: '/lop-hoc',
    label: 'Lớp học',
    group: 'Lớp học',
    allowedRoles: ['QLcs', 'GV', 'QS'], // GV, QS chỉ xem lớp được phân công
  },

  // Sổ học tập
  {
    key: 'diem-danh-ket-qua',
    path: '/diem-danh-ket-qua',
    label: 'Điểm danh và kết quả buổi',
    group: 'Sổ học tập',
    allowedRoles: ['QS', 'GV'], // Lớp không có quản sinh thì giáo viên điểm danh
  },
  {
    key: 'diem-khao-sat',
    path: '/diem-khao-sat',
    label: 'Điểm khảo sát',
    group: 'Sổ học tập',
    allowedRoles: ['GV', 'QS'],
  },
  {
    key: 'so-hoc-tap-thang',
    path: '/so-hoc-tap-thang',
    label: 'Sổ học tập tháng',
    group: 'Sổ học tập',
    allowedRoles: ['GV', 'QS'],
  },

  // Học phí
  {
    key: 'phieu-hoc-phi',
    path: '/phieu-hoc-phi',
    label: 'Phiếu học phí',
    group: 'Học phí',
    allowedRoles: ['Ketoan', 'QLcs'], // QLcs duyệt giảm học phí, còn lại chỉ xem
  },
  {
    key: 'thu-hoc-phi',
    path: '/thu-hoc-phi',
    label: 'Thu học phí',
    group: 'Học phí',
    allowedRoles: ['Ketoan', 'QLcs'], // QLcs chỉ xem học sinh còn nợ
  },

  // Chấm công, lương
  {
    key: 'cham-cong',
    path: '/cham-cong',
    label: 'Chấm công',
    group: 'Chấm công & Lương',
    allowedRoles: ['QLcs', 'Ketoan'], // Kế toán chỉ xem và trả lại
  },
  {
    key: 'bang-luong',
    path: '/bang-luong',
    label: 'Bảng lương tháng',
    group: 'Chấm công & Lương',
    allowedRoles: ['Ketoan', 'QLcs', 'QLtt'],
  },
  {
    key: 'cong-cua-toi',
    path: '/cong-cua-toi',
    label: 'Công của tôi',
    group: 'Chấm công & Lương',
    allowedRoles: ['GV', 'QS'],
  },

  // Rà soát, báo cáo và Trợ lý AI
  {
    key: 'ra-soat-du-lieu',
    path: '/ra-soat-du-lieu',
    label: 'Rà soát dữ liệu nhập thiếu',
    group: 'Rà soát & Báo cáo',
    allowedRoles: ['QLcs', 'GV', 'QS'],
  },
  {
    key: 'bao-cao-hoc-tap',
    path: '/bao-cao-hoc-tap',
    label: 'Báo cáo học tập',
    group: 'Rà soát & Báo cáo',
    allowedRoles: ['QLtt', 'QLcs', 'GV'],
  },
  {
    key: 'tro-ly-ai',
    path: '/tro-ly-ai',
    label: 'Trợ lý AI',
    group: 'Rà soát & Báo cáo',
    allowedRoles: ['QLtt', 'QLcs'],
  },
];

export function getRoleInfo(role: RoleKey): RoleInfo {
  return ROLES.find((r) => r.key === role) ?? ROLES[0];
}

/** Chọn trang mặc định phù hợp với tập vai trò của người dùng */
export function getDefaultPathForRoles(roles: RoleKey[]): string {
  if (roles.includes('QLcs')) return '/phan-lop';
  if (roles.includes('QS')) return '/diem-danh-ket-qua';
  if (roles.includes('QLtt')) return '/tro-ly-ai';
  if (roles.includes('GV')) return '/ra-soat-du-lieu';
  if (roles.includes('Ketoan')) return '/phieu-hoc-phi';

  const firstAllowed = NAV_ITEMS.find((item) => item.allowedRoles.some((r) => roles.includes(r)));
  return firstAllowed?.path ?? '/tai-khoan';
}
