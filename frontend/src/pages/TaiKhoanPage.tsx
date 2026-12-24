import React, { useEffect, useState } from 'react';
import {
  Alert,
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
  CopyOutlined,
  EditOutlined,
  KeyOutlined,
  LockOutlined,
  PlusOutlined,
  SearchOutlined,
  UnlockOutlined,
} from '@ant-design/icons';
import { getErrorText, showApiError } from '../api/client';
import { fetchDanhMucCoSo, fetchDanhMucVaiTro } from '../api/danhMucApi';
import {
  fetchStaffAccountsPage,
  resetStaffPassword,
  toggleLockStaffAccount,
} from '../api/taiKhoanApi';
import { BangRong } from '../components/BangRong';
import { TaiKhoanModal } from '../components/taiKhoan/TaiKhoanModal';
import { getRoleInfo } from '../config/navigation';
import { useAuth } from '../context/useAuth';
import type { ApiCoSo, ApiVaiTro } from '../types/api';
import type { StaffAccount } from '../types';

const { Title, Text } = Typography;
const { useBreakpoint } = Grid;

/** Màn hình Quản lý tài khoản nhân sự (UC2) */
export const TaiKhoanPage: React.FC = () => {
  const { session } = useAuth();
  const screens = useBreakpoint();
  const isMobile = !screens.md;

  const [accounts, setAccounts] = useState<StaffAccount[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [campusFilter, setCampusFilter] = useState<string | undefined>(undefined);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [reloadCount, setReloadCount] = useState(0); // Tăng lên 1 để tải lại danh sách
  const [catalogTry, setCatalogTry] = useState(0);

  const [roleCatalog, setRoleCatalog] = useState<ApiVaiTro[]>([]);
  const [campusCatalog, setCampusCatalog] = useState<ApiCoSo[]>([]);

  const [modalOpen, setModalOpen] = useState(false);
  const [editingAccount, setEditingAccount] = useState<StaffAccount | null>(null);
  const [tempPasswordBanner, setTempPasswordBanner] = useState<{
    username: string;
    tempPassword: string;
  } | null>(null);

  // Chờ 300ms sau khi ngừng gõ mới gọi tìm kiếm
  useEffect(() => {
    const timer = window.setTimeout(() => {
      setPage(1);
      setDebouncedSearch(searchInput);
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    Promise.all([fetchDanhMucVaiTro(), fetchDanhMucCoSo()])
      .then(([roles, coSoList]) => {
        setRoleCatalog(roles);
        setCampusCatalog(coSoList);
      })
      .catch(showApiError);
  }, [catalogTry]);

  const loadAccounts = () => {
    setLoading(true);
    setReloadCount((n) => n + 1);
  };

  const retryAll = () => {
    setCatalogTry((n) => n + 1);
    loadAccounts();
  };

  useEffect(() => {
    let active = true;
    void fetchStaffAccountsPage({
      tuKhoa: debouncedSearch,
      coSoId: campusFilter,
      trang: page,
      soDong: pageSize,
    })
      .then((res) => {
        if (!active) return;
        setAccounts(res.items);
        setTotal(res.total);
        setLoadError(null);
      })
      .catch((err: unknown) => {
        if (!active) return;
        setAccounts([]);
        setTotal(0);
        setLoadError(getErrorText(err));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [debouncedSearch, campusFilter, page, pageSize, reloadCount]);

  const handleToggleLock = async (acc: StaffAccount) => {
    try {
      const res = await toggleLockStaffAccount(acc.id, session?.userId, acc.status);
      if (!res.ok) {
        message.error(res.message ?? 'Không thể thực hiện thao tác.');
        return;
      }
      message.success(
        res.newStatus === 'Đã khóa'
          ? `Đã khóa tài khoản ${acc.username}.`
          : `Đã mở khóa tài khoản ${acc.username}.`,
      );
      loadAccounts();
    } catch (err) {
      showApiError(err);
    }
  };

  const handleResetPassword = async (acc: StaffAccount) => {
    try {
      const res = await resetStaffPassword(acc.id);
      setTempPasswordBanner(res);
      message.success(`Đã cấp mật khẩu tạm mới cho ${res.username}.`);
    } catch (err) {
      showApiError(err);
    }
  };

  const handleCopyPassword = async (pwd: string) => {
    try {
      await navigator.clipboard.writeText(pwd);
      message.success('Đã sao chép mật khẩu tạm.');
    } catch {
      message.info(`Mật khẩu tạm: ${pwd}`);
    }
  };

  const columns: ColumnsType<StaffAccount> = [
    {
      title: 'Nhân sự',
      key: 'staff',
      width: 190,
      render: (_, r) => (
        <Space orientation="vertical" size={0}>
          <Text strong>{r.fullName}</Text>
          <Text type="secondary" style={{ fontSize: 12 }}>
            {r.username}
            {r.phone ? ` · ${r.phone}` : ''}
          </Text>
        </Space>
      ),
    },
    {
      title: 'Vai trò theo cơ sở',
      key: 'campusRoles',
      width: 260,
      render: (_, r) => (
        <Space wrap size={4}>
          {(r.campusRoles ?? []).map((cr, idx) => (
            <Tag color="blue" key={`${cr.role}-${cr.campusId ?? 'all'}-${idx}`}>
              {getRoleInfo(cr.role).label}
              {cr.campusName
                ? ` (${cr.campusName})`
                : cr.campusId
                  ? ` (${cr.campusId})`
                  : ' (Toàn trung tâm)'}
            </Tag>
          ))}
        </Space>
      ),
    },
    {
      title: 'Trạng thái',
      dataIndex: 'status',
      width: 110,
      render: (st: StaffAccount['status']) => (
        <Tag color={st === 'Hoạt động' ? 'green' : 'red'}>{st}</Tag>
      ),
    },
    {
      title: 'Thao tác',
      key: 'action',
      width: 255,
      render: (_, r) => (
        <Space wrap size={6}>
          <Button
            size="small"
            icon={<EditOutlined />}
            onClick={() => {
              setEditingAccount(r);
              setModalOpen(true);
            }}
          >
            Sửa
          </Button>
          <Popconfirm
            title={`Đặt lại mật khẩu cho ${r.username}?`}
            onConfirm={() => void handleResetPassword(r)}
            okText="Đặt lại"
            cancelText="Hủy"
          >
            <Button size="small" icon={<KeyOutlined />}>
              Đặt lại MK
            </Button>
          </Popconfirm>
          <Button
            size="small"
            danger={r.status === 'Hoạt động'}
            disabled={r.id === session?.userId}
            title={
              r.id === session?.userId ? 'Không thể tự khóa tài khoản đang đăng nhập' : undefined
            }
            icon={r.status === 'Hoạt động' ? <LockOutlined /> : <UnlockOutlined />}
            onClick={() => void handleToggleLock(r)}
          >
            {r.status === 'Hoạt động' ? 'Khóa' : 'Mở khóa'}
          </Button>
        </Space>
      ),
    },
  ];

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Row justify="space-between" align="middle" gutter={[12, 12]}>
          <Col xs={24} md={16}>
            <Title level={4} style={{ margin: 0 }}>
              Quản lý tài khoản nhân sự
            </Title>
            <Text type="secondary">
              Cấp, sửa, khóa tài khoản; mỗi vai trò được gán gắn với cơ sở tương ứng.
            </Text>
          </Col>
          <Col xs={24} md={8} style={{ textAlign: isMobile ? 'left' : 'right' }}>
            <Button
              type="primary"
              icon={<PlusOutlined />}
              onClick={() => {
                setEditingAccount(null);
                setModalOpen(true);
              }}
            >
              Thêm tài khoản
            </Button>
          </Col>
        </Row>
      </Card>

      {tempPasswordBanner && (
        <Alert
          type="success"
          showIcon
          closable
          onClose={() => setTempPasswordBanner(null)}
          title={`Mật khẩu tạm (chỉ hiện một lần) cho tài khoản ${tempPasswordBanner.username}`}
          description={
            <Space wrap>
              <Tag color="green" style={{ fontSize: 14, padding: '2px 8px' }}>
                {tempPasswordBanner.tempPassword}
              </Tag>
              <Button
                size="small"
                icon={<CopyOutlined />}
                onClick={() => void handleCopyPassword(tempPasswordBanner.tempPassword)}
              >
                Chép mật khẩu
              </Button>
            </Space>
          }
        />
      )}

      <Card size="small">
        <Row gutter={[10, 10]} style={{ marginBottom: 12 }}>
          <Col xs={24} sm={12} md={10}>
            <Input
              allowClear
              prefix={<SearchOutlined />}
              placeholder="Tìm theo họ tên, tên đăng nhập, SĐT..."
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
            />
          </Col>
          <Col xs={24} sm={12} md={8}>
            <Select
              allowClear
              style={{ width: '100%' }}
              placeholder="Lọc theo cơ sở..."
              value={campusFilter}
              onChange={(val) => {
                setLoading(true);
                setPage(1);
                setCampusFilter(val);
              }}
              options={campusCatalog.map((c) => ({
                value: String(c.id),
                label: c.tenCoSo ?? c.maCoSo ?? `Cơ sở ${c.id}`,
              }))}
            />
          </Col>
        </Row>

        <Table
          rowKey="id"
          loading={loading}
          dataSource={accounts}
          columns={columns}
          scroll={{ x: 860 }}
          pagination={{
            current: page,
            pageSize,
            total,
            showSizeChanger: true,
            onChange: (nextPage, nextSize) => {
              setLoading(true);
              setPage(nextPage);
              setPageSize(nextSize);
            },
          }}
          locale={{
            emptyText: (
              <BangRong
                loading={loading}
                error={loadError}
                text="Không có tài khoản nào."
                onRetry={retryAll}
              />
            ),
          }}
        />
      </Card>

      <TaiKhoanModal
        open={modalOpen}
        editingAccount={editingAccount}
        roleCatalog={roleCatalog}
        campusCatalog={campusCatalog}
        onCancel={() => setModalOpen(false)}
        onSaved={(tempPwdInfo) => {
          setModalOpen(false);
          if (tempPwdInfo) setTempPasswordBanner(tempPwdInfo);
          loadAccounts();
        }}
      />
    </Space>
  );
};
