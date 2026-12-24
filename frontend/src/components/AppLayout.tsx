import React, { useMemo, useState } from 'react';
import {
  Button,
  Drawer,
  Grid,
  Layout,
  Menu,
  Select,
  Space,
  Tag,
  Typography,
  type MenuProps,
} from 'antd';
import {
  BankOutlined,
  CalendarOutlined,
  LogoutOutlined,
  MenuOutlined,
  RobotOutlined,
  SolutionOutlined,
  TeamOutlined,
  UserOutlined,
} from '@ant-design/icons';
import { Outlet, useLocation, useNavigate } from 'react-router';
import { NAV_ITEMS, getRoleInfo } from '../config/navigation';
import { useAuth } from '../context/useAuth';

const { Header, Sider, Content } = Layout;
const { Text } = Typography;
const { useBreakpoint } = Grid;

const GROUP_ICONS: Record<string, React.ReactNode> = {
  'Hệ thống': <UserOutlined />,
  'Tuyển sinh': <TeamOutlined />,
  'Lớp học': <BankOutlined />,
  'Sổ học tập': <SolutionOutlined />,
  'Học phí': <BankOutlined />,
  'Chấm công & Lương': <CalendarOutlined />,
  'Rà soát & Báo cáo': <RobotOutlined />,
};

/**
 * Khung giao diện chung:
 * - Menu trái là hợp quyền của tất cả vai trò trong phiên đăng nhập
 * - Thanh trên hiển thị cơ sở đang chọn và đầy đủ các vai trò của tài khoản
 */
export const AppLayout: React.FC = () => {
  const { session, campuses, currentCampus, switchCampus, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const screens = useBreakpoint();
  const isMobile = !screens.md;
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  // Hợp quyền menu theo danh sách vai trò
  const menuItems: MenuProps['items'] = useMemo(() => {
    if (!session) return [];
    const allowedItems = NAV_ITEMS.filter((item) =>
      item.allowedRoles.some((r) => session.roles.includes(r)),
    );

    const groupsOrder = Array.from(new Set(allowedItems.map((item) => item.group)));

    return groupsOrder.map((groupName) => {
      const children = allowedItems.filter((item) => item.group === groupName);
      return {
        key: `group-${groupName}`,
        icon: GROUP_ICONS[groupName],
        label: groupName,
        children: children.map((item) => ({
          key: item.path,
          label: item.label,
        })),
      };
    });
  }, [session]);

  const defaultOpenKeys = useMemo(() => {
    if (!session) return [];
    const allowedItems = NAV_ITEMS.filter((item) =>
      item.allowedRoles.some((r) => session.roles.includes(r)),
    );
    return Array.from(new Set(allowedItems.map((item) => `group-${item.group}`)));
  }, [session]);

  const assignedCampuses = useMemo(() => {
    if (!session) return [];
    return campuses.filter((c) => session.assignedCampusIds.includes(c.id));
  }, [campuses, session]);

  if (!session) {
    return null;
  }

  const handleMenuClick: MenuProps['onClick'] = ({ key }) => {
    navigate(key);
    setMobileMenuOpen(false);
  };

  const handleLogout = () => {
    logout();
    navigate('/dang-nhap', { replace: true });
  };

  const menuElement = (
    <Menu
      mode="inline"
      selectedKeys={[location.pathname]}
      defaultOpenKeys={defaultOpenKeys}
      items={menuItems}
      onClick={handleMenuClick}
      style={{ borderInlineEnd: 0 }}
    />
  );

  return (
    <Layout style={{ minHeight: '100vh' }}>
      {!isMobile && (
        <Sider
          width={245}
          theme="light"
          style={{
            borderRight: '1px solid #f0f0f0',
            overflowY: 'auto',
            height: '100vh',
            position: 'sticky',
            top: 0,
          }}
        >
          <div
            style={{
              padding: '14px 16px',
              borderBottom: '1px solid #f0f0f0',
            }}
          >
            <Text strong style={{ fontSize: 15, display: 'block' }}>
              Quản lý dạy thêm
            </Text>
          </div>
          {menuElement}
        </Sider>
      )}

      <Drawer
        title="Menu chức năng"
        placement="left"
        size={260}
        onClose={() => setMobileMenuOpen(false)}
        open={isMobile && mobileMenuOpen}
        styles={{ body: { padding: 0 } }}
      >
        {menuElement}
      </Drawer>

      <Layout>
        <Header
          style={{
            background: '#ffffff',
            borderBottom: '1px solid #f0f0f0',
            padding: isMobile ? '8px 12px' : '8px 20px',
            height: 'auto',
            minHeight: 56,
            lineHeight: 'normal',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            flexWrap: 'wrap',
            gap: 8,
          }}
        >
          <Space size={8} wrap>
            {isMobile && (
              <Button
                icon={<MenuOutlined />}
                onClick={() => setMobileMenuOpen(true)}
                aria-label="Mở menu"
              />
            )}

            <Space size={4} align="center">
              <Text type="secondary" style={{ fontSize: 12 }}>
                Cơ sở:
              </Text>
              {assignedCampuses.length > 1 ? (
                <Select
                  size="small"
                  value={session.currentCampusId}
                  onChange={switchCampus}
                  style={{ minWidth: 112 }}
                  options={assignedCampuses.map((c) => ({
                    value: c.id,
                    label: c.name,
                  }))}
                />
              ) : (
                <Tag color="geekblue" style={{ marginInlineEnd: 0 }}>
                  {currentCampus?.name ?? session.currentCampusId}
                </Tag>
              )}
            </Space>

            <Space size={4} wrap align="center">
              <Text type="secondary" style={{ fontSize: 12 }}>
                Vai trò:
              </Text>
              {session.roles.map((r) => (
                <Tag color="blue" key={r} style={{ marginInlineEnd: 0 }}>
                  {getRoleInfo(r).label}
                </Tag>
              ))}
            </Space>
          </Space>

          <Space size={8}>
            {!isMobile && <Text type="secondary">{session.displayName}</Text>}
            <Button size="small" icon={<LogoutOutlined />} onClick={handleLogout}>
              {isMobile ? 'Đăng xuất' : 'Đăng xuất / Đổi tài khoản'}
            </Button>
          </Space>
        </Header>

        <Content style={{ padding: isMobile ? 10 : 20, background: '#f5f7fa' }}>
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  );
};
