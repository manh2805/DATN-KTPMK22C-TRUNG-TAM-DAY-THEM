import React, { useEffect, useState } from 'react';
import {
  Button,
  Card,
  Col,
  Grid,
  Input,
  message,
  Popconfirm,
  Row,
  Select,
  Space,
  Table,
  Tag,
  Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  EditOutlined,
  EyeOutlined,
  PlusOutlined,
  SearchOutlined,
  StopOutlined,
} from '@ant-design/icons';
import { toNumericCampusId } from '../api/authApi';
import { getErrorText, showApiError } from '../api/client';
import { fetchDanhMucMonHoc } from '../api/danhMucApi';
import { closeClassItem, fetchClassDetail, fetchManageClassesPage } from '../api/lopHocApi';
import { BangRong } from '../components/BangRong';
import { LopHocDetailModal } from '../components/lopHoc/LopHocDetailModal';
import { LopHocModal } from '../components/lopHoc/LopHocModal';
import { DanhMucChuongModal } from '../components/lopHoc/DanhMucChuongModal';
import { TaoBuoiThangModal } from '../components/lopHoc/TaoBuoiThangModal';
import { useAuth } from '../context/useAuth';
import type { ApiMonHoc } from '../types/api';
import type { ClassDetail, ClassRoom, GradeLevel } from '../types';

const { Title, Text } = Typography;
const { useBreakpoint } = Grid;

/** Màn hình Quản lý lớp học và phân công nhân sự (UC5) */
export const LopHocPage: React.FC = () => {
  const { session, currentCampus } = useAuth();
  const screens = useBreakpoint();
  const isMobile = !screens.md;

  const [keyword, setKeyword] = useState('');
  const [debouncedKeyword, setDebouncedKeyword] = useState('');
  const [grade, setGrade] = useState<GradeLevel | 'ALL'>('ALL');
  const [monHocId, setMonHocId] = useState<number | 'ALL'>('ALL');
  const [statusFilter, setStatusFilter] = useState<'Đang mở' | 'Đã đóng' | 'ALL'>('ALL');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [total, setTotal] = useState(0);

  const [classes, setClasses] = useState<ClassRoom[]>([]);
  const [subjectCatalog, setSubjectCatalog] = useState<ApiMonHoc[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [reloadCount, setReloadCount] = useState(0); // Tăng lên 1 để tải lại danh sách
  const [catalogTry, setCatalogTry] = useState(0);
  const [modalOpen, setModalOpen] = useState(false);
  const [editingClass, setEditingClass] = useState<ClassDetail | null>(null);
  const [openTool, setOpenTool] = useState<'buoi-hoc' | 'chuong' | null>(null);
  const [detailClassId, setDetailClassId] = useState<string | null>(null);

  const campusId = session?.currentCampusId ?? '1';
  // Giáo viên, quản sinh chỉ xem lớp được phân công và xác nhận học đuổi đạt
  const canManage = Boolean(session?.roles.includes('QLcs'));

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedKeyword(keyword);
      setPage(1);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [keyword]);

  useEffect(() => {
    let active = true;
    fetchDanhMucMonHoc()
      .then((list) => {
        if (active) setSubjectCatalog(list);
      })
      .catch(showApiError);
    return () => {
      active = false;
    };
  }, [catalogTry]);

  const loadClasses = () => {
    setLoading(true);
    setReloadCount((n) => n + 1);
  };

  const retryAll = () => {
    setCatalogTry((n) => n + 1);
    loadClasses();
  };

  useEffect(() => {
    let active = true;
    void fetchManageClassesPage({
      campusId,
      keyword: debouncedKeyword,
      grade,
      monHocId,
      status: statusFilter,
      page,
      pageSize,
    })
      .then((res) => {
        if (!active) return;
        setClasses(res.items);
        setTotal(res.total);
        setLoadError(null);
      })
      .catch((err: unknown) => {
        if (!active) return;
        setClasses([]);
        setTotal(0);
        setLoadError(getErrorText(err));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [campusId, debouncedKeyword, grade, monHocId, statusFilter, page, pageSize, reloadCount]);

  const handleCloseClass = async (cls: ClassRoom) => {
    try {
      message.success(await closeClassItem(cls.id));
      loadClasses();
    } catch (err) {
      showApiError(err);
    }
  };

  const handleOpenEdit = async (cls: ClassRoom) => {
    try {
      setEditingClass(await fetchClassDetail(cls.id));
      setModalOpen(true);
    } catch (err) {
      showApiError(err);
    }
  };

  const columns: ColumnsType<ClassRoom> = [
    {
      title: 'Lớp học',
      key: 'classInfo',
      width: 185,
      render: (_, c) => (
        <Space orientation="vertical" size={0}>
          <Text strong>{c.classCode}</Text>
          <Text type="secondary" style={{ fontSize: 12 }}>
            {c.className} · {c.subject} · Khối {c.grade}
          </Text>
        </Space>
      ),
    },
    {
      title: 'Hình thức & Sĩ số',
      key: 'capacity',
      width: 160,
      render: (_, c) => (
        <Space orientation="vertical" size={2}>
          <Tag color={c.classType === 'Phân hóa' ? 'purple' : 'default'}>
            {c.classType} ({c.currentSize}/{c.maxSize})
          </Tag>
          {c.academicYear && (
            <Text type="secondary" style={{ fontSize: 11 }}>
              Năm học: {c.academicYear}
            </Text>
          )}
        </Space>
      ),
    },
    {
      title: 'Giáo viên & Quản sinh',
      key: 'staff',
      width: 195,
      render: (_, c) => (
        <Space orientation="vertical" size={0} style={{ fontSize: 12 }}>
          <span>GV: {c.teacherNames.join(', ') || 'Chưa phân công'}</span>
          <span>QS: {c.supervisorNames.join(', ') || 'Chưa phân công'}</span>
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'status',
      width: 105,
      render: (st: ClassRoom['status']) => (
        <Tag color={st === 'Đang mở' ? 'green' : 'default'}>{st}</Tag>
      ),
    },
    {
      title: 'Thao tác',
      key: 'action',
      width: 230,
      render: (_, c) => (
        <Space size={6} wrap>
          <Button size="small" icon={<EyeOutlined />} onClick={() => setDetailClassId(c.id)}>
            Chi tiết
          </Button>
          {canManage && c.status === 'Đang mở' && (
            <>
              <Button size="small" icon={<EditOutlined />} onClick={() => void handleOpenEdit(c)}>
                Sửa
              </Button>
              <Popconfirm
                title={`Xác nhận đóng lớp ${c.classCode}?`}
                description="Chỉ đóng được lớp không còn học sinh."
                onConfirm={() => handleCloseClass(c)}
                okText="Đóng lớp"
                cancelText="Hủy"
              >
                <Button size="small" danger icon={<StopOutlined />}>
                  Đóng
                </Button>
              </Popconfirm>
            </>
          )}
        </Space>
      ),
    },
  ];

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Row justify="space-between" align="middle" gutter={[12, 12]}>
          <Col xs={24} md={12}>
            <Title level={4} style={{ margin: 0 }}>
              {canManage ? 'Quản lý lớp học' : 'Lớp học được phân công'}
            </Title>
            <Text type="secondary">
              {currentCampus?.name ?? campusId} —{' '}
              {canManage
                ? 'Mở, sửa, đóng lớp và phân công giáo viên, quản sinh (kiểm tra trùng lịch, trùng phòng).'
                : 'Xem lớp, danh sách học sinh và xác nhận học sinh học đuổi đạt.'}
            </Text>
          </Col>
          <Col xs={24} md={12} style={{ textAlign: isMobile ? 'left' : 'right' }}>
            {canManage && (
              <Space wrap>
                <Button onClick={() => setOpenTool('buoi-hoc')}>Tạo buổi học tháng</Button>
                <Button onClick={() => setOpenTool('chuong')}>Danh mục chương</Button>
                <Button
                  type="primary"
                  icon={<PlusOutlined />}
                  onClick={() => {
                    setEditingClass(null);
                    setModalOpen(true);
                  }}
                >
                  Thêm lớp
                </Button>
              </Space>
            )}
          </Col>
        </Row>
      </Card>

      <Card size="small">
        <Row gutter={[10, 10]} style={{ marginBottom: 12 }}>
          <Col xs={24} sm={12} md={8}>
            <Input
              allowClear
              prefix={<SearchOutlined />}
              placeholder="Tìm theo mã lớp hoặc tên lớp..."
              value={keyword}
              onChange={(e) => {
                setLoading(true);
                setKeyword(e.target.value);
              }}
            />
          </Col>
          <Col xs={8} sm={4} md={5}>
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
          <Col xs={8} sm={4} md={5}>
            <Select
              style={{ width: '100%' }}
              value={monHocId}
              onChange={(v) => {
                setLoading(true);
                setPage(1);
                setMonHocId(v);
              }}
              options={[
                { value: 'ALL', label: 'Tất cả môn' },
                ...subjectCatalog.map((m) => ({ value: m.id, label: m.tenMon })),
              ]}
            />
          </Col>
          <Col xs={8} sm={4} md={6}>
            <Select
              style={{ width: '100%' }}
              value={statusFilter}
              onChange={(v) => {
                setLoading(true);
                setPage(1);
                setStatusFilter(v);
              }}
              options={[
                { value: 'ALL', label: 'Tất cả trạng thái' },
                { value: 'Đang mở', label: 'Đang mở' },
                { value: 'Đã đóng', label: 'Đã đóng' },
              ]}
            />
          </Col>
        </Row>

        <Table
          rowKey="id"
          loading={loading}
          dataSource={classes}
          columns={columns}
          pagination={{
            current: page,
            pageSize,
            total,
            showSizeChanger: true,
            pageSizeOptions: [10, 20, 50],
            showTotal: (t) => `Tổng ${t} lớp học`,
            onChange: (nextPage, nextSize) => {
              setLoading(true);
              setPage(nextPage);
              setPageSize(nextSize);
            },
          }}
          scroll={{ x: 880 }}
          locale={{
            emptyText: (
              <BangRong
                loading={loading}
                error={loadError}
                text="Chưa có lớp học nào phù hợp."
                onRetry={retryAll}
              />
            ),
          }}
        />
      </Card>

      <LopHocModal
        open={modalOpen}
        campusId={campusId}
        editingClass={editingClass}
        subjectCatalog={subjectCatalog}
        onCancel={() => {
          setModalOpen(false);
          setEditingClass(null);
        }}
        onSaved={() => {
          setModalOpen(false);
          setEditingClass(null);
          loadClasses();
        }}
      />

      {openTool === 'buoi-hoc' && (
        <TaoBuoiThangModal
          coSoId={toNumericCampusId(campusId)}
          onCancel={() => setOpenTool(null)}
          onXong={() => setOpenTool(null)}
        />
      )}
      {openTool === 'chuong' && (
        <DanhMucChuongModal monHoc={subjectCatalog} onCancel={() => setOpenTool(null)} />
      )}

      <LopHocDetailModal
        classId={detailClassId}
        campusId={campusId}
        onCancel={() => setDetailClassId(null)}
        session={session}
        canManage={canManage}
        onChanged={loadClasses}
      />
    </Space>
  );
};
