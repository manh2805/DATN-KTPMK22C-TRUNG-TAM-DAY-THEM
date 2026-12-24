import React from 'react';
import { Button, Result } from 'antd';
import { useNavigate } from 'react-router';
import { getDefaultPathForRoles } from '../config/navigation';
import { useAuth } from '../context/useAuth';

/** Trang báo không có quyền khi truy cập đường dẫn ngoài phạm vi các vai trò được gán */
export const UnauthorizedPage: React.FC = () => {
  const navigate = useNavigate();
  const { session } = useAuth();
  const defaultPath = session ? getDefaultPathForRoles(session.roles) : '/dang-nhap';

  return (
    <Result
      status="403"
      title="Không có quyền"
      subTitle="Tài khoản hiện tại không có vai trò phù hợp để truy cập chức năng này."
      extra={
        <Button type="primary" onClick={() => navigate(defaultPath)}>
          Về trang chính
        </Button>
      }
    />
  );
};
