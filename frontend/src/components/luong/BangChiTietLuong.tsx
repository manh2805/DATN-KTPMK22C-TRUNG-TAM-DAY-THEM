import React from 'react';
import { Table, Tag } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import type { ApiChiTietLuongDto } from '../../types/api';
import { formatCurrencyVND } from '../../utils/format';
import { NHAN_LOAI_CONG } from '../../utils/nhanLuong';

const COT: ColumnsType<ApiChiTietLuongDto> = [
  { title: 'Lớp', key: 'lop', width: 160, render: (_, c) => `${c.tenLop} ${c.tenMon}` },
  { title: 'Việc', key: 'loai', width: 110, render: (_, c) => NHAN_LOAI_CONG[c.loai] },
  { title: 'Số buổi', dataIndex: 'soBuoi', width: 80, align: 'right' },
  {
    title: 'Mức một buổi',
    key: 'donGia',
    width: 130,
    align: 'right',
    render: (_, c) =>
      c.donGia === null ? <Tag color="red">Chưa đặt</Tag> : formatCurrencyVND(c.donGia),
  },
  {
    title: 'Thành tiền',
    key: 'thanhTien',
    width: 130,
    align: 'right',
    render: (_, c) => formatCurrencyVND(c.thanhTien),
  },
];

/** Lương của một người tách theo từng lớp */
export const BangChiTietLuong: React.FC<{ chiTiet: ApiChiTietLuongDto[] }> = ({ chiTiet }) => (
  <Table
    rowKey={(c) => `${c.lopHocId}-${c.loai}-${c.donGia}`}
    size="small"
    dataSource={chiTiet}
    columns={COT}
    pagination={false}
    scroll={{ x: 610 }}
    style={{ maxWidth: 760 }}
    locale={{ emptyText: 'Không có buổi công nào trong tháng.' }}
  />
);
