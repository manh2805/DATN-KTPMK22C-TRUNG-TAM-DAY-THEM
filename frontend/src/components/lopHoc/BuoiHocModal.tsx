import React, { useState } from 'react';
import { Checkbox, Col, DatePicker, Form, Input, message, Modal, Row, TimePicker } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { suaBuoi, themBuoi } from '../../api/buoiHocApi';
import { applyServerErrorsToForm } from '../../api/client';
import type { ApiBuoiHocDto } from '../../types/api';
import { ghiNgayHoc } from '../../utils/buoiHoc';

interface BuoiHocForm {
  ngay: Dayjs;
  gioBatDau: Dayjs;
  gioKetThuc: Dayjs;
  phong?: string;
  coKiemTra: boolean;
}

interface BuoiHocModalProps {
  lopHocId: number;
  buoi: ApiBuoiHocDto | null; // null là thêm buổi ngoài lịch
  onCancel: () => void;
  onDaLuu: (ngay: string) => void;
}

const docGio = (gio: string) => dayjs(gio, 'HH:mm:ss');

/** Thêm buổi học bù cho cả lớp hoặc sửa giờ, phòng của một buổi */
export const BuoiHocModal: React.FC<BuoiHocModalProps> = ({
  lopHocId,
  buoi,
  onCancel,
  onDaLuu,
}) => {
  const [form] = Form.useForm<BuoiHocForm>();
  const [dangLuu, setDangLuu] = useState(false);

  const luu = async (v: BuoiHocForm) => {
    const thongTin = {
      gioBatDau: v.gioBatDau.format('HH:mm:ss'),
      gioKetThuc: v.gioKetThuc.format('HH:mm:ss'),
      phong: v.phong?.trim() || null,
      coKiemTra: v.coKiemTra,
    };
    const ngay = buoi ? buoi.ngay : v.ngay.format('YYYY-MM-DD');
    setDangLuu(true);
    try {
      if (buoi) await suaBuoi(buoi.id, thongTin);
      else await themBuoi(lopHocId, { ...thongTin, ngay });
      message.success(buoi ? 'Đã sửa buổi học.' : 'Đã thêm buổi học.');
      onDaLuu(ngay);
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={buoi ? `Sửa buổi học ${ghiNgayHoc(buoi.ngay)}` : 'Thêm buổi học ngoài lịch'}
      okText="Lưu"
      cancelText="Hủy"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onCancel}
      width={460}
    >
      <Form
        form={form}
        layout="vertical"
        onFinish={(v) => void luu(v)}
        initialValues={{
          ngay: dayjs(),
          gioBatDau: buoi ? docGio(buoi.gioBatDau) : undefined,
          gioKetThuc: buoi ? docGio(buoi.gioKetThuc) : undefined,
          phong: buoi?.phong ?? '',
          coKiemTra: buoi?.coKiemTra ?? true,
        }}
      >
        {!buoi && (
          <Form.Item
            label="Ngày học"
            name="ngay"
            rules={[{ required: true, message: 'Chọn ngày học' }]}
          >
            <DatePicker format="DD/MM/YYYY" allowClear={false} style={{ width: '100%' }} />
          </Form.Item>
        )}
        <Row gutter={12}>
          <Col span={8}>
            <Form.Item
              label="Bắt đầu"
              name="gioBatDau"
              rules={[{ required: true, message: 'Chọn giờ' }]}
            >
              <TimePicker format="HH:mm" minuteStep={15} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
          <Col span={8}>
            <Form.Item
              label="Kết thúc"
              name="gioKetThuc"
              rules={[{ required: true, message: 'Chọn giờ' }]}
            >
              <TimePicker format="HH:mm" minuteStep={15} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
          <Col span={8}>
            <Form.Item label="Phòng" name="phong">
              <Input maxLength={10} placeholder="Ví dụ P104" />
            </Form.Item>
          </Col>
        </Row>
        <Form.Item name="coKiemTra" valuePropName="checked">
          <Checkbox>Buổi có bài kiểm tra</Checkbox>
        </Form.Item>
      </Form>
    </Modal>
  );
};
