import React, { useCallback } from 'react';
import { Button, Table } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { layBaoCaoTrungTam } from '../../api/baoCaoApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiBaoCaoCoSoDto } from '../../types/api';
import { formatScoreVN } from '../../utils/format';
import { ghiPhanTram } from '../../utils/nhanHocTap';
import { BangRong } from '../BangRong';

interface TrungTamTabProps {
  thang: number;
  nam: number;
  onXemCoSo: (coSoId: number) => void;
}

/** So sánh các cơ sở trong tháng, dành cho quản lý trung tâm (UC13) */
export const TrungTamTab: React.FC<TrungTamTabProps> = ({ thang, nam, onXemCoSo }) => {
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layBaoCaoTrungTam(thang, nam), [thang, nam]),
  );

  const cot: ColumnsType<ApiBaoCaoCoSoDto> = [
    { title: 'Cơ sở', dataIndex: 'tenCoSo', width: 100 },
    { title: 'Số lớp', dataIndex: 'soLop', width: 75, align: 'right' },
    { title: 'Học sinh', dataIndex: 'soHocSinh', width: 90, align: 'right' },
    {
      title: 'Đi học',
      key: 'tyLe',
      width: 80,
      align: 'right',
      render: (_, c) => ghiPhanTram(c.tyLeDiHoc),
    },
    {
      title: 'Điểm TB',
      key: 'diem',
      width: 80,
      align: 'right',
      render: (_, c) => formatScoreVN(c.diemTrungBinh),
    },
    {
      // Một em học yếu hai môn thì tính hai lượt
      title: 'Lượt dưới 5 điểm',
      dataIndex: 'soEmYeu',
      width: 130,
      align: 'right',
    },
    { title: 'Lỗi đặc biệt', dataIndex: 'soLoiDacBiet', width: 105, align: 'right' },
    { title: 'Sổ chưa chốt', dataIndex: 'soSoChuaChot', width: 110, align: 'right' },
    { title: 'Chỗ nhập thiếu', dataIndex: 'soCanhBao', width: 120, align: 'right' },
    {
      title: '',
      key: 'xem',
      width: 75,
      render: (_, c) => (
        <Button size="small" onClick={() => onXemCoSo(c.coSoId)}>
          Xem
        </Button>
      ),
    },
  ];

  return (
    <Table
      rowKey="coSoId"
      size="small"
      loading={dangTai}
      dataSource={duLieu ?? []}
      columns={cot}
      pagination={false}
      scroll={{ x: 940 }}
      locale={{
        emptyText: (
          <BangRong loading={dangTai} error={loi} text="Chưa có cơ sở nào." onRetry={taiLai} />
        ),
      }}
    />
  );
};
