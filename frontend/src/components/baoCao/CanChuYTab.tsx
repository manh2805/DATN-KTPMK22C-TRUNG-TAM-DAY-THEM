import React, { useCallback } from 'react';
import { Button, Space, Table, Tag } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { layHocSinhCanChuY } from '../../api/baoCaoApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiHocSinhCanChuYDto } from '../../types/api';
import { BangRong } from '../BangRong';

interface CanChuYTabProps {
  coSoId: number;
  thang: number;
  nam: number;
  onXemHocSinh: (hocSinhId: number) => void;
}

/** Học sinh cần chú ý trong tháng, em có nhiều lý do đứng trước (UC13) */
export const CanChuYTab: React.FC<CanChuYTabProps> = ({ coSoId, thang, nam, onXemHocSinh }) => {
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layHocSinhCanChuY(coSoId, thang, nam), [coSoId, thang, nam]),
  );

  const cot: ColumnsType<ApiHocSinhCanChuYDto> = [
    { title: 'Mã', dataIndex: 'maHs', width: 95 },
    { title: 'Họ tên', dataIndex: 'hoTen', width: 170 },
    {
      title: 'Lớp',
      key: 'lop',
      width: 140,
      render: (_, h) => `${h.tenLop} · ${h.tenMon}`,
    },
    {
      title: 'Lý do',
      key: 'lyDo',
      width: 400,
      render: (_, h) => (
        <Space wrap size={[4, 4]}>
          {h.lyDo.map((l) => (
            <Tag key={l} color="orange">
              {l.replace('.', ',')}
            </Tag>
          ))}
        </Space>
      ),
    },
    {
      title: '',
      key: 'xem',
      width: 75,
      render: (_, h) => (
        <Button size="small" onClick={() => onXemHocSinh(h.hocSinhId)}>
          Xem
        </Button>
      ),
    },
  ];

  return (
    <Table
      rowKey={(h) => `${h.hocSinhId}-${h.lopHocId}`}
      size="small"
      loading={dangTai}
      dataSource={duLieu ?? []}
      columns={cot}
      scroll={{ x: 880 }}
      pagination={{
        pageSize: 20,
        showSizeChanger: false,
        hideOnSinglePage: true,
        showTotal: (tong) => `${tong} dòng`,
      }}
      locale={{
        emptyText: (
          <BangRong
            loading={dangTai}
            error={loi}
            text="Tháng này chưa có học sinh nào cần chú ý."
            onRetry={taiLai}
          />
        ),
      }}
    />
  );
};
