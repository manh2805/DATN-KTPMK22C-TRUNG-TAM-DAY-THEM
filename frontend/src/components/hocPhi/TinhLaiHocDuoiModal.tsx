import React, { useCallback, useState } from 'react';
import { Alert, Descriptions, message, Modal, Spin } from 'antd';
import { showApiError } from '../../api/client';
import { tinhLaiHocDuoi, xemTinhLaiHocDuoi } from '../../api/hocPhiApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import { formatCurrencyVND } from '../../utils/format';
import { LoadError } from '../BangRong';

interface TinhLaiHocDuoiModalProps {
  phieuId: number;
  lopHocId: number;
  onDong: () => void;
  onDaLuu: () => void;
}

/** Học đuổi xong: thay số buổi dự kiến bằng số buổi đã học, hoàn tiền nộp thừa */
export const TinhLaiHocDuoiModal: React.FC<TinhLaiHocDuoiModalProps> = ({
  phieuId,
  lopHocId,
  onDong,
  onDaLuu,
}) => {
  const { duLieu, loi, taiLai } = useTaiDuLieu(
    useCallback(() => xemTinhLaiHocDuoi(phieuId, lopHocId), [phieuId, lopHocId]),
  );
  const [dangLuu, setDangLuu] = useState(false);

  const luu = async () => {
    setDangLuu(true);
    try {
      await tinhLaiHocDuoi(phieuId, lopHocId);
      message.success('Đã tính lại phiếu học đuổi.');
      onDaLuu();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={`Tính lại phiếu học đuổi${duLieu ? `: ${duLieu.phieu.hoTen}` : ''}`}
      okText="Lưu số tiền mới"
      cancelText="Đóng"
      confirmLoading={dangLuu}
      okButtonProps={{ disabled: !duLieu }}
      onOk={() => void luu()}
      onCancel={onDong}
    >
      {loi && <LoadError error={loi} onRetry={taiLai} />}
      {!duLieu && !loi && <Spin style={{ display: 'block', margin: 40 }} />}
      {duLieu && (
        <>
          <Descriptions
            column={1}
            size="small"
            bordered
            items={[
              ...duLieu.phieu.chiTiet.map((c) => ({
                key: `${c.lopHocId}-${c.donGia}`,
                label: `${c.tenMon}, lớp ${c.tenLop}`,
                children: `${c.soBuoi} buổi x ${formatCurrencyVND(c.donGia)}`,
              })),
              {
                key: 'tongTien',
                label: 'Tiền phiếu tính lại',
                children: formatCurrencyVND(duLieu.phieu.tongTien),
              },
              ...(duLieu.truVaoNo > 0
                ? [
                    {
                      key: 'truVaoNo',
                      label: 'Tiền thừa trừ vào phiếu còn nợ',
                      children: formatCurrencyVND(duLieu.truVaoNo),
                    },
                  ]
                : []),
            ]}
          />
          <Alert
            style={{ marginTop: 12 }}
            type={duLieu.thieuTien > 0 ? 'warning' : 'info'}
            showIcon
            title={
              duLieu.thuaTien > 0
                ? `Trả lại phụ huynh ${formatCurrencyVND(duLieu.thuaTien)}`
                : duLieu.thieuTien > 0
                  ? `Phụ huynh còn phải nộp ${formatCurrencyVND(duLieu.thieuTien)}`
                  : 'Không phải trả lại, cũng không phải nộp thêm.'
            }
          />
        </>
      )}
    </Modal>
  );
};
