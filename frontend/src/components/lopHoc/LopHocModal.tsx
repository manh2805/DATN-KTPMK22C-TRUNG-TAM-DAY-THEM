import React, { useEffect, useState } from 'react';
import {
  Button,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  message,
  Modal,
  Row,
  Select,
  Space,
  TimePicker,
} from 'antd';
import { MinusCircleOutlined, PlusOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import { applyServerErrorsToForm } from '../../api/client';
import { createClassItem, updateClassItem } from '../../api/lopHocApi';
import type { ApiMonHoc } from '../../types/api';
import type { ClassDetail, ClassType, GradeLevel } from '../../types';
import { formatDateVN } from '../../utils/format';

interface LopHocModalProps {
  open: boolean;
  campusId: string;
  editingClass: ClassDetail | null;
  subjectCatalog: ApiMonHoc[];
  onCancel: () => void;
  onSaved: () => void;
}

const HINH_THUC_OPTIONS = ['Chính khóa', 'Phân hóa', 'Tăng cường', 'Học đuổi'].map((t) => ({
  value: t,
  label: t,
}));

const THU_OPTIONS = [
  { value: 2, label: 'Thứ 2' },
  { value: 3, label: 'Thứ 3' },
  { value: 4, label: 'Thứ 4' },
  { value: 5, label: 'Thứ 5' },
  { value: 6, label: 'Thứ 6' },
  { value: 7, label: 'Thứ 7' },
  { value: 8, label: 'Chủ nhật' },
];

function toFormSchedules(cls: ClassDetail) {
  return cls.schedules.map((s) => ({
    thu: s.thu,
    gioBatDau: dayjs(s.gioBatDau, 'HH:mm'),
    gioKetThuc: dayjs(s.gioKetThuc, 'HH:mm'),
    phong: s.phong ?? undefined,
  }));
}

/** Ô điểm bỏ trống thì gửi null */
function toNullableNumber(value: unknown): number | null {
  return value === undefined || value === null || value === '' ? null : Number(value);
}

/** Modal thêm mới hoặc sửa thông tin lớp học (UC5) */
export const LopHocModal: React.FC<LopHocModalProps> = ({
  open,
  campusId,
  editingClass,
  subjectCatalog,
  onCancel,
  onSaved,
}) => {
  const [form] = Form.useForm();
  const [saving, setSaving] = useState(false);
  const selectedType = Form.useWatch('hinhThuc', form) as ClassType | undefined;

  // Lỗi trùng phòng, trùng giờ nằm ở cả phần lịch học nên phải tự xóa khi người dùng sửa
  const clearScheduleError = () => form.setFields([{ name: 'lichHoc', errors: [] }]);

  useEffect(() => {
    if (!open) return;
    if (editingClass) {
      form.setFieldsValue({
        khoi: editingClass.grade,
        monHocId: editingClass.subjectId,
        maLop: editingClass.classCode,
        tenLop: editingClass.className,
        namHoc: editingClass.academicYear ?? '2026-2027',
        hinhThuc: editingClass.classType,
        siSoToiDa: editingClass.maxSize,
        diemChuan: editingClass.benchmarkBkt,
        diemQuaKscl: editingClass.benchmarkKscl,
        diemDauVaoTu: editingClass.entranceFrom ?? undefined,
        diemDauVaoDen: editingClass.entranceTo ?? undefined,
        donGia: editingClass.unitPrice ?? undefined,
        ngayKhaiGiang: dayjs(editingClass.startDate, 'DD/MM/YYYY'),
        lichHoc: toFormSchedules(editingClass),
      });
    } else {
      form.resetFields();
      form.setFieldsValue({
        khoi: 9,
        monHocId: subjectCatalog[0]?.id,
        namHoc: '2026-2027',
        hinhThuc: 'Chính khóa',
        siSoToiDa: 25,
        diemChuan: 5.5,
        diemQuaKscl: 6.0,
        ngayKhaiGiang: dayjs(),
        lichHoc: [
          {
            thu: 2,
            gioBatDau: dayjs('18:00', 'HH:mm'),
            gioKetThuc: dayjs('20:00', 'HH:mm'),
          },
        ],
      });
    }
  }, [open, editingClass, subjectCatalog, form]);

  const handleSubmit = async () => {
    clearScheduleError();
    let values;
    try {
      values = await form.validateFields();
    } catch {
      return;
    }

    const schedules = (
      (values.lichHoc as {
        thu: number;
        gioBatDau: dayjs.Dayjs;
        gioKetThuc: dayjs.Dayjs;
        phong?: string;
      }[]) ?? []
    ).map((s) => ({
      thu: Number(s.thu),
      gioBatDau: s.gioBatDau.format('HH:mm'),
      gioKetThuc: s.gioKetThuc.format('HH:mm'),
      phong: s.phong?.trim() || null,
    }));

    setSaving(true);
    try {
      if (editingClass) {
        const msg = await updateClassItem(editingClass.id, {
          className: values.tenLop,
          maxSize: Number(values.siSoToiDa),
          benchmarkBkt: Number(values.diemChuan),
          benchmarkKscl: Number(values.diemQuaKscl),
          entranceFrom: toNullableNumber(values.diemDauVaoTu),
          entranceTo: toNullableNumber(values.diemDauVaoDen),
          unitPrice: toNullableNumber(values.donGia),
          startDate: formatDateVN(values.ngayKhaiGiang ?? dayjs()),
          schedules,
        });
        message.success(msg);
      } else {
        const msg = await createClassItem({
          campusId,
          grade: values.khoi as GradeLevel,
          monHocId: Number(values.monHocId),
          className: values.tenLop,
          academicYear: values.namHoc,
          classType: values.hinhThuc as ClassType,
          maxSize: Number(values.siSoToiDa),
          benchmarkBkt: Number(values.diemChuan),
          benchmarkKscl: Number(values.diemQuaKscl),
          entranceFrom: toNullableNumber(values.diemDauVaoTu),
          entranceTo: toNullableNumber(values.diemDauVaoDen),
          unitPrice: toNullableNumber(values.donGia),
          startDate: formatDateVN(values.ngayKhaiGiang ?? dayjs()),
          schedules,
        });
        message.success(msg);
      }
      onSaved();
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Modal
      title={editingClass ? `Cập nhật lớp ${editingClass.classCode}` : 'Mở lớp học mới'}
      open={open}
      onCancel={onCancel}
      onOk={() => void handleSubmit()}
      okText="Lưu lớp học"
      confirmLoading={saving}
      width={740}
    >
      <Form
        form={form}
        layout="vertical"
        onValuesChange={(changed) => {
          if ('lichHoc' in changed) clearScheduleError();
        }}
      >
        <Row gutter={12}>
          <Col xs={12} sm={6}>
            <Form.Item label="Khối" name="khoi" rules={[{ required: true }]}>
              <Select
                disabled={Boolean(editingClass)}
                options={[6, 7, 8, 9].map((g) => ({ value: g, label: `Khối ${g}` }))}
              />
            </Form.Item>
          </Col>
          <Col xs={12} sm={6}>
            <Form.Item label="Môn học" name="monHocId" rules={[{ required: true }]}>
              <Select
                disabled={Boolean(editingClass)}
                options={subjectCatalog.map((m) => ({ value: m.id, label: m.tenMon }))}
              />
            </Form.Item>
          </Col>
          <Col xs={12} sm={6}>
            <Form.Item
              label="Năm học"
              name="namHoc"
              rules={[
                { required: true, message: 'Nhập năm học' },
                { pattern: /^20\d{2}-20\d{2}$/, message: 'Dạng 2026-2027' },
              ]}
            >
              <Input disabled={Boolean(editingClass)} placeholder="2026-2027" />
            </Form.Item>
          </Col>
          <Col xs={12} sm={6}>
            <Form.Item label="Hình thức" name="hinhThuc" rules={[{ required: true }]}>
              <Select disabled={Boolean(editingClass)} options={HINH_THUC_OPTIONS} />
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={12}>
          {editingClass && (
            <Col xs={12} sm={8}>
              <Form.Item label="Mã lớp" name="maLop">
                <Input disabled />
              </Form.Item>
            </Col>
          )}
          <Col xs={12} sm={editingClass ? 8 : 12}>
            <Form.Item
              label="Tên lớp (vd: 9A3)"
              name="tenLop"
              rules={[
                { required: true, message: 'Nhập tên lớp' },
                {
                  pattern: /^[A-Za-z0-9 .]{1,12}$/,
                  message: '1-12 ký tự chữ, số, dấu chấm hoặc khoảng trắng',
                },
              ]}
            >
              <Input placeholder="9A3" maxLength={12} />
            </Form.Item>
          </Col>
          <Col xs={12} sm={editingClass ? 8 : 12}>
            <Form.Item
              label="Sĩ số tối đa"
              name="siSoToiDa"
              rules={[
                { required: true, message: 'Nhập sĩ số tối đa' },
                () => ({
                  validator(_, val) {
                    if (selectedType === 'Phân hóa' && Number(val) > 15) {
                      return Promise.reject(new Error('Lớp phân hóa tối đa 15 học sinh'));
                    }
                    return Promise.resolve();
                  },
                }),
              ]}
            >
              <InputNumber min={1} max={100} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={12}>
          <Col xs={12} sm={6}>
            <Form.Item label="Điểm chuẩn" name="diemChuan" rules={[{ required: true }]}>
              <InputNumber
                min={0}
                max={10}
                step={0.5}
                decimalSeparator=","
                style={{ width: '100%' }}
              />
            </Form.Item>
          </Col>
          <Col xs={12} sm={6}>
            <Form.Item label="Điểm qua KSCL" name="diemQuaKscl" rules={[{ required: true }]}>
              <InputNumber
                min={0}
                max={10}
                step={0.5}
                decimalSeparator=","
                style={{ width: '100%' }}
              />
            </Form.Item>
          </Col>
          <Col xs={12} sm={6}>
            <Form.Item label="Đơn giá riêng (đ)" name="donGia">
              <InputNumber min={0} step={50000} style={{ width: '100%' }} placeholder="Mặc định" />
            </Form.Item>
          </Col>
          <Col xs={12} sm={6}>
            <Form.Item
              label="Ngày khai giảng"
              name="ngayKhaiGiang"
              rules={[{ required: true, message: 'Chọn ngày khai giảng' }]}
            >
              <DatePicker format="DD/MM/YYYY" style={{ width: '100%' }} />
            </Form.Item>
          </Col>
        </Row>

        <Row gutter={12}>
          <Col xs={12} sm={6}>
            <Form.Item label="Điểm đầu vào từ" name="diemDauVaoTu">
              <InputNumber
                min={0}
                max={10}
                step={0.5}
                decimalSeparator=","
                style={{ width: '100%' }}
                placeholder="Bỏ trống"
              />
            </Form.Item>
          </Col>
          <Col xs={12} sm={6}>
            <Form.Item
              label="Điểm đầu vào đến"
              name="diemDauVaoDen"
              dependencies={['diemDauVaoTu']}
              rules={[
                ({ getFieldValue }) => ({
                  validator(_, val) {
                    const from = toNullableNumber(getFieldValue('diemDauVaoTu'));
                    const to = toNullableNumber(val);
                    return from !== null && to !== null && to < from
                      ? Promise.reject(new Error('Phải lớn hơn hoặc bằng điểm "từ"'))
                      : Promise.resolve();
                  },
                }),
              ]}
            >
              <InputNumber
                min={0}
                max={10}
                step={0.5}
                decimalSeparator=","
                style={{ width: '100%' }}
                placeholder="Bỏ trống"
              />
            </Form.Item>
          </Col>
        </Row>

        <Form.Item label="Lịch học theo tuần" style={{ marginBottom: 8 }}>
          <Form.List name="lichHoc">
            {(fields, { add, remove }, { errors }) => (
              <Space orientation="vertical" size={8} style={{ width: '100%' }}>
                {fields.map((field) => (
                  <Row key={field.key} gutter={8} align="top">
                    <Col xs={12} sm={6}>
                      <Form.Item
                        name={[field.name, 'thu']}
                        rules={[{ required: true, message: 'Chọn thứ' }]}
                        style={{ marginBottom: 0 }}
                      >
                        <Select options={THU_OPTIONS} />
                      </Form.Item>
                    </Col>
                    <Col xs={12} sm={5}>
                      <Form.Item
                        name={[field.name, 'gioBatDau']}
                        rules={[{ required: true, message: 'Giờ bắt đầu' }]}
                        style={{ marginBottom: 0 }}
                      >
                        <TimePicker format="HH:mm" minuteStep={15} style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    <Col xs={12} sm={5}>
                      <Form.Item
                        name={[field.name, 'gioKetThuc']}
                        rules={[{ required: true, message: 'Giờ kết thúc' }]}
                        style={{ marginBottom: 0 }}
                      >
                        <TimePicker format="HH:mm" minuteStep={15} style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    <Col xs={9} sm={6}>
                      <Form.Item name={[field.name, 'phong']} style={{ marginBottom: 0 }}>
                        <Input placeholder="Phòng, ví dụ P104" />
                      </Form.Item>
                    </Col>
                    <Col xs={3} sm={2} style={{ textAlign: 'center', paddingTop: 4 }}>
                      {fields.length > 1 && (
                        <Button
                          type="text"
                          danger
                          icon={<MinusCircleOutlined />}
                          onClick={() => remove(field.name)}
                        />
                      )}
                    </Col>
                  </Row>
                ))}
                <Button
                  type="dashed"
                  icon={<PlusOutlined />}
                  onClick={() =>
                    add({
                      thu: 5,
                      gioBatDau: dayjs('18:00', 'HH:mm'),
                      gioKetThuc: dayjs('20:00', 'HH:mm'),
                    })
                  }
                  block
                >
                  Thêm buổi học trong tuần
                </Button>
                <Form.ErrorList errors={errors} />
              </Space>
            )}
          </Form.List>
        </Form.Item>
      </Form>
    </Modal>
  );
};
