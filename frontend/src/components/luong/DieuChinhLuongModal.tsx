import React, { useState } from 'react';
import { Form, Input, InputNumber, message, Modal } from 'antd';
import { applyServerErrorsToForm } from '../../api/client';
import { dieuChinhLuong, type KyLuong } from '../../api/luongApi';
import type { ApiBangLuongDto } from '../../types/api';

interface DieuChinhLuongModalProps {
  ky: KyLuong;
  luong: ApiBangLuongDto;
  onDong: () => void;
  onDaSua: () => void;
}

/** Kế toán cộng thêm hoặc trừ lương của một người (UC16) */
export const DieuChinhLuongModal: React.FC<DieuChinhLuongModalProps> = ({
  ky,
  luong,
  onDong,
  onDaSua,
}) => {
  const [form] = Form.useForm<{ soTien: number; lyDo: string }>();
  const [dangLuu, setDangLuu] = useState(false);

  const luu = async (v: { soTien: number; lyDo: string }) => {
    setDangLuu(true);
    try {
      await dieuChinhLuong(ky, luong.nhanSuId, v.soTien, v.lyDo);
      message.success(`Đã điều chỉnh lương của ${luong.hoTen}.`);
      onDaSua();
    } catch (err) {
      applyServerErrorsToForm(form, err);
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={`Điều chỉnh lương của ${luong.hoTen}`}
      okText="Lưu"
      cancelText="Đóng"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onDong}
    >
      <Form
        form={form}
        layout="vertical"
        initialValues={{ soTien: luong.dieuChinh, lyDo: luong.lyDoDieuChinh ?? '' }}
        onFinish={(v) => void luu(v)}
      >
        <Form.Item
          name="soTien"
          label="Số tiền cộng thêm hoặc trừ đi"
          extra="Trừ tiền thì ghi số âm, ví dụ -500000. Ghi 0 là bỏ điều chỉnh."
          rules={[{ required: true, message: 'Nhập số tiền' }]}
        >
          <InputNumber step={10_000} precision={0} style={{ width: '100%' }} />
        </Form.Item>
        <Form.Item
          name="lyDo"
          label="Lý do"
          rules={[{ required: true, whitespace: true, message: 'Nhập lý do' }]}
        >
          <Input maxLength={200} placeholder="Ví dụ: đã tạm ứng ngày 15" />
        </Form.Item>
      </Form>
    </Modal>
  );
};
