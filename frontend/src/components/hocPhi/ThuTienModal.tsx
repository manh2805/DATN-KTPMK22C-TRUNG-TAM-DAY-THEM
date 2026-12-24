import React, { useState } from 'react';
import { Alert, DatePicker, Form, Input, InputNumber, message, Modal, Radio } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { applyServerErrorsToForm } from '../../api/client';
import { thuTien } from '../../api/hocPhiApi';
import type { ApiPhieuHocPhiDto } from '../../types/api';
import { formatCurrencyVND, formatDateVN, toApiDate } from '../../utils/format';
import { ghiTenPhieu, HINH_THUC_NOP, tinhConNoTheoNgay } from '../../utils/nhanHocPhi';

interface DuLieuForm {
  ngayNop: Dayjs;
  soTien: number;
  hinhThuc: 'TienMat' | 'ChuyenKhoan';
  ghiChu?: string;
}

interface ThuTienModalProps {
  phieu: ApiPhieuHocPhiDto;
  onDong: () => void;
  onDaThu: () => void;
}

/** Ghi nhận một lần nộp tiền cho phiếu (UC11) */
export const ThuTienModal: React.FC<ThuTienModalProps> = ({ phieu, onDong, onDaThu }) => {
  const [form] = Form.useForm<DuLieuForm>();
  const [dangLuu, setDangLuu] = useState(false);
  const ngayNop = Form.useWatch('ngayNop', form);
  const conNo = tinhConNoTheoNgay(phieu, toApiDate(ngayNop ?? dayjs()));

  const luu = async (v: DuLieuForm) => {
    setDangLuu(true);
    try {
      const kq = await thuTien(phieu.id, {
        soTien: v.soTien,
        ngayNop: toApiDate(v.ngayNop),
        hinhThuc: v.hinhThuc,
        ghiChu: v.ghiChu?.trim() || null,
      });
      message.success(
        kq.phieu.conNo > 0
          ? `Đã lưu. Phiếu còn nợ ${formatCurrencyVND(kq.phieu.conNo)}.`
          : 'Đã lưu. Phiếu đã nộp đủ.',
      );
      if (kq.daMoDinhChi) {
        Modal.info({
          title: `${phieu.hoTen} được học lại`,
          content: 'Học sinh đã nộp hết phần nợ quá hạn nên không còn bị đình chỉ.',
        });
      }
      onDaThu();
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={`Thu tiền ${ghiTenPhieu(phieu).toLowerCase()}: ${phieu.hoTen}`}
      okText="Lưu"
      cancelText="Đóng"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onDong}
    >
      {phieu.matKhuyenHoc && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 12 }}
          title={`Phiếu quá hạn ${formatDateVN(phieu.hanNop)} nên không còn khuyến học`}
          description="Nếu phụ huynh đã nộp trong hạn, hãy chọn đúng ngày nộp, khuyến học sẽ được tính lại."
        />
      )}
      <Form
        form={form}
        layout="vertical"
        initialValues={{ ngayNop: dayjs(), soTien: phieu.conNo, hinhThuc: 'TienMat' }}
        onFinish={(v) => void luu(v)}
        onValuesChange={(doi: Partial<DuLieuForm>) => {
          if (doi.ngayNop) {
            form.setFieldValue('soTien', tinhConNoTheoNgay(phieu, toApiDate(doi.ngayNop)));
          }
        }}
      >
        <Form.Item
          name="ngayNop"
          label="Ngày nộp"
          rules={[{ required: true, message: 'Chọn ngày nộp' }]}
        >
          <DatePicker
            format="DD/MM/YYYY"
            allowClear={false}
            style={{ width: '100%' }}
            minDate={dayjs(phieu.ngayPhatHanh)}
            maxDate={dayjs()}
          />
        </Form.Item>
        <Form.Item
          name="soTien"
          label={`Số tiền (còn nợ ${formatCurrencyVND(conNo)})`}
          rules={[
            { required: true, message: 'Nhập số tiền' },
            {
              validator: (_, v: number | null) => {
                if (v === null || v === undefined) return Promise.resolve();
                if (v <= 0) return Promise.reject(new Error('Số tiền phải lớn hơn 0'));
                if (v > conNo) {
                  return Promise.reject(
                    new Error(`Số tiền lớn hơn số còn nợ ${formatCurrencyVND(conNo)}`),
                  );
                }
                return Promise.resolve();
              },
            },
          ]}
        >
          <InputNumber<number>
            precision={0}
            step={50000}
            style={{ width: '100%' }}
            formatter={(v) => (v === undefined ? '' : Number(v).toLocaleString('vi-VN'))}
            parser={(chu) => Number((chu ?? '').replace(/[^\d-]/g, ''))}
          />
        </Form.Item>
        <Form.Item name="hinhThuc" label="Hình thức nộp">
          <Radio.Group options={HINH_THUC_NOP} />
        </Form.Item>
        <Form.Item name="ghiChu" label="Ghi chú">
          <Input maxLength={200} />
        </Form.Item>
      </Form>
    </Modal>
  );
};
