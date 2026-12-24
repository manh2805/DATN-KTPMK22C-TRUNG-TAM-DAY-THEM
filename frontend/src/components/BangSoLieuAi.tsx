import React from 'react';
import { Table, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { useAuth } from '../context/useAuth';
import type { ApiDongSoLieuAiDto } from '../types/api';
import { formatScoreVN } from '../utils/format';

const { Text } = Typography;

const COT: ColumnsType<ApiDongSoLieuAiDto> = [
  { title: 'Mã', dataIndex: 'maHs', width: 95 },
  { title: 'Họ tên', dataIndex: 'hoTen', width: 170 },
  { title: 'Cơ sở', dataIndex: 'coSo', width: 90 },
  { title: 'Lớp', key: 'lop', width: 140, render: (_, d) => `${d.lop} · ${d.mon}` },
  { title: 'Điểm TB', dataIndex: 'diemTrungBinh', width: 85, render: (v) => formatScoreVN(v) },
  { title: 'Số buổi nghỉ', dataIndex: 'soBuoiNghi', width: 105 },
  { title: 'Lỗi đặc biệt', dataIndex: 'soLoiDacBiet', width: 105 },
];

/** Bảng số liệu lấy thẳng từ hệ thống, để đối chiếu với câu trả lời của trợ lý AI (UC14) */
export const BangSoLieuAi: React.FC<{ dsDong: ApiDongSoLieuAiDto[] }> = ({ dsDong }) => {
  const { campuses } = useAuth();
  // Chỉ xem một cơ sở thì không cần cột cơ sở
  const cot = campuses.length > 1 ? COT : COT.filter((c) => c.title !== 'Cơ sở');

  return (
    <div style={{ margin: '12px 0' }}>
      <Text strong>Số liệu từ hệ thống</Text>
      <Table
        style={{ marginTop: 6 }}
        size="small"
        rowKey={(d) => `${d.maHs}-${d.lop}-${d.mon}`}
        dataSource={dsDong}
        columns={cot}
        scroll={{ x: 790 }}
        pagination={{ pageSize: 10, showSizeChanger: false, hideOnSinglePage: true }}
      />
    </div>
  );
};
