import React, { useEffect, useState } from 'react';
import { Button, Card, Col, Grid, Input, Row, Select, Space, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { EyeOutlined, PlusOutlined, SearchOutlined } from '@ant-design/icons';
import { fetchDanhMucCoSo, fetchDanhMucMonHoc } from '../api/danhMucApi';
import { fetchStudentProfilesPage } from '../api/hoSoHocSinhApi';
import { getErrorText, showApiError } from '../api/client';
import { BangRong } from '../components/BangRong';
import { HoSoFormModal, StudentDetailStatusModal } from '../components/hoSo/HoSoModals';
import { useSearchParams } from 'react-router';
import { useAuth } from '../context/useAuth';
import type { ApiCoSo, ApiMonHoc } from '../types/api';
import type { GradeLevel, StudentProfile, StudentRow, StudentStatus } from '../types';

const { Title, Text } = Typography;
const { useBreakpoint } = Grid;

const STATUS_COLOR: Record<StudentStatus, string> = {
  'Chờ xếp lớp': 'blue',
  'Đang học': 'green',
  'Tạm nghỉ': 'orange',
  'Đình chỉ': 'volcano',
  'Nghỉ hẳn': 'red',
  'Chuyển cơ sở': 'purple',
};

/** Em đã nghỉ hẳn thì không nhắc chuyện chưa đặt cọc */
function noDepositTag(student: StudentRow): React.ReactNode {
  return student.status === 'Nghỉ hẳn' ? (
    <Text type="secondary">—</Text>
  ) : (
    <Tag color="gold">Chưa đặt cọc</Tag>
  );
}

/** Màn hình Hồ sơ học sinh (UC3) */
export const HoSoHocSinhPage: React.FC = () => {
  const { session, currentCampus } = useAuth();
  const screens = useBreakpoint();
  const isMobile = !screens.md;

  const [keyword, setKeyword] = useState('');
  const [debouncedKeyword, setDebouncedKeyword] = useState('');
  const [grade, setGrade] = useState<GradeLevel | 'ALL'>('ALL');
  const [status, setStatus] = useState<StudentStatus | 'ALL'>('ALL');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [total, setTotal] = useState(0);
  const [students, setStudents] = useState<StudentRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [reloadCount, setReloadCount] = useState(0); // Tăng lên 1 để tải lại danh sách
  const [catalogTry, setCatalogTry] = useState(0);

  const [subjectCatalog, setSubjectCatalog] = useState<ApiMonHoc[]>([]);
  const [campusCatalog, setCampusCatalog] = useState<ApiCoSo[]>([]);

  const [formOpen, setFormOpen] = useState(false);
  const [editingStudent, setEditingStudent] = useState<StudentProfile | null>(null);
  // Mở sẵn hồ sơ khi đi từ cảnh báo thiếu thông tin, ví dụ /ho-so-hoc-sinh?hocSinh=12
  const [searchParams] = useSearchParams();
  const [activeStudentId, setActiveStudentId] = useState(searchParams.get('hocSinh'));

  const campusId = session?.currentCampusId ?? '1';

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedKeyword(keyword);
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [keyword]);

  useEffect(() => {
    let active = true;
    void Promise.all([fetchDanhMucMonHoc(), fetchDanhMucCoSo()])
      .then(([subjects, campuses]) => {
        if (!active) return;
        setSubjectCatalog(subjects);
        setCampusCatalog(campuses);
      })
      .catch(showApiError);
    return () => {
      active = false;
    };
  }, [catalogTry]);

  const loadProfiles = () => {
    setLoading(true);
    setReloadCount((n) => n + 1);
  };

  const retryAll = () => {
    setCatalogTry((n) => n + 1);
    loadProfiles();
  };

  useEffect(() => {
    let active = true;
    void fetchStudentProfilesPage({
      campusId,
      keyword: debouncedKeyword,
      grade,
      status,
      page,
      pageSize,
    })
      .then((res) => {
        if (!active) return;
        setStudents(res.items);
        setTotal(res.total);
        setLoadError(null);
      })
      .catch((err: unknown) => {
        if (!active) return;
        setStudents([]);
        setTotal(0);
        setLoadError(getErrorText(err));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [campusId, debouncedKeyword, grade, status, page, pageSize, reloadCount]);

  const baseColumns: ColumnsType<StudentRow> = [
    {
      title: 'Học sinh',
      key: 'student',
      width: 210,
      render: (_, r) => (
        <Space orientation="vertical" size={0}>
          <span>
            <Text strong>{r.studentCode}</Text> — {r.fullName}
          </span>
          <Text type="secondary" style={{ fontSize: 12 }}>
            Khối {r.grade} · {r.schoolName || 'Chưa cập nhật trường'}
          </Text>
        </Space>
      ),
    },
    {
      title: 'Môn đăng ký',
      key: 'subjects',
      width: 180,
      render: (_, r) =>
        r.registeredSubjects.length > 0 ? (
          <Space wrap size={4}>
            {r.registeredSubjects.map((s) => (
              <Tag key={s}>{s}</Tag>
            ))}
          </Space>
        ) : (
          <Text type="secondary">—</Text>
        ),
    },
    {
      title: 'Tiền đặt cọc',
      key: 'money',
      width: 165,
      render: (_, r) => (r.hasDeposit ? <Tag color="green">Đã đặt cọc</Tag> : noDepositTag(r)),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'status',
      width: 135,
      render: (st: StudentStatus) => <Tag color={STATUS_COLOR[st]}>{st}</Tag>,
    },
    {
      title: 'Thao tác',
      key: 'action',
      width: 135,
      render: (_, r) => (
        <Button size="small" icon={<EyeOutlined />} onClick={() => setActiveStudentId(r.id)}>
          Mở hồ sơ
        </Button>
      ),
    },
  ];

  const statusFilterOptions: { value: StudentStatus | 'ALL'; label: string }[] = [
    { value: 'ALL', label: 'Tất cả trạng thái' },
    ...(Object.keys(STATUS_COLOR) as StudentStatus[]).map((s) => ({ value: s, label: s })),
  ];

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Row justify="space-between" align="middle" gutter={[12, 12]}>
          <Col xs={24} md={16}>
            <Title level={4} style={{ margin: 0 }}>
              Hồ sơ học sinh
            </Title>
            <Text type="secondary">
              {currentCampus?.name ?? campusId} — Quản lý thông tin học sinh, phụ huynh, tiền đặt
              cọc và lịch sử trạng thái.
            </Text>
          </Col>
          <Col xs={24} md={8} style={{ textAlign: isMobile ? 'left' : 'right' }}>
            <Button
              type="primary"
              icon={<PlusOutlined />}
              onClick={() => {
                setEditingStudent(null);
                setFormOpen(true);
              }}
            >
              Thêm hồ sơ
            </Button>
          </Col>
        </Row>
      </Card>

      <Card size="small">
        <Row gutter={[10, 10]} style={{ marginBottom: 12 }}>
          <Col xs={24} sm={10} md={10}>
            <Input
              allowClear
              prefix={<SearchOutlined />}
              placeholder="Tìm theo mã HS, họ tên hoặc SĐT phụ huynh..."
              value={keyword}
              onChange={(e) => {
                setLoading(true);
                setKeyword(e.target.value);
              }}
            />
          </Col>
          <Col xs={12} sm={7} md={6}>
            <Select
              style={{ width: '100%' }}
              value={grade}
              onChange={(v) => {
                setLoading(true);
                setPage(1);
                setGrade(v);
              }}
              options={[
                { value: 'ALL', label: 'Tất cả khối' },
                ...[6, 7, 8, 9].map((g) => ({ value: g as GradeLevel, label: `Khối ${g}` })),
              ]}
            />
          </Col>
          <Col xs={12} sm={7} md={8}>
            <Select
              style={{ width: '100%' }}
              value={status}
              onChange={(v) => {
                setLoading(true);
                setPage(1);
                setStatus(v);
              }}
              options={statusFilterOptions}
            />
          </Col>
        </Row>

        <Table
          rowKey="id"
          loading={loading}
          dataSource={students}
          columns={baseColumns}
          pagination={{
            current: page,
            pageSize,
            total,
            showSizeChanger: true,
            pageSizeOptions: [10, 20, 50],
            showTotal: (t) => `Tổng ${t} học sinh`,
            onChange: (nextPage, nextSize) => {
              setLoading(true);
              setPage(nextPage);
              setPageSize(nextSize);
            },
          }}
          scroll={{ x: 760 }}
          locale={{
            emptyText: (
              <BangRong
                loading={loading}
                error={loadError}
                text="Không tìm thấy hồ sơ học sinh phù hợp."
                onRetry={retryAll}
              />
            ),
          }}
        />
      </Card>

      <HoSoFormModal
        open={formOpen}
        campusId={campusId}
        subjectCatalog={subjectCatalog}
        editingStudent={editingStudent}
        onCancel={() => {
          setFormOpen(false);
          setEditingStudent(null);
        }}
        onSaved={() => {
          setFormOpen(false);
          setEditingStudent(null);
          loadProfiles();
        }}
      />

      <StudentDetailStatusModal
        studentId={activeStudentId}
        subjectCatalog={subjectCatalog}
        campusCatalog={campusCatalog}
        onCancel={() => setActiveStudentId(null)}
        onUpdated={() => {
          setActiveStudentId(null);
          loadProfiles();
        }}
        onChanged={loadProfiles}
        onOpenEdit={(student) => {
          setActiveStudentId(null);
          setEditingStudent(student);
          setFormOpen(true);
        }}
      />
    </Space>
  );
};
