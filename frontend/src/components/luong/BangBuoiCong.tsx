import React from 'react';
import { Button, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import type { ApiChamCongDto } from '../../types/api';
import { formatDateVN, fromApiTime } from '../../utils/format';
import { NHAN_LOAI_CONG } from '../../utils/nhanLuong';

const { Text } = Typography;

interface BangBuoiCongProps {
  cong: ApiChamCongDto[];
  /** Chữ trên nút ở cuối dòng, bỏ trống là chỉ xem */
  nut?: string;
  onBam?: (cong: ApiChamCongDto) => void;
}

/** Từng buổi công của một người */
export const BangBuoiCong: React.FC<BangBuoiCongProps> = ({ cong, nut, onBam }) => {
  const cot: ColumnsType<ApiChamCongDto> = [
    {
      title: 'Ngày',
      key: 'ngay',
      width: 110,
      render: (_, c) => formatDateVN(c.ngay),
    },
    {
      title: 'Lớp',
      key: 'lop',
      width: 160,
      render: (_, c) => (
        <>
          {c.tenLop} {c.tenMon}
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {c.loai === 'DayBu'
                ? `Bù cho buổi ${formatDateVN(c.ngayBuoiHoc)}`
                : `${fromApiTime(c.gioBatDau)} đến ${fromApiTime(c.gioKetThuc)}`}
            </Text>
          </div>
        </>
      ),
    },
    { title: 'Việc', key: 'loai', width: 100, render: (_, c) => NHAN_LOAI_CONG[c.loai] },
    {
      title: 'Tính lương',
      key: 'duocTinh',
      width: 110,
      render: (_, c) =>
        c.duocTinh ? <Tag color="green">Được tính</Tag> : <Tag color="red">Không tính</Tag>,
    },
    {
      title: 'Ghi chú',
      key: 'ghiChu',
      width: 260,
      render: (_, c) => (
        <>
          {c.baoSai && (
            <div>
              {c.choXuLy && <Tag color="orange">Chờ xem</Tag>}
              Báo sai: {c.baoSai}
            </div>
          )}
          {c.ghiChu && (
            <div>
              {c.ghiChu}
              {c.nguoiSua && <Text type="secondary"> ({c.nguoiSua})</Text>}
            </div>
          )}
        </>
      ),
    },
    ...(nut
      ? [
          {
            title: '',
            key: 'nut',
            width: 90,
            render: (_: unknown, c: ApiChamCongDto) => (
              <Button size="small" onClick={() => onBam?.(c)}>
                {nut}
              </Button>
            ),
          },
        ]
      : []),
  ];

  return (
    <Table
      rowKey="id"
      size="small"
      dataSource={cong}
      columns={cot}
      pagination={false}
      scroll={{ x: 740 }}
      locale={{ emptyText: 'Chưa có buổi công nào.' }}
    />
  );
};
