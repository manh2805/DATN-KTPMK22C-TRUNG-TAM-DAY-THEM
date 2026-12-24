import { useState } from 'react';

/**
 * Giữ phần người dùng đang sửa trên bảng nhập liệu, theo mã học sinh.
 * Tải lại dữ liệu từ máy chủ không làm mất phần chưa lưu.
 */
export function useSuaDong<T extends object>() {
  const [phanSua, setPhanSua] = useState<Record<number, Partial<T>>>({});

  const suaDong = (hocSinhId: number, thayDoi: Partial<T>) => {
    setPhanSua((truoc) => ({ ...truoc, [hocSinhId]: { ...truoc[hocSinhId], ...thayDoi } }));
  };

  return {
    phanSua,
    suaDong,
    boPhanSua: () => setPhanSua({}),
    daSua: Object.keys(phanSua).length > 0,
  };
}
