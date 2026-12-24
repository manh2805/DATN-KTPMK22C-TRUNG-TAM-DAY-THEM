import React, { useEffect, useState } from 'react';
import {
  Alert,
  Button,
  DatePicker,
  Descriptions,
  Divider,
  Form,
  Input,
  InputNumber,
  message,
  Modal,
  Popconfirm,
  Select,
  Space,
  Spin,
  Tag,
  Typography,
} from 'antd';
import { EditOutlined, PlusOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import { applyServerErrorsToForm, getErrorText, showApiError } from '../../api/client';
import {
  addStudentDeposit,
  addStudentSubject,
  fetchStudentDetail,
  stopStudentSubject,
  updateStudentStatus,
} from '../../api/hoSoHocSinhApi';
import type { ApiCoSo, ApiMonHoc } from '../../types/api';
import type { StudentProfile, StudentStatus } from '../../types';
import { formatCurrencyVND, formatDateVN, formatScoreVN } from '../../utils/format';
import { LoadError } from '../BangRong';

const { Text } = Typography;

const TIEN_COC_MAC_DINH = 1_000_000;

const STATUS_OPTIONS: StudentStatus[] = [
  'Chờ xếp lớp',
  'Đang học',
  'Tạm nghỉ',
  'Đình chỉ',
  'Nghỉ hẳn',
  'Chuyển cơ sở',
];

const RELATION_LABEL: Record<'Bo' | 'Me' | 'Khac', string> = {
  Bo: 'Bố',
  Me: 'Mẹ',
  Khac: 'Khác',
};

interface StudentDetailStatusModalProps {
  studentId: string | null;
  subjectCatalog: ApiMonHoc[];
  campusCatalog: ApiCoSo[];
  onCancel: () => void;
  onUpdated: () => void; // Đổi trạng thái xong, đóng hộp và tải lại danh sách
  onChanged: () => void; // Đổi môn, đặt cọc xong, chỉ tải lại danh sách
  onOpenEdit: (student: StudentProfile) => void;
}

/** Modal xem chi tiết hồ sơ học sinh, môn đăng ký, tiền cọc và đổi trạng thái (UC3) */
export const StudentDetailStatusModal: React.FC<StudentDetailStatusModalProps> = ({
  studentId,
  subjectCatalog,
  campusCatalog,
  onCancel,
  onUpdated,
  onChanged,
  onOpenEdit,
}) => {
  const [form] = Form.useForm();
  const [depositForm] = Form.useForm();
  const [loadedDetail, setDetail] = useState<StudentProfile | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [loadTry, setLoadTry] = useState(0);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [saving, setSaving] = useState(false);
  const [showDepositBox, setShowDepositBox] = useState(false);
  const [newSubjectId, setNewSubjectId] = useState<number | undefined>();
  const [stopDate, setStopDate] = useState<dayjs.Dayjs>(dayjs());

  // Bỏ hồ sơ cũ còn nhớ khi mở sang học sinh khác
  const detail = loadedDetail?.id === studentId ? loadedDetail : null;
  const hasLeft = detail?.status === 'Nghỉ hẳn';

  const selectedStatus = Form.useWatch('newStatus', form) as StudentStatus | undefined;

  useEffect(() => {
    if (!studentId) return;
    let active = true;
    void fetchStudentDetail(studentId)
      .then((data) => {
        if (!active) return;
        setDetail(data);
        form.setFieldsValue({
          newStatus: data.status,
          effectiveDate: dayjs(),
          reason: '',
          coSoMoiId: undefined,
        });
      })
      .catch((err: unknown) => {
        if (active) setLoadError(getErrorText(err));
      })
      .finally(() => {
        if (active) setLoadingDetail(false);
      });
    return () => {
      active = false;
    };
  }, [studentId, loadTry, form]);

  const retryLoad = () => {
    setLoadError(null);
    setLoadTry((n) => n + 1);
  };

  const reloadDetail = async () => {
    if (!studentId) return;
    setLoadingDetail(true);
    try {
      const data = await fetchStudentDetail(studentId);
      if (data) setDetail(data);
    } catch (err) {
      showApiError(err);
    } finally {
      setLoadingDetail(false);
    }
  };

  const handleClose = () => {
    setDetail(null);
    setLoadError(null);
    setShowDepositBox(false);
    setNewSubjectId(undefined);
    onCancel();
  };

  const handleSaveStatus = async () => {
    if (!detail) return;
    let values;
    try {
      values = await form.validateFields();
    } catch {
      return;
    }
    setSaving(true);
    try {
      const text = await updateStudentStatus({
        studentId: detail.id,
        newStatus: values.newStatus as StudentStatus,
        effectiveDate: formatDateVN(values.effectiveDate),
        reason: values.reason,
        newCampusId: values.coSoMoiId ? String(values.coSoMoiId) : null,
      });
      message.success(text);
      onUpdated();
    } catch (err) {
      applyServerErrorsToForm(form, err, {
        trangThai: 'newStatus',
        ngayApDung: 'effectiveDate',
        lyDo: 'reason',
      });
    } finally {
      setSaving(false);
    }
  };

  const handleAddDeposit = async () => {
    if (!detail) return;
    let values;
    try {
      values = await depositForm.validateFields();
    } catch {
      return;
    }
    setSaving(true);
    try {
      const msg = await addStudentDeposit(detail.id, {
        amount: Number(values.soTien),
        paidDate: formatDateVN(values.ngayNop ?? dayjs()),
        method: values.hinhThuc,
      });
      message.success(msg);
      setShowDepositBox(false);
      depositForm.resetFields();
      onChanged();
      await reloadDetail();
    } catch (err) {
      applyServerErrorsToForm(depositForm, err);
    } finally {
      setSaving(false);
    }
  };

  const handleAddSubject = async () => {
    if (!detail || !newSubjectId) return;
    setSaving(true);
    try {
      const msg = await addStudentSubject(detail.id, newSubjectId);
      message.success(msg);
      setNewSubjectId(undefined);
      onChanged();
      await reloadDetail();
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setSaving(false);
    }
  };

  const handleStopSubject = async (monHocId: number) => {
    if (!detail) return;
    setSaving(true);
    try {
      const msg = await stopStudentSubject(detail.id, monHocId, formatDateVN(stopDate));
      message.success(msg);
      onChanged();
      await reloadDetail();
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setSaving(false);
    }
  };

  // Mỗi học sinh chỉ đặt cọc một lần, em đã nghỉ hẳn thì không nhận cọc
  const canDeposit = !hasLeft && detail?.depositAmount === null;

  const activeSubjectIds = new Set(
    (detail?.subjectRegistrations ?? [])
      .filter((r) => r.status !== 'DaDung')
      .map((r) => r.subjectId),
  );
  const availableSubjects = subjectCatalog.filter((s) => !activeSubjectIds.has(s.id));

  const targetCampusOptions = campusCatalog
    .filter((c) => String(c.id) !== detail?.campusId)
    .map((c) => ({ value: String(c.id), label: c.tenCoSo }));

  return (
    <Modal
      title={
        detail ? `Hồ sơ ${detail.studentCode} — ${detail.fullName}` : 'Chi tiết hồ sơ học sinh'
      }
      open={Boolean(studentId)}
      onCancel={handleClose}
      onOk={() => void handleSaveStatus()}
      okText="Cập nhật trạng thái"
      okButtonProps={{ disabled: !detail }}
      confirmLoading={saving}
      width={760}
    >
      {!detail && loadError && <LoadError error={loadError} onRetry={retryLoad} />}
      <Spin spinning={loadingDetail || (!detail && !loadError && Boolean(studentId))}>
        {detail && (
          <Space orientation="vertical" size={14} style={{ width: '100%' }}>
            <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
              <Button size="small" icon={<EditOutlined />} onClick={() => onOpenEdit(detail)}>
                Sửa hồ sơ & phụ huynh
              </Button>
            </div>

            <Descriptions size="small" bordered column={{ xs: 1, sm: 2 }}>
              <Descriptions.Item label="Trường / Khối">
                {detail.schoolName || '—'} (Khối {detail.grade})
              </Descriptions.Item>
              <Descriptions.Item label="Cơ sở / Ngày ĐK">
                {detail.campusName ?? detail.campusId}
                {detail.registeredDate ? ` · ${detail.registeredDate}` : ''}
              </Descriptions.Item>
              <Descriptions.Item label="Địa chỉ">{detail.address || '—'}</Descriptions.Item>
              <Descriptions.Item label="Lớp đang học">
                {detail.enrolledClassCodes.length > 0
                  ? detail.enrolledClassCodes.join(', ')
                  : 'Chưa xếp lớp'}
              </Descriptions.Item>
              <Descriptions.Item label="Tiền cọc">
                {detail.depositAmount === null ? (
                  hasLeft || detail.deposits.length > 0 ? (
                    'Không giữ tiền cọc'
                  ) : (
                    <Tag color="gold">Chưa đặt cọc</Tag>
                  )
                ) : (
                  formatCurrencyVND(detail.depositAmount)
                )}
              </Descriptions.Item>
              <Descriptions.Item label="Ghi chú">{detail.note || '—'}</Descriptions.Item>
            </Descriptions>

            <div>
              <Text strong style={{ display: 'block', marginBottom: 6 }}>
                Phụ huynh:
              </Text>
              <Space orientation="vertical" size={4}>
                {detail.parents.map((p, idx) => (
                  <Text key={`${p.id ?? idx}-${p.phone}`}>
                    • {RELATION_LABEL[p.relation]}: <Text strong>{p.fullName}</Text> — {p.phone}
                  </Text>
                ))}
              </Space>
            </div>

            <div>
              <Space style={{ marginBottom: 6 }}>
                <Text strong>Môn đăng ký:</Text>
                {!hasLeft && (
                  <>
                    <Select
                      size="small"
                      style={{ width: 140 }}
                      placeholder="Thêm môn..."
                      value={newSubjectId}
                      onChange={(v) => setNewSubjectId(v)}
                      options={availableSubjects.map((s) => ({ value: s.id, label: s.tenMon }))}
                    />
                    <Button
                      size="small"
                      icon={<PlusOutlined />}
                      disabled={!newSubjectId}
                      loading={saving}
                      onClick={() => void handleAddSubject()}
                    >
                      Thêm môn
                    </Button>
                  </>
                )}
              </Space>

              <Space orientation="vertical" size={6} style={{ width: '100%' }}>
                {detail.subjectRegistrations.length > 0 ? (
                  detail.subjectRegistrations.map((reg) => (
                    <Space key={reg.registrationId} wrap>
                      <Tag color={reg.status === 'DaDung' ? 'default' : 'blue'}>
                        {reg.subjectName}
                      </Tag>
                      <Text type="secondary" style={{ fontSize: 12 }}>
                        ĐK: {reg.registeredDate}
                        {reg.entranceScore !== null
                          ? ` · Điểm ĐV: ${formatScoreVN(reg.entranceScore)}`
                          : ''}
                      </Text>
                      {reg.status !== 'DaDung' && !hasLeft && (
                        <Popconfirm
                          title={`Dừng học môn ${reg.subjectName}?`}
                          description={
                            <DatePicker
                              size="small"
                              format="DD/MM/YYYY"
                              value={stopDate}
                              onChange={(d) => setStopDate(d ?? dayjs())}
                            />
                          }
                          okText="Xác nhận dừng"
                          cancelText="Hủy"
                          onConfirm={() => void handleStopSubject(reg.subjectId)}
                        >
                          <Button size="small" danger type="link">
                            Dừng môn
                          </Button>
                        </Popconfirm>
                      )}
                    </Space>
                  ))
                ) : (
                  <Text type="secondary">Chưa đăng ký môn nào.</Text>
                )}
              </Space>
            </div>

            <div>
              <Space>
                <Text strong>Lịch sử đặt cọc:</Text>
                {canDeposit && (
                  <Button size="small" onClick={() => setShowDepositBox((v) => !v)}>
                    {showDepositBox ? 'Ẩn form đặt cọc' : 'Ghi nhận đặt cọc'}
                  </Button>
                )}
              </Space>
              {detail.deposits.length > 0 && (
                <Space orientation="vertical" size={2} style={{ display: 'flex', marginTop: 6 }}>
                  {detail.deposits.map((d, idx) => (
                    <Text key={`${d.id ?? idx}`} type="secondary" style={{ fontSize: 12 }}>
                      • {d.paidDate}: {formatCurrencyVND(d.amount)} (
                      {d.method === 'ChuyenKhoan' ? 'Chuyển khoản' : 'Tiền mặt'})
                      {d.refundedDate
                        ? `. Đã trả lại ${formatCurrencyVND(d.refundedAmount ?? 0)} ngày ${d.refundedDate}`
                        : ''}
                    </Text>
                  ))}
                </Space>
              )}
              {canDeposit && showDepositBox && (
                <Form
                  form={depositForm}
                  layout="inline"
                  style={{ marginTop: 8, rowGap: 8 }}
                  initialValues={{
                    soTien: TIEN_COC_MAC_DINH,
                    ngayNop: dayjs(),
                    hinhThuc: 'TienMat',
                  }}
                >
                  <Form.Item name="soTien" rules={[{ required: true, message: 'Nhập số tiền' }]}>
                    <InputNumber min={1000} step={100000} placeholder="Số tiền cọc" />
                  </Form.Item>
                  <Form.Item name="ngayNop" rules={[{ required: true }]}>
                    <DatePicker format="DD/MM/YYYY" />
                  </Form.Item>
                  <Form.Item name="hinhThuc" rules={[{ required: true }]}>
                    <Select
                      style={{ width: 140 }}
                      options={[
                        { value: 'TienMat', label: 'Tiền mặt' },
                        { value: 'ChuyenKhoan', label: 'Chuyển khoản' },
                      ]}
                    />
                  </Form.Item>
                  <Button type="primary" loading={saving} onClick={() => void handleAddDeposit()}>
                    Lưu tiền cọc
                  </Button>
                </Form>
              )}
            </div>

            <Divider style={{ margin: '4px 0' }} />

            {selectedStatus === 'Nghỉ hẳn' && !hasLeft && (
              <Alert
                type="info"
                showIcon
                title="Khi chuyển sang Nghỉ hẳn, học sinh rời hết các lớp. Tiền cọc và học phí còn nợ do kế toán quyết toán sau."
              />
            )}

            <Form form={form} layout="vertical">
              <Form.Item label="Trạng thái mới" name="newStatus" rules={[{ required: true }]}>
                <Select
                  options={STATUS_OPTIONS.map((s) => ({
                    value: s,
                    label: s,
                  }))}
                />
              </Form.Item>
              {selectedStatus === 'Chuyển cơ sở' && (
                <Form.Item
                  label="Cơ sở chuyển đến"
                  name="coSoMoiId"
                  rules={[{ required: true, message: 'Vui lòng chọn cơ sở mới' }]}
                >
                  <Select options={targetCampusOptions} placeholder="Chọn cơ sở đích..." />
                </Form.Item>
              )}
              <Form.Item
                label="Ngày hiệu lực"
                name="effectiveDate"
                rules={[{ required: true, message: 'Chọn ngày hiệu lực' }]}
              >
                <DatePicker format="DD/MM/YYYY" style={{ width: '100%' }} />
              </Form.Item>
              <Form.Item
                label="Lý do đổi trạng thái"
                name="reason"
                rules={[{ required: true, message: 'Vui lòng nhập lý do' }]}
              >
                <Input.TextArea rows={2} placeholder="Nhập lý do..." />
              </Form.Item>
            </Form>

            <div>
              <Text strong style={{ display: 'block', marginBottom: 6 }}>
                Lịch sử trạng thái:
              </Text>
              <Space orientation="vertical" size={4}>
                {detail.statusHistory.map((h, idx) => (
                  <Text key={`${h.effectiveDate}-${idx}`} type="secondary" style={{ fontSize: 12 }}>
                    • {h.effectiveDate} — <strong>{h.status}</strong>
                    {h.campusName ? ` (${h.campusName})` : ''}: {h.reason}
                  </Text>
                ))}
              </Space>
            </div>
          </Space>
        )}
      </Spin>
    </Modal>
  );
};
