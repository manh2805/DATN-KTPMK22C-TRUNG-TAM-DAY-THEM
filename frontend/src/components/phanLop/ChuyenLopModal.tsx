import React, { useEffect, useState } from 'react';
import { DatePicker, Form, message, Modal, Select, Spin, Typography } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { applyServerErrorsToForm, getErrorText } from '../../api/client';
import { fetchOpenClasses, transferStudentClass } from '../../api/phanLopApi';
import type { ClassType, GradeLevel, OpenClass } from '../../types';
import { LoadError } from '../BangRong';
import { buildClassOptions } from './classOptions';

const { Text } = Typography;

export interface TransferTarget {
  studentLabel: string;
  xepLopId: number;
  isCatchUp: boolean; // Học đuổi đã đạt, xếp vào lớp chính
  currentClassId: string;
  currentClassName: string;
  currentClassType: ClassType;
  currentStartDate: string; // dd/MM/yyyy
  campusId: string;
  grade: GradeLevel;
  monHocId: number;
}

interface ChuyenLopModalProps {
  target: TransferTarget;
  onCancel: () => void;
  onDone: (resultText: string) => void;
}

/** Hộp thoại chuyển lớp, dùng chung cho "Xếp vào lớp chính" và "Chuyển lớp" (UC4) */
export const ChuyenLopModal: React.FC<ChuyenLopModalProps> = ({ target, onCancel, onDone }) => {
  const [form] = Form.useForm();
  const [classes, setClasses] = useState<OpenClass[] | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [loadTry, setLoadTry] = useState(0);
  const [saving, setSaving] = useState(false);

  const { campusId, grade, monHocId, isCatchUp, currentClassId, currentClassType } = target;

  // Ngày chuyển sau ngày vào lớp cũ và muộn nhất là ngày mai
  const firstDay = dayjs(target.currentStartDate, 'DD/MM/YYYY').add(1, 'day');
  const lastDay = dayjs().add(1, 'day');
  const defaultDay = firstDay.isAfter(dayjs(), 'day') ? firstDay : dayjs();

  useEffect(() => {
    let active = true;
    const isExtraClass = currentClassType === 'Tăng cường';
    fetchOpenClasses(campusId, grade, monHocId)
      .then((list) => {
        if (!active) return;
        // Lớp chính chỉ chuyển với lớp chính, lớp tăng cường chỉ chuyển với lớp tăng cường
        const usable = list.filter(
          (c) =>
            (c.classType === 'Tăng cường') === isExtraClass &&
            (isCatchUp || c.id !== currentClassId),
        );
        setClasses(usable);
        if (isCatchUp && usable.some((c) => c.id === currentClassId)) {
          form.setFieldValue('lopHocId', currentClassId);
        }
      })
      .catch((err: unknown) => {
        if (active) setLoadError(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [campusId, grade, monHocId, isCatchUp, currentClassId, currentClassType, loadTry, form]);

  const handleOk = async () => {
    let values: { lopHocId: string; ngayChuyen: Dayjs };
    try {
      values = await form.validateFields();
    } catch {
      return;
    }
    setSaving(true);
    try {
      const resultText = await transferStudentClass(target.xepLopId, {
        lopHocId: Number(values.lopHocId),
        ngayChuyen: values.ngayChuyen.format('YYYY-MM-DD'),
      });
      message.success(resultText);
      onDone(resultText);
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Modal
      open
      title={isCatchUp ? 'Xếp vào lớp chính' : 'Chuyển lớp'}
      okText={isCatchUp ? 'Xếp vào lớp' : 'Chuyển lớp'}
      cancelText="Hủy"
      okButtonProps={{ disabled: !classes }}
      confirmLoading={saving}
      onOk={() => void handleOk()}
      onCancel={onCancel}
      width={460}
    >
      <Text strong>{target.studentLabel}</Text>
      <div style={{ marginBottom: 12 }}>
        <Text type="secondary">
          {isCatchUp ? 'Đang học đuổi lớp' : 'Đang học lớp'} {target.currentClassName} từ{' '}
          {target.currentStartDate}
        </Text>
      </div>
      {!classes && loadError ? (
        <LoadError
          error={loadError}
          onRetry={() => {
            setLoadError(null);
            setLoadTry((n) => n + 1);
          }}
        />
      ) : (
        <Spin spinning={!classes}>
          <Form form={form} layout="vertical" initialValues={{ ngayChuyen: defaultDay }}>
            <Form.Item
              label="Lớp mới"
              name="lopHocId"
              rules={[{ required: true, message: 'Chọn lớp mới' }]}
            >
              <Select
                placeholder="Chọn lớp..."
                options={buildClassOptions(classes ?? [], null, false)}
                notFoundContent="Không có lớp nào khác cùng khối, cùng môn."
              />
            </Form.Item>
            <Form.Item
              label="Ngày đầu tiên học ở lớp mới"
              name="ngayChuyen"
              rules={[{ required: true, message: 'Chọn ngày chuyển' }]}
              extra="Muộn nhất là ngày mai."
            >
              <DatePicker
                format="DD/MM/YYYY"
                style={{ width: '100%' }}
                disabledDate={(d) => d.isBefore(firstDay, 'day') || d.isAfter(lastDay, 'day')}
              />
            </Form.Item>
          </Form>
        </Spin>
      )}
    </Modal>
  );
};
