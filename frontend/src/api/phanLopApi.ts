import type {
  ApiChuyenLopDto,
  ApiHocDuoiDto,
  ApiHocSinhChoLopDto,
  ApiKetQuaXepLopDto,
  ApiLopConChoDto,
  ApiNhapDiemDto,
  ApiXepLopDto,
} from '../types/api';
import type { CatchUpStudent, GradeLevel, OpenClass, UnassignedStudent } from '../types';
import { fromApiDate, toApiDate } from '../utils/format';
import { toNumericCampusId } from './authApi';
import { apiClient } from './client';
import { fromApiStudentStatus } from './hoSoHocSinhApi';
import { fromApiClassType, mapSchedules } from './lopHocApi';

function toQuery(campusId: string, grade: GradeLevel, monHocId: number) {
  return { CoSoId: toNumericCampusId(campusId), Khoi: grade, MonHocId: monHocId };
}

/** Học sinh chờ phân lớp theo cơ sở, khối và môn đăng ký (UC4) */
export async function fetchUnassignedStudents(
  campusId: string,
  grade: GradeLevel,
  monHocId: number,
): Promise<UnassignedStudent[]> {
  const res = await apiClient.get<ApiHocSinhChoLopDto[]>('/phan-lop/hoc-sinh-cho', {
    params: toQuery(campusId, grade, monHocId),
  });
  return res.data.map((item) => ({
    id: String(item.hocSinhId),
    registrationId: item.dangKyHocId,
    studentCode: item.maHs ?? `HS${item.hocSinhId}`,
    fullName: item.hoTen ?? '',
    schoolName: item.truong,
    studentStatusLabel: fromApiStudentStatus(item.trangThai),
    entranceScore: item.diemDauVao ?? null,
    placementScore: item.diemXepLop ?? null,
  }));
}

/** Học sinh đang học đuổi của môn đang chọn (UC4) */
export async function fetchCatchUpStudents(
  campusId: string,
  grade: GradeLevel,
  monHocId: number,
): Promise<CatchUpStudent[]> {
  const res = await apiClient.get<ApiHocDuoiDto[]>('/phan-lop/hoc-duoi', {
    params: toQuery(campusId, grade, monHocId),
  });
  return res.data.map((item) => ({
    id: String(item.xepLopId),
    registrationId: item.dangKyHocId,
    xepLopId: item.xepLopId,
    studentCode: item.maHs ?? `HS${item.hocSinhId}`,
    fullName: item.hoTen ?? '',
    classId: String(item.lopHocId),
    className: item.tenLop ?? '',
    startDate: fromApiDate(item.ngayBatDau),
    extraClass: item.lopHocDuoi,
    confirmedBy: item.nguoiXacNhanDat,
  }));
}

/** Lưu điểm thi đầu vào của một học sinh, null là xóa điểm (UC4) */
export async function updateStudentEntranceScore(
  dangKyHocId: number,
  diem: number | null,
): Promise<void> {
  const payload: ApiNhapDiemDto[] = [{ dangKyHocId, diem }];
  await apiClient.put('/phan-lop/diem-dau-vao', payload);
}

/** Lớp đang mở cùng khối, cùng môn (UC4) */
export async function fetchOpenClasses(
  campusId: string,
  grade: GradeLevel,
  monHocId: number,
): Promise<OpenClass[]> {
  const res = await apiClient.get<ApiLopConChoDto[]>('/phan-lop/lop-con-cho', {
    params: toQuery(campusId, grade, monHocId),
  });
  return res.data.map((cls) => ({
    id: String(cls.id),
    classCode: cls.maLop ?? cls.tenLop ?? String(cls.id),
    className: cls.tenLop ?? '',
    classType: fromApiClassType(cls.hinhThuc),
    currentSize: cls.siSo,
    maxSize: cls.siSoToiDa,
    startDate: fromApiDate(cls.ngayKhaiGiang),
    remainingSlots: cls.conTrong,
    // Lớp tăng cường học thêm nên vào lúc nào cũng được, không phải học đuổi
    mustCatchUp: cls.daHocHon2Tuan && cls.hinhThuc !== 'TangCuong',
    entranceFrom: cls.diemDauVaoTu ?? null,
    entranceTo: cls.diemDauVaoDen ?? null,
    schedules: mapSchedules(cls.lichHoc),
  }));
}

/** Các lớp học đuổi đang mở cùng khối, cùng môn */
export async function fetchCatchUpClasses(
  campusId: string,
  grade: GradeLevel,
  monHocId: number,
): Promise<ApiLopConChoDto[]> {
  const res = await apiClient.get<ApiLopConChoDto[]>('/phan-lop/lop-con-cho', {
    params: { ...toQuery(campusId, grade, monHocId), hocDuoi: true },
  });
  return res.data;
}

/** Xếp học sinh vào lớp (UC4). Ngày dạng yyyy-MM-dd. */
export async function assignStudentToClass(
  payload: ApiXepLopDto,
): Promise<{ message: string; isCatchUp: boolean }> {
  const res = await apiClient.post<ApiKetQuaXepLopDto>('/phan-lop', payload);
  return {
    isCatchUp: res.data.loai === 'HocDuoi',
    message: res.data.thongBao ?? 'Đã xếp lớp cho học sinh.',
  };
}

/** Chuyển học sinh sang lớp khác, hoặc xếp học sinh học đuổi đã đạt vào lớp chính (UC4) */
export async function transferStudentClass(
  xepLopId: number,
  payload: ApiChuyenLopDto,
): Promise<string> {
  const res = await apiClient.post<ApiKetQuaXepLopDto>(`/phan-lop/${xepLopId}/chuyen-lop`, payload);
  return res.data.thongBao ?? 'Đã chuyển lớp cho học sinh.';
}

/** Rời lớp khi học sinh không tiếp tục học đuổi (UC4) */
export async function leaveCatchUpClass(xepLopId: number, leaveDate: string): Promise<string> {
  await apiClient.post(`/phan-lop/${xepLopId}/roi-lop`, { ngay: toApiDate(leaveDate) });
  return `Đã ghi nhận rời lớp từ ngày ${leaveDate}.`;
}
