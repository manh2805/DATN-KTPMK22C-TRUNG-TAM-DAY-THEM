import type {
  ApiHinhThucLop,
  ApiLichHocDto,
  ApiLichHocNhapDto,
  ApiHocSinhTrongLopDto,
  ApiLopHocChiTietDto,
  ApiLopHocDongDto,
  ApiLopHocSuaDto,
  ApiLopHocTaoDto,
  ApiNhiemVu,
  ApiPhanCongNhapDto,
  ApiTrangKetQua,
  ApiTrangThaiLop,
} from '../types/api';
import type {
  ClassDetail,
  ClassRoom,
  ClassScheduleSlot,
  ClassType,
  GradeLevel,
  StudentStatus,
} from '../types';
import { fromApiDate, fromApiTime, toApiDate, toApiTime } from '../utils/format';
import { toSubjectName } from '../utils/monHoc';
import { toNumericCampusId } from './authApi';
import { apiClient } from './client';
import { fromApiStudentStatus } from './hoSoHocSinhApi';

export interface ClassFilterParams {
  campusId: string;
  keyword?: string;
  grade?: GradeLevel | 'ALL';
  monHocId?: number | 'ALL';
  status?: 'Đang mở' | 'Đã đóng' | 'ALL';
  page?: number;
  pageSize?: number;
}

export interface ClassPageResult {
  items: ClassRoom[];
  total: number;
  page: number;
  pageSize: number;
}

export interface ClassStudentItem {
  xepLopId: number;
  studentId: string;
  maHs: string;
  hoTen: string;
  truong: string;
  trangThai: StudentStatus;
  loai: 'Học chính' | 'Học đuổi';
  ngayBatDau: string;
  daXacNhanDat: boolean; // Học đuổi đã được giáo viên, quản sinh xác nhận đạt
}

export function fromApiClassType(hinhThuc: ApiHinhThucLop): ClassType {
  switch (hinhThuc) {
    case 'PhanHoa':
      return 'Phân hóa';
    case 'TangCuong':
      return 'Tăng cường';
    case 'HocDuoi':
      return 'Học đuổi';
    default:
      return 'Chính khóa';
  }
}

export function toApiClassType(classType: ClassType): ApiHinhThucLop {
  switch (classType) {
    case 'Phân hóa':
      return 'PhanHoa';
    case 'Tăng cường':
      return 'TangCuong';
    case 'Học đuổi':
      return 'HocDuoi';
    default:
      return 'ChinhKhoa';
  }
}

function mapApiClassRow(dto: ApiLopHocDongDto): ClassRoom {
  return {
    id: String(dto.id),
    classCode: dto.maLop ?? String(dto.id),
    className: dto.tenLop ?? '',
    grade: dto.khoi as GradeLevel,
    subject: toSubjectName(dto.tenMon),
    subjectId: dto.monHocId,
    academicYear: dto.namHoc,
    classType: fromApiClassType(dto.hinhThuc),
    currentSize: dto.siSo,
    maxSize: dto.siSoToiDa,
    teacherNames: dto.giaoVien ?? [],
    supervisorNames: dto.quanSinh ?? [],
    status: dto.trangThai === 'DaDong' ? 'Đã đóng' : 'Đang mở',
  };
}

export function mapSchedules(lichHoc: ApiLichHocDto[] | null): ClassScheduleSlot[] {
  return (lichHoc ?? []).map((s) => ({
    ...s,
    gioBatDau: fromApiTime(s.gioBatDau),
    gioKetThuc: fromApiTime(s.gioKetThuc),
  }));
}

function toApiSchedules(schedules: ClassScheduleSlot[]): ApiLichHocNhapDto[] {
  return schedules.map((s) => ({
    thu: s.thu,
    gioBatDau: toApiTime(s.gioBatDau),
    gioKetThuc: toApiTime(s.gioKetThuc),
    phong: s.phong?.trim() || null,
  }));
}

function mapApiClassDetail(dto: ApiLopHocChiTietDto): ClassDetail {
  const assignments = (dto.phanCong ?? []).map((p) => ({
    id: p.id,
    nhanSuId: p.nhanSuId,
    hoTen: p.hoTen ?? '',
    nhiemVu: p.nhiemVu,
    tuNgay: fromApiDate(p.tuNgay),
    denNgay: p.denNgay ? fromApiDate(p.denNgay) : null,
  }));
  const namesOf = (nhiemVu: ApiNhiemVu) =>
    assignments.filter((a) => a.nhiemVu === nhiemVu && !a.denNgay).map((a) => a.hoTen);

  return {
    ...mapApiClassRow({
      ...dto,
      giaoVien: namesOf('GiaoVienChinh'),
      quanSinh: namesOf('QuanSinh'),
    }),
    startDate: fromApiDate(dto.ngayKhaiGiang),
    benchmarkBkt: dto.diemChuan,
    benchmarkKscl: dto.diemQuaKscl,
    entranceFrom: dto.diemDauVaoTu,
    entranceTo: dto.diemDauVaoDen,
    unitPrice: dto.donGia,
    schedules: mapSchedules(dto.lichHoc),
    assignments,
  };
}

/** Lấy danh sách lớp học có phân trang (UC5) */
export async function fetchManageClassesPage(params: ClassFilterParams): Promise<ClassPageResult> {
  const page = params.page ?? 1;
  const pageSize = params.pageSize ?? 20;

  const trangThaiParam: ApiTrangThaiLop | undefined =
    params.status === 'Đang mở' ? 'DangMo' : params.status === 'Đã đóng' ? 'DaDong' : undefined;

  const res = await apiClient.get<ApiTrangKetQua<ApiLopHocDongDto>>('/lop-hoc', {
    params: {
      tuKhoa: params.keyword?.trim() || undefined,
      coSoId: toNumericCampusId(params.campusId),
      khoi: params.grade && params.grade !== 'ALL' ? params.grade : undefined,
      monHocId: params.monHocId && params.monHocId !== 'ALL' ? params.monHocId : undefined,
      trangThai: trangThaiParam,
      Trang: page,
      SoDong: pageSize,
    },
  });

  return {
    items: (res.data.duLieu ?? []).map(mapApiClassRow),
    total: res.data.tongSo ?? 0,
    page: res.data.trang ?? page,
    pageSize: res.data.soDong ?? pageSize,
  };
}

/** Lấy chi tiết lớp học gồm lịch học và phân công nhân sự (UC5) */
export async function fetchClassDetail(classId: string): Promise<ClassDetail> {
  const res = await apiClient.get<ApiLopHocChiTietDto>(`/lop-hoc/${classId}`);
  return mapApiClassDetail(res.data);
}

/** Lấy danh sách học sinh trong lớp (UC5) */
export async function fetchClassStudents(classId: string): Promise<ClassStudentItem[]> {
  const res = await apiClient.get<ApiHocSinhTrongLopDto[]>(`/lop-hoc/${classId}/hoc-sinh`);
  return (res.data ?? []).map((s) => ({
    xepLopId: s.xepLopId,
    studentId: String(s.hocSinhId),
    maHs: s.maHs ?? `HS${s.hocSinhId}`,
    hoTen: s.hoTen ?? '',
    truong: s.truong ?? '',
    trangThai: fromApiStudentStatus(s.trangThai),
    loai: s.loai === 'HocDuoi' ? 'Học đuổi' : 'Học chính',
    ngayBatDau: fromApiDate(s.ngayBatDau),
    daXacNhanDat: s.daXacNhanDat,
  }));
}

/**
 * Giáo viên hoặc quản sinh đang phụ trách lớp xác nhận học đuổi đạt (UC4).
 * Học sinh vẫn học đuổi cho đến khi quản lý cơ sở xếp vào lớp chính.
 */
export async function confirmCatchUpPass(
  classId: string,
  student: ClassStudentItem,
): Promise<string> {
  await apiClient.post(`/lop-hoc/${classId}/hoc-sinh/${student.xepLopId}/xac-nhan-dat`);
  return `Đã xác nhận ${student.hoTen} học đuổi đạt. Quản lý cơ sở sẽ xếp vào lớp chính.`;
}

export interface CreateClassInput {
  campusId: string;
  grade: GradeLevel;
  monHocId: number;
  className: string;
  academicYear: string;
  classType: ClassType;
  maxSize: number;
  benchmarkBkt: number;
  benchmarkKscl: number;
  entranceFrom?: number | null;
  entranceTo?: number | null;
  unitPrice?: number | null;
  startDate: string; // dd/MM/yyyy
  schedules: ClassScheduleSlot[];
}

/** Mở lớp học mới (UC5) */
export async function createClassItem(input: CreateClassInput): Promise<string> {
  const payload: ApiLopHocTaoDto = {
    tenLop: input.className.trim(),
    siSoToiDa: input.maxSize,
    diemDauVaoTu: input.entranceFrom ?? null,
    diemDauVaoDen: input.entranceTo ?? null,
    diemChuan: input.benchmarkBkt,
    diemQuaKscl: input.benchmarkKscl,
    donGia: input.unitPrice ?? null,
    ngayKhaiGiang: toApiDate(input.startDate),
    lichHoc: toApiSchedules(input.schedules),
    coSoId: toNumericCampusId(input.campusId),
    monHocId: input.monHocId,
    khoi: input.grade,
    namHoc: input.academicYear.trim(),
    hinhThuc: toApiClassType(input.classType),
  };

  const res = await apiClient.post<ApiLopHocChiTietDto>('/lop-hoc', payload);
  return `Đã mở lớp ${res.data.maLop ?? res.data.tenLop ?? ''} thành công.`;
}

export interface UpdateClassInput {
  className: string;
  maxSize: number;
  benchmarkBkt: number;
  benchmarkKscl: number;
  entranceFrom?: number | null;
  entranceTo?: number | null;
  unitPrice?: number | null;
  startDate: string;
  schedules: ClassScheduleSlot[];
}

/** Cập nhật thông tin lớp học (UC5) */
export async function updateClassItem(classId: string, input: UpdateClassInput): Promise<string> {
  const payload: ApiLopHocSuaDto = {
    tenLop: input.className.trim(),
    siSoToiDa: input.maxSize,
    diemDauVaoTu: input.entranceFrom ?? null,
    diemDauVaoDen: input.entranceTo ?? null,
    diemChuan: input.benchmarkBkt,
    diemQuaKscl: input.benchmarkKscl,
    donGia: input.unitPrice ?? null,
    ngayKhaiGiang: toApiDate(input.startDate),
    lichHoc: toApiSchedules(input.schedules),
  };

  await apiClient.put(`/lop-hoc/${classId}`, payload);
  return 'Đã cập nhật thông tin lớp học.';
}

/** Đóng lớp (UC5) */
export async function closeClassItem(classId: string): Promise<string> {
  await apiClient.post(`/lop-hoc/${classId}/dong`);
  return 'Đã đóng lớp học.';
}

/** Phân công giáo viên chính, giáo viên dạy thay hoặc quản sinh (UC5) */
export async function assignClassStaff(
  classId: string,
  input: {
    nhanSuId: number;
    nhiemVu: ApiNhiemVu;
    tuNgay: string; // dd/MM/yyyy
    denNgay?: string | null; // dd/MM/yyyy
  },
): Promise<string> {
  const payload: ApiPhanCongNhapDto = {
    nhanSuId: input.nhanSuId,
    nhiemVu: input.nhiemVu,
    tuNgay: toApiDate(input.tuNgay),
    denNgay: input.denNgay ? toApiDate(input.denNgay) : null,
  };
  await apiClient.post(`/lop-hoc/${classId}/phan-cong`, payload);
  return 'Đã phân công nhân sự thành công.';
}

/** Kết thúc phân công nhân sự (UC5) */
export async function endClassAssignment(
  classId: string,
  phanCongId: number,
  ngay: string,
): Promise<string> {
  await apiClient.post(`/lop-hoc/${classId}/phan-cong/${phanCongId}/ket-thuc`, {
    ngay: toApiDate(ngay),
  });
  return 'Đã kết thúc phân công.';
}
