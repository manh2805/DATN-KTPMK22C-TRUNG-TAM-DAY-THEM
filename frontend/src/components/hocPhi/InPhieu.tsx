import React, { useEffect } from 'react';
import { createPortal } from 'react-dom';
import { useAuth } from '../../context/useAuth';
import type { ApiPhieuHocPhiDto } from '../../types/api';
import { NoiDungPhieu } from './NoiDungPhieu';

interface InPhieuProps {
  danhSach: ApiPhieuHocPhiDto[];
  onXong: () => void;
}

/** Đưa các phiếu ra vùng in, mở hộp thoại in của trình duyệt, mỗi phiếu một trang */
export const InPhieu: React.FC<InPhieuProps> = ({ danhSach, onXong }) => {
  const { currentCampus } = useAuth();

  useEffect(() => {
    // Chờ trình duyệt vẽ xong phiếu rồi mới in
    const hen = setTimeout(() => {
      window.print();
      onXong();
    }, 100);
    return () => clearTimeout(hen);
  }, [onXong]);

  return createPortal(
    <div className="vung-in">
      {danhSach.map((p) => (
        <NoiDungPhieu key={p.id} phieu={p} coSo={currentCampus} />
      ))}
    </div>,
    document.body,
  );
};
