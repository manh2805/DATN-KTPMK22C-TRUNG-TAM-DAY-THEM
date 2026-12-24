import { useEffect, useState } from 'react';
import { getErrorText } from '../api/client';
import { fetchManageClassesPage } from '../api/lopHocApi';
import type { ClassRoom } from '../types';

/** Các lớp đang mở mà người dùng được xem ở cơ sở đang chọn, dùng cho ô chọn lớp */
export function useLopDangMo(campusId: string) {
  const [dsLop, setDsLop] = useState<ClassRoom[] | null>(null); // null là đang tải
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);

  useEffect(() => {
    let active = true;
    fetchManageClassesPage({ campusId, status: 'Đang mở', pageSize: 100 })
      .then((trang) => {
        if (!active) return;
        setDsLop(trang.items);
        setLoi(null);
      })
      .catch((err: unknown) => {
        if (active) setLoi(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [campusId, lanTai]);

  return {
    dsLop,
    loi,
    taiLai: () => {
      setLoi(null);
      setLanTai((n) => n + 1);
    },
  };
}

/** Tên lớp ghi trong ô chọn, ví dụ "9A1 · Toán" */
export function ghiTenLop(lop: ClassRoom): string {
  return `${lop.className} · ${lop.subject}`;
}
