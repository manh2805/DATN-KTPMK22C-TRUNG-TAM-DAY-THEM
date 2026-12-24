import type { SubjectName } from '../types';

/** Chuẩn hóa tên môn lấy từ danh mục. Không đoán môn khi thiếu tên. */
export function toSubjectName(tenMon?: string | null): SubjectName {
  return (tenMon ?? '').trim();
}

/** Môn Lý xếp lớp theo điểm Toán khi chưa có điểm riêng (UC4) */
export function isPhysics(subject: SubjectName): boolean {
  return ['lý', 'vật lý'].includes(subject.toLowerCase());
}
