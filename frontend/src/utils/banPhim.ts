import type React from 'react';

/** Đánh dấu ô điểm để chuyển ô bằng bàn phím, gắn vào Input của từng dòng */
export const O_DIEM = { 'data-o-diem': true };

/** Enter, mũi tên xuống sang ô điểm dưới; mũi tên lên về ô điểm trên */
export function chuyenO(e: React.KeyboardEvent<HTMLElement>): void {
  const o = e.target as HTMLElement;
  if (!o.matches('input[data-o-diem]')) return;
  const buoc = e.key === 'Enter' || e.key === 'ArrowDown' ? 1 : e.key === 'ArrowUp' ? -1 : 0;
  if (buoc === 0) return;
  e.preventDefault();
  const tatCa = [
    ...e.currentTarget.querySelectorAll<HTMLInputElement>('input[data-o-diem]:not(:disabled)'),
  ];
  const oMoi = tatCa[tatCa.indexOf(o as HTMLInputElement) + buoc];
  oMoi?.focus();
  oMoi?.select();
}
