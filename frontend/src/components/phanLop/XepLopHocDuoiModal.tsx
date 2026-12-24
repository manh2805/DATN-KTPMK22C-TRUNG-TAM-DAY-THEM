import React, { useEffect, useState } from 'react';
import { DatePicker, Form, message, Modal, Select, Typography } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { applyServerErrorsToForm, getErrorText } from '../../api/client';
import { assignStudentToClass, fetchCatchUpClasses } from '../../api/phanLopApi';
import type { ApiLopConChoDto } from '../../types/api';
import type { CatchUpStudent, GradeLevel } from '../../types';
import { formatThuLabel } from '../../utils/lichHoc';
import { LoadError } from '../BangRong';

const { Text } = Typography;

interface XepLopHocDuoiModalProps {
  student: CatchUpStudent;
  campusId: string;
  grade: GradeLevel;
  monHocId: number;
  onCancel: () => void;
  onDone: (text: string) => void;
}

/** Ghi lớp kèm lịch học và số chỗ, ví dụ "HD9 · Chủ nhật 08:00 · còn 12" */
function ghiLop(c: ApiLopConChoDto): string {
  const lich = (c.lichHoc ?? [])
    .map((l) => `${formatThuLabel(l.thu)} ${l.gioBatDau.slice(0, 5)}`)
    .join(', ');
  return `${c.tenLop} · ${lich} · còn ${c.conTrong}`;
}

/** Xếp học sinh đang phải học đuổi vào một lớp học đuổi cùng khối, cùng môn (UC4) */
export const XepLopHocDuoiModal: React.FC<XepLopHocDuoiModalProps> = ({
  student,
  campusId,
  grade,
  monHocId,
  onCancel,
  onDone,
}) => {
  const [form] = Form.useForm<{ lopHocId: number; ngayBatDau: Dayjs }>();
  const [dsLop, setDsLop] = useState<ApiLopConChoDto[] | null>(null);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);
  const [dangLuu, setDangLuu] = useState(false);

  useEffect(() => {
    let active = true;
    fetchCatchUpClasses(campusId, grade, monHocId)
      .then((ds) => {
        if (active) setDsLop(ds);
      })
      .catch((err: unknown) => {
        if (active) setLoi(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [campusId, grade, monHocId, lanTai]);

  const luu = async (v: { lopHocId: number; ngayBatDau: Dayjs }) => {
    setDangLuu(true);
    try {
      const { message: text } = await assignStudentToClass({
        dangKyHocId: student.registrationId,
        lopHocId: v.lopHocId,
        ngayBatDau: v.ngayBatDau.format('YYYY-MM-DD'),
      });
      message.success(text);
      onDone(text);
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title="Xếp vào lớp học đuổi"
      okText="Xếp lớp"
      cancelText="Hủy"
      confirmLoading={dangLuu}
      okButtonProps={{ disabled: !dsLop?.length }}
      onOk={form.submit}
      onCancel={onCancel}
      width={460}
    >
      <Text strong>
        {student.studentCode} — {student.fullName}
      </Text>
      <div style={{ marginBottom: 12 }}>
        <Text type="secondary">Đang chờ vào lớp {student.className}</Text>
      </div>
      {loi ? (
        <LoadError
          error={loi}
          onRetry={() => {
            setLoi(null);
            setLanTai((n) => n + 1);
          }}
        />
      ) : (
        <Form
          form={form}
          layout="vertical"
          initialValues={{ ngayBatDau: dayjs() }}
          onFinish={(v) => void luu(v)}
        >
          <Form.Item
            label="Lớp học đuổi"
            name="lopHocId"
            rules={[{ required: true, message: 'Chọn lớp học đuổi' }]}
            extra={
              dsLop?.length === 0
                ? 'Chưa có lớp học đuổi cho khối và môn này. Mở lớp hình thức Học đuổi ở màn hình Lớp học.'
                : undefined
            }
          >
            <Select
              loading={!dsLop}
              placeholder="Chọn lớp..."
              options={(dsLop ?? []).map((c) => ({ value: c.id, label: ghiLop(c) }))}
            />
          </Form.Item>
          <Form.Item
            label="Ngày bắt đầu"
            name="ngayBatDau"
            rules={[{ required: true, message: 'Chọn ngày bắt đầu' }]}
          >
            <DatePicker format="DD/MM/YYYY" allowClear={false} style={{ width: '100%' }} />
          </Form.Item>
        </Form>
      )}
    </Modal>
  );
};
