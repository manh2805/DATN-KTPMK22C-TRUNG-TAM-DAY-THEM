import React, { useState } from 'react';
import { DatePicker, Form, message, Modal } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { applyServerErrorsToForm } from '../../api/client';
import { themLanThi } from '../../api/khaoSatApi';
import type { ApiKsclChuongDto } from '../../types/api';

interface XepLanThiModalProps {
  lopHocId: number;
  chuong: ApiKsclChuongDto;
  onCancel: () => void;
  onDaThem: (baiId: number) => void;
}

/** Xếp ngày cho lần thi tiếp theo của một chương (UC8) */
export const XepLanThiModal: React.FC<XepLanThiModalProps> = ({
  lopHocId,
  chuong,
  onCancel,
  onDaThem,
}) => {
  const [form] = Form.useForm<{ ngayThi: Dayjs }>();
  const [dangLuu, setDangLuu] = useState(false);
  const lanMoi = chuong.lanThi.length + 1;

  const luu = async ({ ngayThi }: { ngayThi: Dayjs }) => {
    setDangLuu(true);
    try {
      const bai = await themLanThi(lopHocId, chuong.chuongId, ngayThi.format('YYYY-MM-DD'));
      message.success(`Đã xếp lịch thi lần ${bai.lanThi}.`);
      onDaThem(bai.id);
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={`Xếp lịch thi lần ${lanMoi}`}
      okText="Xếp lịch"
      cancelText="Hủy"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onCancel}
      width={420}
    >
      <Form
        form={form}
        layout="vertical"
        initialValues={{ ngayThi: dayjs() }}
        onFinish={(v) => void luu(v)}
      >
        <Form.Item label="Chương">
          {chuong.thuTu}. {chuong.tenChuong}
        </Form.Item>
        <Form.Item
          label="Ngày thi"
          name="ngayThi"
          rules={[{ required: true, message: 'Chọn ngày thi' }]}
        >
          <DatePicker format="DD/MM/YYYY" allowClear={false} style={{ width: '100%' }} />
        </Form.Item>
      </Form>
    </Modal>
  );
};
