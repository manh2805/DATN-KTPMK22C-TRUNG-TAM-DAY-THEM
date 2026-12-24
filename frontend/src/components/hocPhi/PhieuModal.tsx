import React, { useCallback, useState } from 'react';
import { Button, Form, Input, InputNumber, message, Modal, Space, Spin } from 'antd';
import { EditOutlined, PrinterOutlined } from '@ant-design/icons';
import { applyServerErrorsToForm } from '../../api/client';
import { dieuChinhPhieu, layMotPhieu } from '../../api/hocPhiApi';
import { useAuth } from '../../context/useAuth';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import { ghiTenPhieu } from '../../utils/nhanHocPhi';
import { LoadError } from '../BangRong';
import { InPhieu } from './InPhieu';
import { NoiDungPhieu } from './NoiDungPhieu';

interface PhieuModalProps {
  phieuId: number;
  onDong: () => void;
  onDaSua: () => void;
}

/** Xem, in một phiếu học phí. Kế toán được sửa số tiền khi có lý do (UC10). */
export const PhieuModal: React.FC<PhieuModalProps> = ({ phieuId, onDong, onDaSua }) => {
  const { session, currentCampus } = useAuth();
  const laKeToan = Boolean(session?.roles.includes('Ketoan'));
  const [form] = Form.useForm<{ soTien: number; lyDo: string }>();
  const {
    duLieu: phieu,
    loi,
    taiLai,
  } = useTaiDuLieu(useCallback(() => layMotPhieu(phieuId), [phieuId]));
  const [dangSua, setDangSua] = useState(false);
  const [dangLuu, setDangLuu] = useState(false);
  const [dangIn, setDangIn] = useState(false);
  const inXong = useCallback(() => setDangIn(false), []);

  const luuDieuChinh = async (v: { soTien: number; lyDo: string }) => {
    setDangLuu(true);
    try {
      await dieuChinhPhieu(phieuId, v.soTien, v.lyDo);
      message.success('Đã sửa số tiền của phiếu.');
      setDangSua(false);
      taiLai();
      onDaSua();
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={phieu ? `${ghiTenPhieu(phieu)}: ${phieu.hoTen}` : 'Phiếu học phí'}
      width={680}
      onCancel={onDong}
      footer={
        <Space wrap>
          {laKeToan && phieu && !dangSua && (
            <Button
              icon={<EditOutlined />}
              onClick={() => {
                form.setFieldsValue({ soTien: phieu.dieuChinh, lyDo: phieu.lyDoDieuChinh ?? '' });
                setDangSua(true);
              }}
            >
              Sửa số tiền
            </Button>
          )}
          <Button
            type="primary"
            icon={<PrinterOutlined />}
            disabled={!phieu || dangSua}
            onClick={() => setDangIn(true)}
          >
            In phiếu
          </Button>
        </Space>
      }
    >
      {loi && <LoadError error={loi} onRetry={taiLai} />}
      {!phieu && !loi && <Spin style={{ display: 'block', margin: 40 }} />}
      {phieu && <NoiDungPhieu phieu={phieu} coSo={currentCampus} />}
      {phieu && dangIn && <InPhieu danhSach={[phieu]} onXong={inXong} />}

      {/* Luôn giữ biểu mẫu để điền sẵn được số tiền cũ */}
      <Form
        form={form}
        layout="vertical"
        style={{ marginTop: 16, display: dangSua ? 'block' : 'none' }}
        onFinish={(v) => void luuDieuChinh(v)}
      >
        <Form.Item
          name="soTien"
          label="Số tiền cộng thêm hoặc bớt"
          extra="Bớt tiền thì ghi số âm, ví dụ -50000. Ghi 0 là bỏ điều chỉnh."
          rules={[{ required: true, message: 'Nhập số tiền' }]}
        >
          <InputNumber step={10000} style={{ width: '100%' }} />
        </Form.Item>
        <Form.Item
          name="lyDo"
          label="Lý do"
          rules={[{ required: true, whitespace: true, message: 'Nhập lý do sửa số tiền' }]}
        >
          <Input maxLength={200} />
        </Form.Item>
        <Space>
          <Button type="primary" htmlType="submit" loading={dangLuu}>
            Lưu
          </Button>
          <Button onClick={() => setDangSua(false)}>Thôi</Button>
        </Space>
      </Form>
    </Modal>
  );
};
