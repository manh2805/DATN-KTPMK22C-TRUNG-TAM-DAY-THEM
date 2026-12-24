import React, { useState } from 'react';
import { Alert, Button, Card, Form, Input, Space, Typography } from 'antd';
import { LockOutlined, LoginOutlined, UserOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router';
import { ApiRequestError, applyServerErrorsToForm, getErrorText } from '../api/client';
import { getDefaultPathForRoles } from '../config/navigation';
import { useAuth } from '../context/useAuth';

const { Title, Text } = Typography;

/** Trang đăng nhập (UC1) */
export const LoginPage: React.FC = () => {
  const { loginWithPassword } = useAuth();
  const navigate = useNavigate();
  const [form] = Form.useForm();
  const [loading, setLoading] = useState(false);
  const [loginError, setLoginError] = useState<string | null>(null);

  const handleApiLogin = async () => {
    setLoginError(null);
    let values;
    try {
      values = await form.validateFields();
    } catch {
      return;
    }

    setLoading(true);
    try {
      const user = await loginWithPassword(
        String(values.tenDangNhap).trim(),
        String(values.matKhau),
      );
      if (user.mustChangePassword) {
        navigate('/doi-mat-khau', { replace: true });
      } else {
        navigate(getDefaultPathForRoles(user.roles), { replace: true });
      }
    } catch (err) {
      if (err instanceof ApiRequestError && err.errors) {
        applyServerErrorsToForm(form, err);
      } else {
        setLoginError(getErrorText(err));
      }
    } finally {
      setLoading(false);
    }
  };

  return (
    <div
      style={{
        minHeight: '100vh',
        background: '#f5f7fa',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        padding: 16,
      }}
    >
      <Card style={{ maxWidth: 440, width: '100%' }} variant="outlined">
        <Space orientation="vertical" size={16} style={{ width: '100%' }}>
          <div>
            <Title level={3} style={{ marginTop: 0, marginBottom: 4 }}>
              Đăng nhập hệ thống
            </Title>
            <Text type="secondary">Hệ thống quản lý trung tâm dạy thêm đa cơ sở</Text>
          </div>

          {loginError && <Alert type="error" showIcon title={loginError} />}

          <Form form={form} layout="vertical" onFinish={() => void handleApiLogin()}>
            <Form.Item
              label="Tên đăng nhập"
              name="tenDangNhap"
              rules={[{ required: true, message: 'Vui lòng nhập tên đăng nhập' }]}
            >
              <Input prefix={<UserOutlined />} placeholder="Nhập tên đăng nhập..." />
            </Form.Item>

            <Form.Item
              label="Mật khẩu"
              name="matKhau"
              rules={[{ required: true, message: 'Vui lòng nhập mật khẩu' }]}
            >
              <Input.Password prefix={<LockOutlined />} placeholder="Nhập mật khẩu..." />
            </Form.Item>

            <Button
              type="primary"
              htmlType="submit"
              size="large"
              block
              icon={<LoginOutlined />}
              loading={loading}
            >
              Đăng nhập
            </Button>
          </Form>
        </Space>
      </Card>
    </div>
  );
};
