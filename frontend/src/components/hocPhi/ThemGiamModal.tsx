import React, { useEffect, useState } from 'react';
import { DatePicker, Form, Input, InputNumber, message, Modal, Radio, Select } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { applyServerErrorsToForm, showApiError } from '../../api/client';
import { themGiamHocPhi } from '../../api/hocPhiApi';
import { fetchStudentDetail, fetchStudentProfilesPage } from '../../api/hoSoHocSinhApi';
import type { ApiLoaiGiam } from '../../types/api';
import { toApiDate } from '../../utils/format';
import { NHAN_LOAI_GIAM } from '../../utils/nhanHocPhi';
import { taoLuaChon } from '../../utils/nhanHocTap';

interface DuLieuForm {
  hocSinhId: string;
  dangKyHocId: number;
  loai: ApiLoaiGiam;
  phanTram: number;
  lyDo: string;
  tuNgay: Dayjs;
  denNgay: Dayjs | null;
}

interface ThemGiamModalProps {
  coSoId: number;
  onDong: () => void;
  onDaThem: () => void;
}

/** Quản lý cơ sở duyệt khuyến học hoặc miễn học phí cho một môn của học sinh */
export const ThemGiamModal: React.FC<ThemGiamModalProps> = ({ coSoId, onDong, onDaThem }) => {
  const [form] = Form.useForm<DuLieuForm>();
  const [tuKhoa, setTuKhoa] = useState('');
  const [dsHocSinh, setDsHocSinh] = useState<{ value: string; label: string }[]>([]);
  const [dsMon, setDsMon] = useState<{ value: number; label: string }[]>([]);
  const [dangLuu, setDangLuu] = useState(false);
  const hocSinhId = Form.useWatch('hocSinhId', form);
  const loai = Form.useWatch('loai', form);

  // Tìm học sinh theo chữ đang gõ, chờ 300ms để không gọi máy chủ theo từng phím
  useEffect(() => {
    let active = true;
    const hen = setTimeout(() => {
      fetchStudentProfilesPage({ campusId: String(coSoId), keyword: tuKhoa })
        .then((trang) => {
          if (!active) return;
          setDsHocSinh(
            trang.items.map((h) => ({ value: h.id, label: `${h.studentCode} ${h.fullName}` })),
          );
        })
        .catch(showApiError);
    }, 300);
    return () => {
      active = false;
      clearTimeout(hen);
    };
  }, [coSoId, tuKhoa]);

  useEffect(() => {
    if (!hocSinhId) return;
    let active = true;
    fetchStudentDetail(hocSinhId)
      .then((h) => {
        if (!active) return;
        const monDangHoc = (h?.subjectRegistrations ?? []).filter((m) => m.status !== 'DaDung');
        setDsMon(monDangHoc.map((m) => ({ value: m.registrationId, label: m.subjectName })));
      })
      .catch(showApiError);
    return () => {
      active = false;
    };
  }, [hocSinhId]);

  const luu = async (v: DuLieuForm) => {
    setDangLuu(true);
    try {
      await themGiamHocPhi({
        dangKyHocId: v.dangKyHocId,
        loai: v.loai,
        phanTram: v.loai === 'MienHocPhi' ? 100 : v.phanTram,
        lyDo: v.lyDo,
        tuNgay: toApiDate(v.tuNgay),
        denNgay: v.denNgay ? toApiDate(v.denNgay) : null,
      });
      message.success('Đã thêm khoản giảm học phí.');
      onDaThem();
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title="Thêm khoản giảm học phí"
      okText="Lưu"
      cancelText="Đóng"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onDong}
    >
      <Form
        form={form}
        layout="vertical"
        initialValues={{ loai: 'KhuyenHoc', tuNgay: dayjs().startOf('month') }}
        onFinish={(v) => void luu(v)}
      >
        <Form.Item
          name="hocSinhId"
          label="Học sinh"
          rules={[{ required: true, message: 'Chọn học sinh' }]}
        >
          <Select
            showSearch={{ filterOption: false, onSearch: setTuKhoa }}
            placeholder="Gõ mã hoặc họ tên"
            options={dsHocSinh}
            onChange={() => {
              setDsMon([]);
              form.setFieldValue('dangKyHocId', undefined);
            }}
          />
        </Form.Item>
        <Form.Item
          name="dangKyHocId"
          label="Môn được giảm"
          rules={[{ required: true, message: 'Chọn môn được giảm' }]}
        >
          <Select disabled={!hocSinhId} placeholder="Chọn môn" options={dsMon} />
        </Form.Item>
        <Form.Item name="loai" label="Hình thức">
          <Radio.Group options={taoLuaChon(NHAN_LOAI_GIAM)} />
        </Form.Item>
        {loai !== 'MienHocPhi' && (
          <Form.Item
            name="phanTram"
            label="Mức giảm (%)"
            rules={[{ required: true, message: 'Nhập mức giảm' }]}
          >
            <InputNumber min={1} max={100} precision={0} style={{ width: '100%' }} />
          </Form.Item>
        )}
        <Form.Item
          name="lyDo"
          label="Lý do"
          rules={[{ required: true, whitespace: true, message: 'Nhập lý do' }]}
        >
          <Input maxLength={200} placeholder="Ví dụ: có anh chị em cùng học" />
        </Form.Item>
        <Form.Item
          name="tuNgay"
          label="Áp dụng từ ngày"
          rules={[{ required: true, message: 'Chọn ngày bắt đầu' }]}
        >
          <DatePicker format="DD/MM/YYYY" style={{ width: '100%' }} />
        </Form.Item>
        <Form.Item name="denNgay" label="Đến ngày" extra="Bỏ trống là chưa có ngày kết thúc.">
          <DatePicker format="DD/MM/YYYY" style={{ width: '100%' }} />
        </Form.Item>
      </Form>
    </Modal>
  );
};
