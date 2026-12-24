import React, { useState } from 'react';
import { Form, Input, Modal } from 'antd';
import { applyServerErrorsToForm } from '../../api/client';

interface MoLaiSoModalProps {
  onCancel: () => void;
  onMoLai: (lyDo: string) => Promise<void>;
}

/** Hỏi lý do trước khi mở lại sổ đã chốt (UC9) */
export const MoLaiSoModal: React.FC<MoLaiSoModalProps> = ({ onCancel, onMoLai }) => {
  const [form] = Form.useForm<{ lyDo: string }>();
  const [dangLuu, setDangLuu] = useState(false);

  const luu = async ({ lyDo }: { lyDo: string }) => {
    setDangLuu(true);
    try {
      await onMoLai(lyDo);
    } catch (err) {
      applyServerErrorsToForm(form, err);
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title="Mở lại sổ đã chốt"
      okText="Mở lại"
      cancelText="Hủy"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onCancel}
      width={440}
    >
      <Form form={form} layout="vertical" onFinish={(v) => void luu(v)}>
        <Form.Item
          label="Lý do mở lại"
          name="lyDo"
          rules={[{ required: true, whitespace: true, message: 'Nhập lý do mở lại' }]}
        >
          <Input.TextArea rows={3} maxLength={300} />
        </Form.Item>
      </Form>
    </Modal>
  );
};
