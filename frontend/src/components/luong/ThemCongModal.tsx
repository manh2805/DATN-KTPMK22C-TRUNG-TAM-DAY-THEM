import React, { useEffect, useState } from 'react';
import { DatePicker, Form, Input, message, Modal, Radio, Select } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { layBuoiTheoNgay } from '../../api/buoiHocApi';
import { applyServerErrorsToForm, showApiError } from '../../api/client';
import { fetchDanhMucNhanSu } from '../../api/danhMucApi';
import { themCong } from '../../api/luongApi';
import type { ApiBuoiHocDto, ApiNhanSuDto } from '../../types/api';
import { fromApiTime, toApiDate } from '../../utils/format';
import { NHAN_LOAI_CONG } from '../../utils/nhanLuong';

interface DuLieuForm {
  ngay: Dayjs;
  buoiHocId: number;
  loai: 'DayThay' | 'QuanSinh';
  nhanSuId: number;
  ghiChu: string;
}

interface ThemCongModalProps {
  coSoId: number;
  thang: Dayjs;
  onDong: () => void;
  onDaThem: () => void;
}

/** Thêm công cho người làm đột xuất, không có trong phân công của lớp (UC15) */
export const ThemCongModal: React.FC<ThemCongModalProps> = ({
  coSoId,
  thang,
  onDong,
  onDaThem,
}) => {
  const [form] = Form.useForm<DuLieuForm>();
  const [dsBuoi, setDsBuoi] = useState<ApiBuoiHocDto[]>([]);
  const [dsNhanSu, setDsNhanSu] = useState<ApiNhanSuDto[]>([]);
  const [dangLuu, setDangLuu] = useState(false);
  const loai = Form.useWatch('loai', form) ?? 'DayThay';
  const ngay = Form.useWatch('ngay', form);
  const ngayChon = ngay ? toApiDate(ngay) : null;

  useEffect(() => {
    if (!ngayChon) return;
    let active = true;
    layBuoiTheoNgay(ngayChon)
      .then((ds) => {
        if (active) setDsBuoi(ds.filter((b) => b.trangThai === 'DaHoc'));
      })
      .catch(showApiError);
    return () => {
      active = false;
    };
  }, [ngayChon]);

  useEffect(() => {
    let active = true;
    fetchDanhMucNhanSu(coSoId, loai === 'DayThay' ? 'GiaoVienDayThay' : 'QuanSinh')
      .then((ds) => {
        if (active) setDsNhanSu(ds);
      })
      .catch(showApiError);
    return () => {
      active = false;
    };
  }, [coSoId, loai]);

  const luu = async (v: DuLieuForm) => {
    setDangLuu(true);
    try {
      await themCong({
        buoiHocId: v.buoiHocId,
        nhanSuId: v.nhanSuId,
        loai: v.loai,
        ghiChu: v.ghiChu,
      });
      message.success('Đã thêm buổi công.');
      onDaThem();
    } catch (err) {
      applyServerErrorsToForm(form, err);
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title="Thêm công làm đột xuất"
      okText="Lưu"
      cancelText="Đóng"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onDong}
    >
      <Form
        form={form}
        layout="vertical"
        initialValues={{ loai: 'DayThay' }}
        onFinish={(v) => void luu(v)}
      >
        <Form.Item name="ngay" label="Ngày" rules={[{ required: true, message: 'Chọn ngày' }]}>
          <DatePicker
            format="DD/MM/YYYY"
            style={{ width: '100%' }}
            defaultPickerValue={thang}
            disabledDate={(d) => !d.isSame(thang, 'month') || d.isAfter(dayjs())}
            onChange={() => form.setFieldValue('buoiHocId', undefined)}
          />
        </Form.Item>
        <Form.Item
          name="buoiHocId"
          label="Buổi học"
          extra="Chỉ có các buổi đã điểm danh."
          rules={[{ required: true, message: 'Chọn buổi học' }]}
        >
          <Select
            disabled={!ngayChon}
            placeholder="Chọn lớp và giờ học"
            options={dsBuoi.map((b) => ({
              value: b.id,
              label: `${b.tenLop} ${b.tenMon}, ${fromApiTime(b.gioBatDau)} đến ${fromApiTime(b.gioKetThuc)}`,
            }))}
          />
        </Form.Item>
        <Form.Item
          name="loai"
          label="Việc đã làm"
          extra={
            loai === 'DayThay' ? 'Công của giáo viên chính ở buổi đó sẽ không tính nữa.' : undefined
          }
        >
          <Radio.Group
            options={[
              { value: 'DayThay', label: NHAN_LOAI_CONG.DayThay },
              { value: 'QuanSinh', label: NHAN_LOAI_CONG.QuanSinh },
            ]}
            onChange={() => form.setFieldValue('nhanSuId', undefined)}
          />
        </Form.Item>
        <Form.Item
          name="nhanSuId"
          label="Người làm"
          rules={[{ required: true, message: 'Chọn người làm' }]}
        >
          <Select
            showSearch={{ optionFilterProp: 'label' }}
            placeholder="Chọn người"
            options={dsNhanSu.map((n) => ({ value: n.id, label: n.hoTen }))}
          />
        </Form.Item>
        <Form.Item
          name="ghiChu"
          label="Lý do"
          rules={[{ required: true, whitespace: true, message: 'Nhập lý do' }]}
        >
          <Input maxLength={200} placeholder="Ví dụ: giáo viên chính ốm đột xuất" />
        </Form.Item>
      </Form>
    </Modal>
  );
};
