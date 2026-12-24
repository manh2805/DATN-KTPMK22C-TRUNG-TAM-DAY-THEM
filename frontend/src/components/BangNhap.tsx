import React from 'react';
import { Card, Grid, Space, Table, Typography } from 'antd';
import { chuyenO } from '../utils/banPhim';

const { Text } = Typography;

export interface CotNhap<T> {
  key: string;
  title: string;
  width?: number;
  render: (dong: T, viTri: number) => React.ReactNode;
}

interface BangNhapProps<T> {
  cot: CotNhap<T>[]; // Cột đầu là tên học sinh, trên điện thoại thành tiêu đề thẻ
  duLieu: T[];
  loading?: boolean;
  rongText: React.ReactNode;
}

/**
 * Bảng nhập liệu cả lớp. Máy tính hiện dạng bảng, điện thoại hiện mỗi học sinh một thẻ.
 * Phím Enter và mũi tên lên, xuống chuyển sang ô điểm của học sinh kế tiếp.
 */
export function BangNhap<T extends { hocSinhId: number }>({
  cot,
  duLieu,
  loading,
  rongText,
}: BangNhapProps<T>) {
  const screens = Grid.useBreakpoint();

  if (screens.md) {
    return (
      <div onKeyDown={chuyenO}>
        <Table
          rowKey="hocSinhId"
          size="small"
          loading={loading}
          dataSource={duLieu}
          pagination={false}
          scroll={{ x: cot.reduce((tong, c) => tong + (c.width ?? 120), 0) }}
          locale={{ emptyText: rongText }}
          columns={cot.map((c) => ({
            key: c.key,
            title: c.title,
            width: c.width,
            onCell: () => ({ style: { verticalAlign: 'top' } }),
            render: (_: unknown, dong: T, viTri: number) => c.render(dong, viTri),
          }))}
        />
      </div>
    );
  }

  if (duLieu.length === 0) {
    return <div style={{ padding: 16, textAlign: 'center' }}>{rongText}</div>;
  }
  const [cotTen, ...cotKhac] = cot;
  return (
    <Space orientation="vertical" size={10} style={{ width: '100%' }} onKeyDown={chuyenO}>
      {duLieu.map((dong, viTri) => (
        <Card key={dong.hocSinhId} size="small" title={cotTen.render(dong, viTri)}>
          <Space orientation="vertical" size={10} style={{ width: '100%' }}>
            {cotKhac.map((c) => {
              const noiDung = c.render(dong, viTri);
              return noiDung ? (
                <div key={c.key}>
                  <Text type="secondary" style={{ fontSize: 12, display: 'block' }}>
                    {c.title}
                  </Text>
                  {noiDung}
                </div>
              ) : null;
            })}
          </Space>
        </Card>
      ))}
    </Space>
  );
}
