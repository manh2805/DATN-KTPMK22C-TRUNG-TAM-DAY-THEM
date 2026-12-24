import type { ClassScheduleSlot } from '../types';

export function formatThuLabel(thu: number): string {
  return thu === 8 ? 'Chủ nhật' : `Thứ ${thu}`;
}

/** Ghép tên phòng của các buổi, phòng trùng nhau chỉ ghi một lần */
function joinRooms(schedules: ClassScheduleSlot[]): string {
  const rooms = schedules.map((s) => s.phong?.trim()).filter(Boolean);
  return Array.from(new Set(rooms)).join(', ');
}

/** Ghi lịch học gọn: các buổi cùng giờ thì gộp lại, khác giờ thì ghi từng buổi */
export function formatSchedule(slots: ClassScheduleSlot[]): string {
  if (slots.length === 0) return 'Chưa có lịch';
  const timeOf = (s: ClassScheduleSlot) => `${s.gioBatDau} - ${s.gioKetThuc}`;
  const sameTime = slots.every((s) => timeOf(s) === timeOf(slots[0]));
  const text = sameTime
    ? `${slots.map((s) => formatThuLabel(s.thu)).join(', ')} (${timeOf(slots[0])})`
    : slots.map((s) => `${formatThuLabel(s.thu)} (${timeOf(s)})`).join(', ');
  const rooms = joinRooms(slots);
  return rooms ? `${text} · ${rooms}` : text;
}
