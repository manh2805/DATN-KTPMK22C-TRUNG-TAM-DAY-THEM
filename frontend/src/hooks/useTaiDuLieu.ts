import { useEffect, useState } from 'react';
import { getErrorText } from '../api/client';

/**
 * Tải dữ liệu khi mở màn hình và mỗi khi điều kiện lọc đổi.
 * Hàm `tai` phải bọc trong useCallback với đúng các điều kiện lọc.
 * Trong lúc tải lại, dữ liệu cũ vẫn được giữ để bảng không bị trống.
 */
export function useTaiDuLieu<T>(tai: () => Promise<T>) {
  const [lanTai, setLanTai] = useState(0);
  const [ketQua, setKetQua] = useState<{
    tai: () => Promise<T>;
    lanTai: number;
    duLieu: T | null;
    loi: string | null;
  } | null>(null);

  useEffect(() => {
    let active = true;
    tai()
      .then((duLieu) => {
        if (active) setKetQua({ tai, lanTai, duLieu, loi: null });
      })
      .catch((err: unknown) => {
        if (active) setKetQua({ tai, lanTai, duLieu: null, loi: getErrorText(err) });
      });
    return () => {
      active = false;
    };
  }, [tai, lanTai]);

  return {
    duLieu: ketQua?.duLieu ?? null,
    loi: ketQua?.loi ?? null,
    dangTai: ketQua?.tai !== tai || ketQua.lanTai !== lanTai,
    taiLai: () => setLanTai((n) => n + 1),
  };
}
