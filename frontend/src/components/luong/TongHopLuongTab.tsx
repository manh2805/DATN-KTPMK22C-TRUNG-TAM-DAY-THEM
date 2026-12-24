import React, { useCallback } from 'react';
import { Space, Statistic, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { layTongHopLuong } from '../../api/luongApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiLuongNhanSuDto } from '../../types/api';
import { formatCurrencyVND } from '../../utils/format';
import { MAU_KY_LUONG, NHAN_KY_LUONG } from '../../utils/nhanLuong';
import { BangRong } from '../BangRong';

const { Text } = Typography;

const COT: ColumnsType<ApiLuongNhanSuDto> = [
  { title: 'Họ tên', dataIndex: 'hoTen', width: 180 },
  {
    title: 'Theo cơ sở',
    key: 'coSo',
    width: 320,
    render: (_, n) =>
      n.coSo.map((c) => (
        <div key={c.coSoId}>
          {c.tenCoSo}: {c.soBuoi} buổi, {formatCurrencyVND(c.tongTien)}
        </div>
      )),
  },
  { title: 'Tổng buổi', dataIndex: 'soBuoi', width: 100, align: 'right' },
  {
    title: 'Tổng nhận',
    key: 'tongTien',
    width: 150,
    align: 'right',
    render: (_, n) => (
      <>
        <Text strong>{formatCurrencyVND(n.tongTien)}</Text>
        {n.thieuMucLuong && (
          <div>
            <Tag color="red" style={{ marginInlineEnd: 0 }}>
              Thiếu mức lương
            </Tag>
          </div>
        )}
      </>
    ),
  },
];

/** Lương của từng người cộng từ mọi cơ sở, dành cho quản lý trung tâm (UC16) */
export const TongHopLuongTab: React.FC<{ thang: number; nam: number }> = ({ thang, nam }) => {
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layTongHopLuong(thang, nam), [thang, nam]),
  );

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Space wrap size={24}>
        <Statistic
          title="Tổng lương các cơ sở"
          value={duLieu ? formatCurrencyVND(duLieu.tongTien) : '-'}
        />
        {duLieu?.ky.map((k) => (
          <div key={k.coSoId}>
            <Text type="secondary">{k.tenCoSo}</Text>
            <div>
              <Tag color={MAU_KY_LUONG[k.trangThai]}>{NHAN_KY_LUONG[k.trangThai]}</Tag>
            </div>
          </div>
        ))}
      </Space>
      <Table
        rowKey="nhanSuId"
        size="small"
        loading={dangTai}
        dataSource={duLieu?.nhanSu ?? []}
        columns={COT}
        scroll={{ x: 750 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text="Tháng này chưa có buổi công nào."
              onRetry={taiLai}
            />
          ),
        }}
      />
    </Space>
  );
};
