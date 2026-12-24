import React, { useState } from 'react';
import { Form, Input, message, Modal, Radio, Typography } from 'antd';
import { applyServerErrorsToForm } from '../../api/client';
import { suaCong } from '../../api/luongApi';
import type { ApiChamCongDto } from '../../types/api';
import { formatDateVN } from '../../utils/format';

const { Paragraph, Text } = Typography;

interface SuaCongModalProps {
  cong: ApiChamCongDto;
  onDong: () => void;
  onDaSua: () => void;
}

/** Quản lý cơ sở tính hoặc không tính một buổi công, cũng là cách trả lời lần báo sai (UC15) */
export const SuaCongModal: React.FC<SuaCongModalProps> = ({ cong, onDong, onDaSua }) => {
  const [form] = Form.useForm<{ duocTinh: boolean; ghiChu: string }>();
  const [dangLuu, setDangLuu] = useState(false);

  const luu = async (v: { duocTinh: boolean; ghiChu: string }) => {
    setDangLuu(true);
    try {
      await suaCong(cong.id, v.duocTinh, v.ghiChu);
      message.success('Đã sửa buổi công.');
      onDaSua();
    } catch (err) {
      applyServerErrorsToForm(form, err);
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={`${cong.hoTen}, lớp ${cong.tenLop} ${cong.tenMon} ngày ${formatDateVN(cong.ngay)}`}
      okText="Lưu"
      cancelText="Đóng"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onDong}
    >
      {cong.baoSai && (
        <Paragraph>
          <Text type="secondary">Người dạy báo: </Text>
          {cong.baoSai}
        </Paragraph>
      )}
      <Form
        form={form}
        layout="vertical"
        initialValues={{ duocTinh: cong.duocTinh, ghiChu: cong.ghiChu ?? '' }}
        onFinish={(v) => void luu(v)}
      >
        <Form.Item name="duocTinh" label="Buổi công này">
          <Radio.Group
            options={[
              { value: true, label: 'Được tính lương' },
              { value: false, label: 'Không tính' },
            ]}
          />
        </Form.Item>
        <Form.Item
          name="ghiChu"
          label="Lý do"
          extra="Người dạy nhìn thấy nội dung này."
          rules={[{ required: true, whitespace: true, message: 'Nhập lý do' }]}
        >
          <Input.TextArea rows={2} maxLength={200} />
        </Form.Item>
      </Form>
    </Modal>
  );
};
