import React from 'react';
import { Typography } from 'antd';

const { Text } = Typography;

interface TenHocSinhProps {
  viTri: number;
  maHs: string | null;
  hoTen: string | null;
}

/** Số thứ tự, họ tên và mã học sinh ở cột đầu các bảng nhập liệu */
export const TenHocSinh: React.FC<TenHocSinhProps> = ({ viTri, maHs, hoTen }) => (
  <div>
    <Text strong>
      {viTri + 1}. {hoTen}
    </Text>
    <div>
      <Text type="secondary" style={{ fontSize: 12 }}>
        {maHs}
      </Text>
    </div>
  </div>
);
