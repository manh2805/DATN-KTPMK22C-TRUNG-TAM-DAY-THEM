import React, { useEffect, useState } from 'react';
import {
  Button,
  Col,
  DatePicker,
  Descriptions,
  Form,
  message,
  Modal,
  Popconfirm,
  Row,
  Select,
  Space,
  Spin,
  Table,
  Tabs,
  Tag,
  Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { PlusOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import { toNumericCampusId } from '../../api/authApi';
import { applyServerErrorsToForm, getErrorText, showApiError } from '../../api/client';
import { fetchDanhMucNhanSu } from '../../api/danhMucApi';
import {
  assignClassStaff,
  confirmCatchUpPass,
  endClassAssignment,
  fetchClassDetail,
  fetchClassStudents,
  type ClassStudentItem,
} from '../../api/lopHocApi';
import type { ApiNhiemVu, ApiNhanSuDto } from '../../types/api';
import type { ClassDetail, UserSession } from '../../types';
import {
  formatCurrencyVND,
  formatDateVN,
  formatEntranceRange,
  formatScoreVN,
  toApiDate,
} from '../../utils/format';
import { formatSchedule } from '../../utils/lichHoc';
import { LoadError } from '../BangRong';
import { BuoiHocCuaLop } from './BuoiHocCuaLop';
import { ChuyenLopModal, type TransferTarget } from '../phanLop/ChuyenLopModal';

const { Text } = Typography;

const ROLE_LABEL: Record<ApiNhiemVu, string> = {
  GiaoVienChinh: 'Giáo viên chính',
  GiaoVienDayThay: 'Giáo viên dạy thay',
  QuanSinh: 'Quản sinh',
};

interface LopHocDetailModalProps {
  classId: string | null;
  campusId: string;
  session: UserSession | null;
  canManage: boolean; // Quản lý cơ sở. Giáo viên, quản sinh chỉ xem và xác nhận đạt.
  onCancel: () => void;
  onChanged: () => void;
}

/** Người đang đăng nhập có đang được phân công lớp này vào hôm nay không */
function checkInCharge(cls: ClassDetail, session: UserSession): boolean {
  const today = toApiDate();
  return cls.assignments.some(
    (a) =>
      String(a.nhanSuId) === session.userId &&
      toApiDate(a.tuNgay) <= today &&
      (!a.denNgay || toApiDate(a.denNgay) >= today),
  );
}

/** Modal xem chi tiết lớp học, danh sách học sinh và phân công nhân sự (UC5) */
export const LopHocDetailModal: React.FC<LopHocDetailModalProps> = ({
  classId,
  campusId,
  session,
  canManage,
  onCancel,
  onChanged,
}) => {
  const [form] = Form.useForm();
  const [loadedDetail, setDetail] = useState<ClassDetail | null>(null);
  const [students, setStudents] = useState<ClassStudentItem[]>([]);
  const [staffOptions, setStaffOptions] = useState<ApiNhanSuDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [reloadCount, setReloadCount] = useState(0); // Tăng lên 1 để tải lại
  const [transferTarget, setTransferTarget] = useState<TransferTarget | null>(null);
  const [endDate, setEndDate] = useState<dayjs.Dayjs>(dayjs());

  const detail = loadedDetail?.id === classId ? loadedDetail : null;
  const canAssignStaff = canManage && detail?.status === 'Đang mở';
  const isInCharge = detail !== null && session !== null && checkInCharge(detail, session);

  const selectedRole =
    (Form.useWatch('nhiemVu', form) as ApiNhiemVu | undefined) ?? 'GiaoVienChinh';

  useEffect(() => {
    if (!classId) return;
    let active = true;
    void Promise.all([fetchClassDetail(classId), fetchClassStudents(classId)])
      .then(([cls, stuList]) => {
        if (!active) return;
        setDetail(cls);
        setStudents(stuList);
        setLoadError(null);
      })
      .catch((err: unknown) => {
        if (active) setLoadError(getErrorText(err));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [classId, reloadCount]);

  useEffect(() => {
    if (!classId || !canManage) return;
    let active = true;
    fetchDanhMucNhanSu(toNumericCampusId(campusId), selectedRole)
      .then((list) => {
        if (!active) return;
        setStaffOptions(list);
        form.setFieldValue('nhanSuId', undefined);
      })
      .catch(showApiError);
    return () => {
      active = false;
    };
  }, [classId, canManage, campusId, selectedRole, form]);

  const reloadDetail = () => {
    setLoading(true);
    setReloadCount((n) => n + 1);
  };

  const handleClose = () => {
    setDetail(null);
    setStudents([]);
    setLoadError(null);
    form.resetFields();
    onCancel();
  };

  const handleAssign = async () => {
    if (!detail) return;
    let values;
    try {
      values = await form.validateFields();
    } catch {
      return;
    }
    setSaving(true);
    try {
      const msg = await assignClassStaff(detail.id, {
        nhanSuId: Number(values.nhanSuId),
        nhiemVu: values.nhiemVu as ApiNhiemVu,
        tuNgay: formatDateVN(values.tuNgay ?? dayjs()),
        denNgay: values.denNgay ? formatDateVN(values.denNgay) : null,
      });
      message.success(msg);
      form.setFieldsValue({ nhanSuId: undefined, denNgay: undefined });
      reloadDetail();
      onChanged();
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setSaving(false);
    }
  };

  const handleEndAssignment = async (phanCongId: number) => {
    if (!detail) return;
    setSaving(true);
    try {
      const msg = await endClassAssignment(detail.id, phanCongId, formatDateVN(endDate));
      message.success(msg);
      reloadDetail();
      onChanged();
    } catch (err) {
      showApiError(err);
    } finally {
      setSaving(false);
    }
  };

  const handleConfirmPass = async (student: ClassStudentItem) => {
    if (!detail || !session) return;
    try {
      message.success(await confirmCatchUpPass(detail.id, student));
      reloadDetail();
    } catch (err) {
      showApiError(err);
    }
  };

  const openTransfer = (student: ClassStudentItem) => {
    if (!detail) return;
    setTransferTarget({
      studentLabel: `${student.maHs} — ${student.hoTen}`,
      xepLopId: student.xepLopId,
      isCatchUp: false,
      currentClassId: detail.id,
      currentClassName: detail.classCode,
      currentClassType: detail.classType,
      currentStartDate: student.ngayBatDau,
      campusId,
      grade: detail.grade,
      monHocId: detail.subjectId,
    });
  };

  const renderStudentAction = (student: ClassStudentItem) => {
    if (student.loai === 'Học chính') {
      return canManage ? (
        <Button size="small" onClick={() => openTransfer(student)}>
          Chuyển lớp
        </Button>
      ) : null;
    }
    if (student.daXacNhanDat) return <Tag color="green">Đã xác nhận đạt</Tag>;
    if (!isInCharge) return <Text type="secondary">Chưa xác nhận đạt</Text>;
    return (
      <Popconfirm
        title={`Xác nhận ${student.hoTen} học đuổi đạt?`}
        description="Quản lý cơ sở sẽ xếp học sinh vào lớp chính sau."
        okText="Xác nhận"
        cancelText="Hủy"
        onConfirm={() => handleConfirmPass(student)}
      >
        <Button size="small" type="primary">
          Xác nhận đạt
        </Button>
      </Popconfirm>
    );
  };

  const studentColumns: ColumnsType<ClassStudentItem> = [
    { title: 'Mã HS', dataIndex: 'maHs', width: 95 },
    {
      title: 'Họ tên',
      dataIndex: 'hoTen',
      width: 155,
      render: (name: string, student) => (
        <Space size={4} wrap>
          {name}
          {(student.trangThai === 'Tạm nghỉ' || student.trangThai === 'Đình chỉ') && (
            <Tag color="orange">{student.trangThai}</Tag>
          )}
        </Space>
      ),
    },
    { title: 'Trường', dataIndex: 'truong', width: 140 },
    {
      title: 'Hình thức',
      dataIndex: 'loai',
      width: 100,
      render: (loai: ClassStudentItem['loai']) => (
        <Tag color={loai === 'Học đuổi' ? 'orange' : 'blue'}>{loai}</Tag>
      ),
    },
    { title: 'Từ ngày', dataIndex: 'ngayBatDau', width: 105 },
    {
      title: '',
      key: 'action',
      width: 140,
      render: (_, student) => renderStudentAction(student),
    },
  ];

  return (
    <Modal
      title={detail ? `Chi tiết lớp ${detail.classCode} — ${detail.className}` : 'Chi tiết lớp học'}
      open={Boolean(classId)}
      onCancel={handleClose}
      footer={
        <Button onClick={handleClose} type="primary">
          Đóng
        </Button>
      }
      width={820}
    >
      {!detail && loadError && <LoadError error={loadError} onRetry={reloadDetail} />}
      <Spin spinning={loading || (!detail && !loadError && Boolean(classId))}>
        {detail && (
          <Space orientation="vertical" size={14} style={{ width: '100%' }}>
            <Descriptions size="small" bordered column={{ xs: 1, sm: 2 }}>
              <Descriptions.Item label="Môn / Khối">
                {detail.subject} · Khối {detail.grade}
              </Descriptions.Item>
              <Descriptions.Item label="Hình thức / Sĩ số">
                {detail.classType} ({detail.currentSize}/{detail.maxSize})
              </Descriptions.Item>
              <Descriptions.Item label="Ngày khai giảng">{detail.startDate}</Descriptions.Item>
              <Descriptions.Item label="Năm học">{detail.academicYear || '—'}</Descriptions.Item>
              <Descriptions.Item label="Điểm chuẩn / Qua KSCL">
                {formatScoreVN(detail.benchmarkBkt)} / {formatScoreVN(detail.benchmarkKscl)}
              </Descriptions.Item>
              <Descriptions.Item label="Đơn giá riêng">
                {detail.unitPrice ? formatCurrencyVND(detail.unitPrice) : 'Theo bảng giá chung'}
              </Descriptions.Item>
              <Descriptions.Item label="Điểm đầu vào">
                {formatEntranceRange(detail.entranceFrom, detail.entranceTo) || 'Không đặt'}
              </Descriptions.Item>
              <Descriptions.Item label="Lịch học">
                {formatSchedule(detail.schedules)}
              </Descriptions.Item>
            </Descriptions>

            <div>
              <Text strong style={{ display: 'block', marginBottom: 6 }}>
                Phân công nhân sự:
              </Text>
              <Space orientation="vertical" size={6} style={{ width: '100%', marginBottom: 10 }}>
                {(detail.assignments ?? []).length === 0 ? (
                  <Text type="secondary">Chưa có phân công nhân sự.</Text>
                ) : (
                  (detail.assignments ?? []).map((a) => (
                    <Space key={`${a.id}-${a.nhiemVu}`} wrap>
                      <Tag color={a.nhiemVu === 'GiaoVienDayThay' ? 'orange' : 'geekblue'}>
                        {ROLE_LABEL[a.nhiemVu]}
                      </Tag>
                      <Text strong>{a.hoTen}</Text>
                      <Text type="secondary" style={{ fontSize: 12 }}>
                        Từ {a.tuNgay}
                        {a.denNgay ? ` đến ${a.denNgay}` : ''}
                      </Text>
                      {!a.denNgay && canAssignStaff && (
                        <Popconfirm
                          title={`Kết thúc phân công ${a.hoTen}?`}
                          description={
                            <DatePicker
                              size="small"
                              format="DD/MM/YYYY"
                              value={endDate}
                              onChange={(d) => setEndDate(d ?? dayjs())}
                            />
                          }
                          okText="Xác nhận"
                          cancelText="Hủy"
                          onConfirm={() => void handleEndAssignment(a.id)}
                        >
                          <Button size="small" danger type="link">
                            Kết thúc
                          </Button>
                        </Popconfirm>
                      )}
                    </Space>
                  ))
                )}
              </Space>

              {canAssignStaff && (
                <Form
                  form={form}
                  layout="vertical"
                  initialValues={{ nhiemVu: 'GiaoVienChinh', tuNgay: dayjs() }}
                >
                  <Row gutter={8} align="bottom">
                    <Col xs={12} sm={6}>
                      <Form.Item label="Nhiệm vụ" name="nhiemVu" rules={[{ required: true }]}>
                        <Select
                          options={[
                            { value: 'GiaoVienChinh', label: 'Giáo viên chính' },
                            { value: 'GiaoVienDayThay', label: 'GV dạy thay' },
                            { value: 'QuanSinh', label: 'Quản sinh' },
                          ]}
                        />
                      </Form.Item>
                    </Col>
                    <Col xs={12} sm={6}>
                      <Form.Item
                        label="Nhân sự"
                        name="nhanSuId"
                        rules={[{ required: true, message: 'Chọn nhân sự' }]}
                      >
                        <Select
                          showSearch
                          optionFilterProp="label"
                          placeholder="Chọn nhân sự..."
                          options={staffOptions.map((s) => ({
                            value: s.id,
                            label: s.hoTen ?? `NS ${s.id}`,
                          }))}
                        />
                      </Form.Item>
                    </Col>
                    <Col xs={12} sm={5}>
                      <Form.Item
                        label="Từ ngày"
                        name="tuNgay"
                        rules={[{ required: true, message: 'Chọn ngày' }]}
                      >
                        <DatePicker format="DD/MM/YYYY" style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    {selectedRole === 'GiaoVienDayThay' && (
                      <Col xs={12} sm={4}>
                        <Form.Item
                          label="Đến ngày"
                          name="denNgay"
                          rules={[{ required: true, message: 'Chọn đến ngày' }]}
                        >
                          <DatePicker format="DD/MM/YYYY" style={{ width: '100%' }} />
                        </Form.Item>
                      </Col>
                    )}
                    <Col xs={24} sm={selectedRole === 'GiaoVienDayThay' ? 3 : 7}>
                      <Form.Item>
                        <Button
                          type="primary"
                          icon={<PlusOutlined />}
                          loading={saving}
                          onClick={() => void handleAssign()}
                          block
                        >
                          Phân công
                        </Button>
                      </Form.Item>
                    </Col>
                  </Row>
                </Form>
              )}
            </div>

            <Tabs
              items={[
                {
                  key: 'hoc-sinh',
                  label: `Học sinh (${students.length})`,
                  children: (
                    <Table
                      rowKey="xepLopId"
                      size="small"
                      dataSource={students}
                      columns={studentColumns}
                      pagination={false}
                      scroll={{ x: 720 }}
                      locale={{ emptyText: 'Chưa có học sinh nào trong lớp.' }}
                    />
                  ),
                },
                {
                  key: 'buoi-hoc',
                  label: 'Buổi học',
                  children: (
                    <BuoiHocCuaLop
                      lopHocId={Number(detail.id)}
                      duocXepLich={detail.status === 'Đang mở' && (canManage || isInCharge)}
                      duocDiemDanh={isInCharge}
                    />
                  ),
                },
              ]}
            />
          </Space>
        )}
      </Spin>

      {transferTarget && (
        <ChuyenLopModal
          target={transferTarget}
          onCancel={() => setTransferTarget(null)}
          onDone={() => {
            setTransferTarget(null);
            reloadDetail();
            onChanged();
          }}
        />
      )}
    </Modal>
  );
};
