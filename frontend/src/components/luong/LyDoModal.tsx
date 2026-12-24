import React, { useState } from 'react';
import { Form, Input, Modal } from 'antd';
import { applyServerErrorsToForm } from '../../api/client';

interface LyDoModalProps {
  tieuDe: string;
  nhan: string;
  okText: string;
  onDong: () => void;
  onLuu: (noiDung: string) => Promise<void>;
}

/** Hỏi lý do trước khi trả lại công, mở lại kỳ lương hoặc báo công sai */
export const LyDoModal: React.FC<LyDoModalProps> = ({ tieuDe, nhan, okText, onDong, onLuu }) => {
  const [form] = Form.useForm<{ lyDo: string }>();
  const [dangLuu, setDangLuu] = useState(false);

  const luu = async ({ lyDo }: { lyDo: string }) => {
    setDangLuu(true);
    try {
      await onLuu(lyDo);
    } catch (err) {
      applyServerErrorsToForm(form, err);
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={tieuDe}
      okText={okText}
      cancelText="Đóng"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onDong}
      width={440}
    >
      <Form form={form} layout="vertical" onFinish={(v) => void luu(v)}>
        <Form.Item
          name="lyDo"
          label={nhan}
          rules={[{ required: true, whitespace: true, message: 'Chưa nhập nội dung' }]}
        >
          <Input.TextArea rows={3} maxLength={200} />
        </Form.Item>
      </Form>
    </Modal>
  );
};
