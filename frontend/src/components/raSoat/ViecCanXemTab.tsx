import React, { useCallback } from 'react';
import { Table } from 'antd';
import { Link } from 'react-router';
import { layViecCanXem } from '../../api/canhBaoApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiViecCanXemDto } from '../../types/api';
import { formatDateVN } from '../../utils/format';
import { BangRong } from '../BangRong';

/** Việc báo riêng cho quản lý cơ sở: sổ bị mở lại, lỗi đặc biệt lặp lại, nợ lâu, hết đình chỉ */
export const ViecCanXemTab: React.FC<{ coSoId: number }> = ({ coSoId }) => {
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layViecCanXem(coSoId), [coSoId]),
  );

  return (
    <Table
      rowKey={(v) => `${v.thoiGian}-${v.noiDung}`}
      size="small"
      loading={dangTai}
      dataSource={duLieu ?? []}
      scroll={{ x: 640 }}
      pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
      columns={[
        {
          title: 'Ngày',
          key: 'ngay',
          width: 110,
          render: (_: unknown, v: ApiViecCanXemDto) => formatDateVN(new Date(v.thoiGian)),
        },
        { title: 'Nội dung', dataIndex: 'noiDung', width: 420 },
        {
          title: '',
          key: 'mo',
          width: 110,
          render: (_: unknown, v: ApiViecCanXemDto) =>
            v.hocSinhId ? (
              <Link to={`/ho-so-hoc-sinh?hocSinh=${v.hocSinhId}`}>Mở hồ sơ</Link>
            ) : (
              <Link to={`/bao-cao-hoc-tap?xem=lop&lop=${v.lopHocId}`}>Xem lớp</Link>
            ),
        },
      ]}
      locale={{
        emptyText: (
          <BangRong
            loading={dangTai}
            error={loi}
            text="Không có việc nào trong 30 ngày gần đây."
            onRetry={taiLai}
          />
        ),
      }}
    />
  );
};
