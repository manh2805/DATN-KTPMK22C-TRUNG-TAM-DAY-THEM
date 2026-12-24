import React from 'react';
import { Button, Space, Typography } from 'antd';

const { Text } = Typography;

interface LoadErrorProps {
  error: string;
  onRetry: () => void;
}

/** Báo không tải được dữ liệu kèm nút Thử lại */
export const LoadError: React.FC<LoadErrorProps> = ({ error, onRetry }) => (
  <Space orientation="vertical" size={8} style={{ padding: 12 }}>
    <Text type="danger">Không tải được dữ liệu. {error}</Text>
    <Button size="small" onClick={onRetry}>
      Thử lại
    </Button>
  </Space>
);

interface BangRongProps {
  loading: boolean;
  error: string | null;
  text: string;
  onRetry: () => void;
}

/** Nội dung bảng khi không có dòng nào: đang tải, tải lỗi, hoặc không có dữ liệu */
export const BangRong: React.FC<BangRongProps> = ({ loading, error, text, onRetry }) => {
  if (loading) return <span />;
  if (error) return <LoadError error={error} onRetry={onRetry} />;
  return <span>{text}</span>;
};
