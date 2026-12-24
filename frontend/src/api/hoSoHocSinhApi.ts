import type {
  ApiDatCocNhapDto,
  ApiDoiTrangThaiDto,
  ApiHocSinhChiTietDto,
  ApiHocSinhDongDto,
  ApiHocSinhSuaDto,
  ApiHocSinhTaoDto,
  ApiKetQuaDoiTrangThaiDto,
  ApiTrangKetQua,
  ApiTrangThaiHocSinh,
} from '../types/api';
import type {
  GradeLevel,
  StudentDepositEntry,
  StudentParentEntry,
  StudentProfile,
  StudentRow,
  StudentStatus,
} from '../types';
import { formatCurrencyVND, fromApiDate, toApiDate } from '../utils/format';
import { toSubjectName } from '../utils/monHoc';
import { toNumericCampusId } from './authApi';
import { apiClient } from './client';

export interface StudentFilterParams {
  campusId: string;
  keyword?: string;
  grade?: GradeLevel | 'ALL';
  status?: StudentStatus | 'ALL';
  page?: number;
  pageSize?: number;
}

export interface StudentPageResult {
  items: StudentRow[];
  total: number;
  page: number;
  pageSize: number;
}

export function fromApiStudentStatus(status: ApiTrangThaiHocSinh): StudentStatus {
  switch (status) {
    case 'ChoXepLop':
      return 'Chờ xếp lớp';
    case 'DangHoc':
      return 'Đang học';
    case 'TamNghi':
      return 'Tạm nghỉ';
    case 'DinhChi':
      return 'Đình chỉ';
    case 'NghiHan':
      return 'Nghỉ hẳn';
    case 'ChuyenCoSo':
      return 'Chuyển cơ sở';
  }
}

export function toApiStudentStatus(status: StudentStatus): ApiTrangThaiHocSinh {
  switch (status) {
    case 'Chờ xếp lớp':
      return 'ChoXepLop';
    case 'Đang học':
      return 'DangHoc';
    case 'Tạm nghỉ':
      return 'TamNghi';
    case 'Đình chỉ':
      return 'DinhChi';
    case 'Nghỉ hẳn':
      return 'NghiHan';
    case 'Chuyển cơ sở':
      return 'ChuyenCoSo';
  }
}

function mapApiRow(dto: ApiHocSinhDongDto): StudentRow {
  return {
    id: String(dto.id),
    studentCode: dto.maHs ?? `HS${String(dto.id).padStart(4, '0')}`,
    fullName: dto.hoTen ?? '',
    schoolName: dto.truong ?? '',
    grade: dto.khoi as GradeLevel,
    hasDeposit: dto.daDatCoc,
    registeredSubjects: (dto.monHoc ?? []).map(toSubjectName),
    status: fromApiStudentStatus(dto.trangThai),
  };
}

function mapApiDetail(dto: ApiHocSinhChiTietDto): StudentProfile {
  const deposits: StudentDepositEntry[] = (dto.datCoc ?? []).map((d) => ({
    id: d.id,
    amount: d.soTien,
    paidDate: fromApiDate(d.ngayNop),
    method: d.hinhThuc,
    refundedDate: d.ngayTra ? fromApiDate(d.ngayTra) : null,
    refundedAmount: d.soTienTra,
  }));
  // Khoản đã trả lại thì không còn là tiền cọc đang giữ
  const heldDeposits = deposits.filter((d) => !d.refundedDate);

  const enrolledClassCodes = (dto.monDangKy ?? [])
    .flatMap((m) => m.lop ?? [])
    .filter((l) => !l.ngayKetThuc)
    .map((l) => l.tenLop ?? '')
    .filter(Boolean);

  return {
    id: String(dto.id),
    studentCode: dto.maHs ?? `HS${String(dto.id).padStart(4, '0')}`,
    fullName: dto.hoTen ?? '',
    schoolName: dto.truong ?? '',
    grade: dto.khoi as GradeLevel,
    campusId: String(dto.coSoId),
    campusName: dto.tenCoSo,
    address: dto.diaChi,
    note: dto.ghiChu,
    registeredDate: fromApiDate(dto.ngayDangKy),
    parents: (dto.phuHuynh ?? []).map((p) => ({
      id: p.id,
      fullName: p.hoTen ?? '',
      phone: p.soDienThoai ?? '',
      relation: p.quanHe,
    })),
    depositAmount:
      heldDeposits.length > 0 ? heldDeposits.reduce((sum, d) => sum + d.amount, 0) : null,
    deposits,
    subjectRegistrations: (dto.monDangKy ?? []).map((m) => ({
      registrationId: m.id,
      subjectId: m.monHocId,
      subjectName: m.tenMon ?? '',
      registeredDate: fromApiDate(m.ngayDangKy),
      entranceScore: m.diemDauVao,
      status: m.trangThai,
    })),
    status: fromApiStudentStatus(dto.trangThai),
    enrolledClassCodes: Array.from(new Set(enrolledClassCodes)),
    statusHistory: (dto.lichSu ?? []).map((h) => ({
      status: fromApiStudentStatus(h.trangThai),
      campusName: h.tenCoSo,
      effectiveDate: fromApiDate(h.ngayApDung),
      reason: h.lyDo ?? '',
      updatedBy: h.nguoiCapNhat,
    })),
  };
}

/** Lấy danh sách học sinh có phân trang (UC3) */
export async function fetchStudentProfilesPage(
  params: StudentFilterParams,
): Promise<StudentPageResult> {
  const page = params.page ?? 1;
  const pageSize = params.pageSize ?? 20;

  const res = await apiClient.get<ApiTrangKetQua<ApiHocSinhDongDto>>('/hoc-sinh', {
    params: {
      tuKhoa: params.keyword?.trim() || undefined,
      coSoId: toNumericCampusId(params.campusId),
      khoi: params.grade && params.grade !== 'ALL' ? params.grade : undefined,
      trangThai:
        params.status && params.status !== 'ALL' ? toApiStudentStatus(params.status) : undefined,
      Trang: page,
      SoDong: pageSize,
    },
  });

  return {
    items: (res.data.duLieu ?? []).map(mapApiRow),
    total: res.data.tongSo ?? 0,
    page: res.data.trang ?? page,
    pageSize: res.data.soDong ?? pageSize,
  };
}

/** Lấy chi tiết một hồ sơ học sinh (UC3) */
export async function fetchStudentDetail(studentId: string): Promise<StudentProfile> {
  const res = await apiClient.get<ApiHocSinhChiTietDto>(`/hoc-sinh/${studentId}`);
  return mapApiDetail(res.data);
}

export interface CreateStudentInput {
  fullName: string;
  schoolName?: string;
  grade: GradeLevel;
  address?: string;
  note?: string;
  campusId: string;
  registeredDate?: string; // dd/MM/yyyy
  monHocIds: number[];
  hocPhanHoa: boolean;
  parents: StudentParentEntry[];
  deposit?: {
    amount: number;
    paidDate: string; // dd/MM/yyyy
    method: 'TienMat' | 'ChuyenKhoan';
  } | null;
  confirmDuplicate: boolean;
}

/** Thêm hồ sơ học sinh mới (UC3) */
export async function createStudentProfile(input: CreateStudentInput): Promise<StudentProfile> {
  const payload: ApiHocSinhTaoDto = {
    hoTen: input.fullName.trim(),
    truong: input.schoolName?.trim() || null,
    khoi: input.grade,
    diaChi: input.address?.trim() || null,
    ghiChu: input.note?.trim() || null,
    phuHuynh: input.parents.map((p) => ({
      id: null,
      hoTen: p.fullName.trim(),
      soDienThoai: p.phone.trim(),
      quanHe: p.relation,
    })),
    coSoId: toNumericCampusId(input.campusId),
    ngayDangKy: input.registeredDate ? toApiDate(input.registeredDate) : null,
    monHocIds: input.monHocIds,
    hocPhanHoa: input.hocPhanHoa,
    datCoc: input.deposit
      ? {
          soTien: input.deposit.amount,
          ngayNop: toApiDate(input.deposit.paidDate),
          hinhThuc: input.deposit.method,
        }
      : undefined,
    xacNhanTrung: input.confirmDuplicate,
  };

  const res = await apiClient.post<ApiHocSinhChiTietDto>('/hoc-sinh', payload);
  return mapApiDetail(res.data);
}

/** Cập nhật thông tin hồ sơ học sinh và phụ huynh (UC3) */
export async function updateStudentProfile(
  studentId: string,
  input: {
    fullName: string;
    schoolName?: string;
    grade: GradeLevel;
    address?: string;
    note?: string;
    parents: StudentParentEntry[];
  },
): Promise<StudentProfile> {
  const payload: ApiHocSinhSuaDto = {
    hoTen: input.fullName.trim(),
    truong: input.schoolName?.trim() || null,
    khoi: input.grade,
    diaChi: input.address?.trim() || null,
    ghiChu: input.note?.trim() || null,
    phuHuynh: input.parents.map((p) => ({
      id: p.id ?? null,
      hoTen: p.fullName.trim(),
      soDienThoai: p.phone.trim(),
      quanHe: p.relation,
    })),
  };

  const res = await apiClient.put<ApiHocSinhChiTietDto>(`/hoc-sinh/${studentId}`, payload);
  return mapApiDetail(res.data);
}

/** Ghi nhận đặt cọc, mỗi học sinh một lần (UC3) */
export async function addStudentDeposit(
  studentId: string,
  input: { amount: number; paidDate: string; method: 'TienMat' | 'ChuyenKhoan' },
): Promise<string> {
  const payload: ApiDatCocNhapDto = {
    soTien: input.amount,
    ngayNop: toApiDate(input.paidDate),
    hinhThuc: input.method,
  };
  await apiClient.post(`/hoc-sinh/${studentId}/dat-coc`, payload);
  return `Đã ghi nhận đặt cọc ${formatCurrencyVND(input.amount)}.`;
}

/** Đăng ký thêm môn cho học sinh (UC3) */
export async function addStudentSubject(studentId: string, monHocId: number): Promise<string> {
  await apiClient.post(`/hoc-sinh/${studentId}/mon-hoc`, { monHocId });
  return 'Đã thêm môn đăng ký cho học sinh.';
}

/** Dừng học một môn của học sinh (UC3) */
export async function stopStudentSubject(
  studentId: string,
  monHocId: number,
  effectiveDate: string,
): Promise<string> {
  await apiClient.post(`/hoc-sinh/${studentId}/mon-hoc/${monHocId}/dung`, {
    ngay: toApiDate(effectiveDate),
  });
  return 'Đã ghi nhận dừng học môn.';
}

/** Đổi trạng thái học sinh (UC3). Trả về câu thông báo kết quả. */
export async function updateStudentStatus(params: {
  studentId: string;
  newStatus: StudentStatus;
  effectiveDate: string;
  reason: string;
  newCampusId?: string | null;
}): Promise<string> {
  const payload: ApiDoiTrangThaiDto = {
    trangThai: toApiStudentStatus(params.newStatus),
    ngayApDung: toApiDate(params.effectiveDate),
    lyDo: params.reason.trim(),
    coSoMoiId:
      params.newStatus === 'Chuyển cơ sở' && params.newCampusId
        ? toNumericCampusId(params.newCampusId)
        : null,
  };

  const res = await apiClient.post<ApiKetQuaDoiTrangThaiDto>(
    `/hoc-sinh/${params.studentId}/trang-thai`,
    payload,
  );
  const text = `Đã cập nhật trạng thái sang ${fromApiStudentStatus(res.data.trangThai)}.`;
  const pendingDeposit = res.data.tienCocChoQuyetToan ?? null;
  return pendingDeposit === null
    ? text
    : `${text} Tiền cọc ${formatCurrencyVND(pendingDeposit)} chờ kế toán quyết toán.`;
}
