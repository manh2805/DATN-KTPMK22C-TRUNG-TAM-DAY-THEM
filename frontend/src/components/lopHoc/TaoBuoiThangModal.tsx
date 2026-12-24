import React, { useState } from 'react';
import { DatePicker, message, Modal, Typography } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { taoBuoiTheoLich } from '../../api/buoiHocApi';
import { showApiError } from '../../api/client';

interface TaoBuoiThangModalProps {
  coSoId: number;
  onCancel: () => void;
  onXong: () => void;
}

/** Tạo buổi học của một tháng theo lịch hằng tuần cho mọi lớp đang mở */
export const TaoBuoiThangModal: React.FC<TaoBuoiThangModalProps> = ({
  coSoId,
  onCancel,
  onXong,
}) => {
  const [thang, setThang] = useState<Dayjs>(dayjs().add(1, 'month')); // Thường tạo trước cho tháng sau
  const [dangLuu, setDangLuu] = useState(false);

  const tao = async () => {
    setDangLuu(true);
    try {
      const soBuoi = await taoBuoiTheoLich(coSoId, thang.month() + 1, thang.year());
      message.success(
        soBuoi > 0
          ? `Đã tạo ${soBuoi} buổi học tháng ${thang.format('MM/YYYY')}.`
          : `Tháng ${thang.format('MM/YYYY')} đã có đủ buổi học theo lịch.`,
      );
      onXong();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title="Tạo buổi học cho tháng"
      okText="Tạo buổi học"
      cancelText="Hủy"
      confirmLoading={dangLuu}
      onOk={() => void tao()}
      onCancel={onCancel}
      width={420}
    >
      <Typography.Paragraph type="secondary">
        Tạo theo lịch hằng tuần cho mọi lớp đang mở. Bấm lại nhiều lần không bị trùng.
      </Typography.Paragraph>
      <DatePicker
        picker="month"
        format="MM/YYYY"
        allowClear={false}
        style={{ width: '100%' }}
        value={thang}
        onChange={(d) => {
          if (d) setThang(d);
        }}
      />
    </Modal>
  );
};
