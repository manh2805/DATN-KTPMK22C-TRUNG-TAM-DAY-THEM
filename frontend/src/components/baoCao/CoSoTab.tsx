import React, { useCallback } from 'react';
import { Button, Col, Row, Space, Statistic, Table, Tag } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { layBaoCaoCoSo } from '../../api/baoCaoApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiBaoCaoLopDto } from '../../types/api';
import { formatScoreVN } from '../../utils/format';
import { ghiPhanTram } from '../../utils/nhanHocTap';
import { BangRong } from '../BangRong';

interface CoSoTabProps {
  coSoId: number;
  thang: number;
  nam: number;
  onXemLop: (lopHocId: number) => void;
}

/** Tình hình các lớp của một cơ sở trong tháng (UC13) */
export const CoSoTab: React.FC<CoSoTabProps> = ({ coSoId, thang, nam, onXemLop }) => {
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layBaoCaoCoSo(coSoId, thang, nam), [coSoId, thang, nam]),
  );
  const coDuLieu = duLieu !== null && duLieu.soHocSinh > 0;

  const cot: ColumnsType<ApiBaoCaoLopDto> = [
    {
      title: 'Lớp',
      key: 'lop',
      width: 125,
      render: (_, l) => `${l.tenLop} · ${l.tenMon}`,
    },
    { title: 'Giáo viên', key: 'gv', width: 140, render: (_, l) => l.giaoVien.join(', ') },
    { title: 'Sĩ số', dataIndex: 'soHocSinh', width: 60, align: 'right' },
    { title: 'Số buổi', dataIndex: 'soBuoi', width: 75, align: 'right' },
    {
      title: 'Đi học',
      key: 'tyLe',
      width: 80,
      align: 'right',
      sorter: (a, b) => (a.tyLeDiHoc ?? 0) - (b.tyLeDiHoc ?? 0),
      render: (_, l) => ghiPhanTram(l.tyLeDiHoc),
    },
    {
      title: 'Điểm TB',
      key: 'diem',
      width: 95,
      align: 'right',
      sorter: (a, b) => (a.diemTrungBinh ?? 0) - (b.diemTrungBinh ?? 0),
      render: (_, l) => formatScoreVN(l.diemTrungBinh),
    },
    {
      title: 'Dưới 5 điểm',
      dataIndex: 'soEmYeu',
      width: 120,
      align: 'right',
      sorter: (a, b) => a.soEmYeu - b.soEmYeu,
    },
    { title: 'Lỗi đặc biệt', dataIndex: 'soLoiDacBiet', width: 95, align: 'right' },
    {
      title: 'Sổ tháng',
      key: 'so',
      width: 105,
      render: (_, l) =>
        l.trangThaiSo === 'DaChot' ? <Tag color="green">Đã chốt</Tag> : <Tag>Chưa chốt</Tag>,
    },
    {
      title: '',
      key: 'xem',
      width: 75,
      render: (_, l) => (
        <Button size="small" onClick={() => onXemLop(l.lopHocId)}>
          Xem
        </Button>
      ),
    },
  ];

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      {coDuLieu && (
        <Row gutter={[12, 12]}>
          <Col xs={12} md={6}>
            <Statistic title="Học sinh" value={duLieu.soHocSinh} />
          </Col>
          <Col xs={12} md={6}>
            <Statistic title="Tỉ lệ đi học" value={ghiPhanTram(duLieu.tyLeDiHoc)} />
          </Col>
          <Col xs={12} md={6}>
            <Statistic title="Điểm trung bình" value={formatScoreVN(duLieu.diemTrungBinh)} />
          </Col>
          <Col xs={12} md={6}>
            <Statistic title="Sổ chưa chốt" value={`${duLieu.soSoChuaChot}/${duLieu.soLop}`} />
          </Col>
        </Row>
      )}
      <Table
        rowKey="lopHocId"
        size="small"
        loading={dangTai}
        dataSource={coDuLieu ? duLieu.lop : []}
        columns={cot}
        pagination={false}
        scroll={{ x: 960 }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text="Tháng này chưa có dữ liệu."
              onRetry={taiLai}
            />
          ),
        }}
      />
    </Space>
  );
};
