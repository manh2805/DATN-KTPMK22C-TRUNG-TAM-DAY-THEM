// Kiểu dữ liệu dùng ở giao diện. Kiểu dữ liệu của máy chủ nằm ở api.ts.

export type RoleKey = 'QLtt' | 'QLcs' | 'Ketoan' | 'GV' | 'QS';

export interface RoleInfo {
  key: RoleKey;
  label: string;
}

export interface Campus {
  id: string;
  name: string;
  addressLabel?: string;
}

export interface CampusRoleEntry {
  role: RoleKey;
  campusId: string | null; // null đối với Quản lý trung tâm
  campusName?: string | null;
}

export interface UserSession {
  userId: string;
  displayName: string;
  roles: RoleKey[]; // Hợp các vai trò ở cơ sở đang chọn
  campusRoles: CampusRoleEntry[]; // Danh sách vai trò theo từng cơ sở
  assignedCampusIds: string[];
  currentCampusId: string;
  mustChangePassword: boolean;
}

// --- UC2: Tài khoản nhân sự ---
export interface StaffAccount {
  id: string;
  fullName: string;
  phone?: string | null;
  username: string;
  campusRoles: CampusRoleEntry[];
  status: 'Hoạt động' | 'Đã khóa';
  mustChangePassword: boolean;
}

// --- UC3: Hồ sơ học sinh ---
export type StudentStatus =
  | 'Chờ xếp lớp'
  | 'Đang học'
  | 'Tạm nghỉ'
  | 'Đình chỉ'
  | 'Nghỉ hẳn'
  | 'Chuyển cơ sở';

export interface StudentStatusHistoryItem {
  status: StudentStatus;
  campusName?: string | null;
  effectiveDate: string; // dd/MM/yyyy
  reason: string;
  updatedBy?: string | null;
}

export interface StudentParentEntry {
  id?: number | null;
  fullName: string;
  phone: string;
  relation: 'Bo' | 'Me' | 'Khac';
}

export interface StudentDepositEntry {
  id?: number;
  amount: number;
  paidDate: string; // dd/MM/yyyy
  method: 'TienMat' | 'ChuyenKhoan';
  refundedDate?: string | null; // Có ngày trả thì khoản cọc này không còn giữ
  refundedAmount?: number | null;
}

export interface StudentSubjectRegistrationDetail {
  registrationId: number;
  subjectId: number;
  subjectName: string;
  registeredDate: string; // dd/MM/yyyy
  entranceScore: number | null;
  status: 'DangKy' | 'ChoXepLop' | 'DangHoc' | 'TamNghi' | 'DaDung';
}

/** Một dòng trong danh sách hồ sơ học sinh */
export interface StudentRow {
  id: string;
  studentCode: string; // Dạng HS0001
  fullName: string;
  schoolName: string;
  grade: GradeLevel;
  hasDeposit: boolean;
  registeredSubjects: SubjectName[];
  status: StudentStatus;
}

/** Hồ sơ đầy đủ của một học sinh */
export interface StudentProfile {
  id: string;
  studentCode: string;
  fullName: string;
  schoolName: string;
  grade: GradeLevel;
  campusId: string;
  campusName?: string | null;
  address?: string | null;
  note?: string | null;
  registeredDate: string; // dd/MM/yyyy
  parents: StudentParentEntry[];
  depositAmount: number | null; // Tiền cọc đang giữ, null là không giữ khoản nào
  deposits: StudentDepositEntry[];
  subjectRegistrations: StudentSubjectRegistrationDetail[];
  status: StudentStatus;
  enrolledClassCodes: string[];
  statusHistory: StudentStatusHistoryItem[];
}

// --- UC4: Phân lớp ---
/** Tên môn đúng như danh mục trả về, ví dụ "Toán", "Ngữ văn" */
export type SubjectName = string;
export type GradeLevel = 6 | 7 | 8 | 9;
export type ClassType = 'Chính khóa' | 'Phân hóa' | 'Tăng cường' | 'Học đuổi';

/** Học sinh chờ xếp lớp của môn đang chọn */
export interface UnassignedStudent {
  id: string;
  registrationId: number;
  studentCode: string;
  fullName: string;
  schoolName?: string | null;
  studentStatusLabel: StudentStatus;
  entranceScore: number | null;
  placementScore: number | null; // Điểm dùng để xếp lớp, môn Lý lấy theo điểm Toán
}

/** Học sinh đang học đuổi môn đang chọn */
export interface CatchUpStudent {
  id: string;
  registrationId: number;
  xepLopId: number;
  studentCode: string;
  fullName: string;
  classId: string; // Lớp chính sẽ vào khi học đuổi đạt
  className: string;
  startDate: string; // dd/MM/yyyy
  extraClass?: string | null; // Lớp học đuổi đang học
  confirmedBy?: string | null; // Giáo viên, quản sinh đã xác nhận đạt
}

// --- UC5: Lớp học ---
export interface ClassScheduleSlot {
  thu: number;
  gioBatDau: string; // HH:mm
  gioKetThuc: string; // HH:mm
  phong?: string | null;
}

export interface ClassStaffAssignment {
  id: number;
  nhanSuId: number;
  hoTen: string;
  nhiemVu: 'GiaoVienChinh' | 'GiaoVienDayThay' | 'QuanSinh';
  tuNgay: string; // dd/MM/yyyy
  denNgay: string | null; // dd/MM/yyyy
}

/** Phần chung của lớp học ở mọi màn hình */
export interface ClassBase {
  id: string;
  classCode: string; // Ví dụ: 9A1-TOAN
  className: string;
  classType: ClassType; // Lớp phân hóa tối đa 15 học sinh (UC5)
  currentSize: number;
  maxSize: number;
}

/** Một dòng trong danh sách lớp học */
export interface ClassRoom extends ClassBase {
  grade: GradeLevel;
  subject: SubjectName;
  subjectId: number;
  academicYear?: string | null;
  teacherNames: string[];
  supervisorNames: string[];
  status: 'Đang mở' | 'Đã đóng';
}

export interface ClassDetail extends ClassRoom {
  startDate: string; // dd/MM/yyyy
  benchmarkBkt: number;
  benchmarkKscl: number;
  entranceFrom: number | null; // Khoảng điểm đầu vào gợi ý khi phân lớp
  entranceTo: number | null;
  unitPrice: number | null;
  schedules: ClassScheduleSlot[];
  assignments: ClassStaffAssignment[];
}

/** Lớp đang mở để chọn khi xếp lớp, chuyển lớp */
export interface OpenClass extends ClassBase {
  startDate: string; // dd/MM/yyyy
  remainingSlots: number;
  mustCatchUp: boolean; // Lớp đã học hơn 2 tuần, vào lớp phải học đuổi
  entranceFrom: number | null;
  entranceTo: number | null;
  schedules: ClassScheduleSlot[];
}
