import React, { useState } from 'react';
import { Alert, Button, Card, Form, Input, message, Space, Typography } from 'antd';
import { LockOutlined, LogoutOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router';
import { changePassword } from '../api/authApi';
import { applyServerErrorsToForm } from '../api/client';
import { getDefaultPathForRoles } from '../config/navigation';
import { useAuth } from '../context/useAuth';

const { Title, Text } = Typography;

/** Trang đổi mật khẩu bắt buộc khi đăng nhập lần đầu với mật khẩu tạm (UC1) */
export const DoiMatKhauPage: React.FC = () => {
  const { session, completePasswordChange, logout } = useAuth();
  const navigate = useNavigate();
  const [form] = Form.useForm();
  const [saving, setSaving] = useState(false);

  const handleSubmit = async () => {
    let values;
    try {
      values = await form.validateFields();
    } catch {
      return;
    }

    setSaving(true);
    try {
      await changePassword({
        matKhauCu: String(values.matKhauCu),
        matKhauMoi: String(values.matKhauMoi),
      });
      completePasswordChange();
      message.success('Đổi mật khẩu thành công.');
      const target = session ? getDefaultPathForRoles(session.roles) : '/';
      navigate(target, { replace: true });
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setSaving(false);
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
        <Space orientation="vertical" size={14} style={{ width: '100%' }}>
          <div>
            <Title level={4} style={{ marginTop: 0, marginBottom: 4 }}>
              Đổi mật khẩu
            </Title>
            <Text type="secondary">
              Tài khoản: <strong>{session?.displayName}</strong>
            </Text>
          </div>

          {session?.mustChangePassword && (
            <Alert
              type="warning"
              showIcon
              title="Bạn cần đổi mật khẩu tạm trước khi sử dụng hệ thống."
            />
          )}

          <Form form={form} layout="vertical" onFinish={() => void handleSubmit()}>
            <Form.Item
              label="Mật khẩu hiện tại"
              name="matKhauCu"
              rules={[{ required: true, message: 'Vui lòng nhập mật khẩu hiện tại' }]}
            >
              <Input.Password prefix={<LockOutlined />} />
            </Form.Item>

            <Form.Item
              label="Mật khẩu mới (8 đến 50 ký tự)"
              name="matKhauMoi"
              rules={[
                { required: true, message: 'Vui lòng nhập mật khẩu mới' },
                { min: 8, max: 50, message: 'Mật khẩu mới từ 8 đến 50 ký tự' },
              ]}
            >
              <Input.Password prefix={<LockOutlined />} />
            </Form.Item>

            <Form.Item
              label="Nhập lại mật khẩu mới"
              name="xacNhanMatKhau"
              dependencies={['matKhauMoi']}
              rules={[
                { required: true, message: 'Vui lòng nhập lại mật khẩu mới' },
                ({ getFieldValue }) => ({
                  validator(_, value) {
                    if (!value || getFieldValue('matKhauMoi') === value) {
                      return Promise.resolve();
                    }
                    return Promise.reject(new Error('Mật khẩu nhập lại chưa khớp'));
                  },
                }),
              ]}
            >
              <Input.Password prefix={<LockOutlined />} />
            </Form.Item>

            <Space orientation="vertical" size={8} style={{ width: '100%' }}>
              <Button type="primary" htmlType="submit" block loading={saving}>
                Xác nhận đổi mật khẩu
              </Button>
              <Button
                block
                icon={<LogoutOutlined />}
                onClick={() => {
                  logout();
                  navigate('/dang-nhap', { replace: true });
                }}
              >
                Quay lại đăng nhập
              </Button>
            </Space>
          </Form>
        </Space>
      </Card>
    </div>
  );
};
