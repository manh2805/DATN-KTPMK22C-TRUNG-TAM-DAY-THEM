import React, { useCallback } from 'react';
import { Alert, Button, Col, Row, Select, Space, Spin, Statistic, Table, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { layBaoCaoLop } from '../../api/baoCaoApi';
import { ghiTenLop, useLopDangMo } from '../../hooks/useLopDangMo';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiBaoCaoChiTietLopDto, ApiChiTietSoDto } from '../../types/api';
import { formatScoreVN } from '../../utils/format';
import { NHAN_TIEP_THU } from '../../utils/nhanHocTap';
import { LoadError } from '../BangRong';

const { Text, Title } = Typography;

interface ThangLop {
  lopHocId: number;
  thang: number;
  nam: number;
}

/** Số liệu, khảo sát và nhận xét của trợ lý AI cho một lớp trong tháng */
const BaoCaoLop: React.FC<ThangLop & { onXemHocSinh: (id: number) => void }> = ({
  lopHocId,
  thang,
  nam,
  onXemHocSinh,
}) => {
  const { duLieu, loi, taiLai } = useTaiDuLieu<ApiBaoCaoChiTietLopDto>(
    useCallback(() => layBaoCaoLop(lopHocId, thang, nam), [lopHocId, thang, nam]),
  );
  if (loi) return <LoadError error={loi} onRetry={taiLai} />;
  if (!duLieu) return <Spin style={{ display: 'block', margin: 40 }} />;

  const { so, kscl, nhanXetAi } = duLieu;
  const coDiem = so.hocSinh.filter((h) => h.diemTrungBinh !== null);
  const coDuLieu = coDiem.length > 0 || so.hocSinh.some((h) => h.soBuoiNghi > 0);
  if (!coDuLieu) {
    return <Alert type="info" showIcon title={`Lớp chưa có dữ liệu tháng ${thang}/${nam}.`} />;
  }

  const diemLop = coDiem.reduce((tong, h) => tong + (h.diemTrungBinh ?? 0), 0) / coDiem.length;
  const nhanXetChung = nhanXetAi.find((n) => n.hocSinhId === null);
  const nhanXetTheoEm = nhanXetAi.filter((n) => n.hocSinhId !== null);

  const cot: ColumnsType<ApiChiTietSoDto> = [
    {
      title: 'Hạng',
      dataIndex: 'xepHang',
      width: 75,
      align: 'right',
      sorter: (a, b) => (a.xepHang ?? 999) - (b.xepHang ?? 999),
      defaultSortOrder: 'ascend',
    },
    {
      title: 'Học sinh',
      key: 'hocSinh',
      width: 180,
      render: (_, h) => (
        <>
          <Text strong>{h.hoTen}</Text>
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {h.maHs}
            </Text>
          </div>
        </>
      ),
    },
    {
      title: 'Điểm TB',
      key: 'diem',
      width: 80,
      align: 'right',
      render: (_, h) => formatScoreVN(h.diemTrungBinh),
    },
    { title: 'Nghỉ', dataIndex: 'soBuoiNghi', width: 65, align: 'right' },
    {
      title: 'Lỗi',
      key: 'loi',
      width: 125,
      render: (_, h) =>
        h.soLoiDacBiet > 0 ? `${h.soLoi} (${h.soLoiDacBiet} đặc biệt)` : String(h.soLoi),
    },
    {
      title: 'Tiếp thu',
      key: 'tiepThu',
      width: 105,
      render: (_, h) => (h.mucTiepThu ? NHAN_TIEP_THU[h.mucTiepThu] : ''),
    },
    { title: 'Nhận xét của giáo viên', dataIndex: 'nhanXet', width: 220 },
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
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Row gutter={[12, 12]}>
        <Col xs={12} md={6}>
          <Statistic title="Học sinh" value={so.hocSinh.length} />
        </Col>
        <Col xs={12} md={6}>
          <Statistic
            title="Điểm trung bình"
            value={coDiem.length > 0 ? formatScoreVN(diemLop, 2) : '-'}
          />
        </Col>
        <Col xs={12} md={6}>
          <Statistic
            title="Lượt nghỉ"
            value={so.hocSinh.reduce((tong, h) => tong + h.soBuoiNghi, 0)}
          />
        </Col>
        <Col xs={12} md={6}>
          <Statistic title="Sổ tháng" value={so.trangThai === 'DaChot' ? 'Đã chốt' : 'Chưa chốt'} />
        </Col>
      </Row>
      {so.buoiThieu.length > 0 && (
        <Alert
          type="warning"
          showIcon
          title={`Còn ${so.buoiThieu.length} buổi chưa nhập đủ nên số liệu có thể thay đổi.`}
        />
      )}
      <Alert
        type="info"
        title="Nhận xét của trợ lý AI"
        description={
          nhanXetAi.length === 0 ? (
            'Tháng này chưa có nhận xét.'
          ) : (
            <>
              {nhanXetChung && <div>{nhanXetChung.noiDung}</div>}
              {nhanXetTheoEm.map((n) => (
                <div key={n.hocSinhId}>
                  <Text strong>{n.hoTen}</Text>
                  {n.canChuY ? ' (cần chú ý)' : ''}: {n.noiDung}
                </div>
              ))}
            </>
          )
        }
      />
      <Table
        rowKey="hocSinhId"
        size="small"
        dataSource={so.hocSinh}
        columns={cot}
        pagination={false}
        scroll={{ x: 925 }}
      />
      <Title level={5} style={{ margin: 0 }}>
        Khảo sát chất lượng theo chương
      </Title>
      <Table
        rowKey="chuongId"
        size="small"
        dataSource={kscl.filter((c) => c.lanThi.length > 0)}
        pagination={false}
        scroll={{ x: 500 }}
        locale={{ emptyText: 'Lớp chưa thi khảo sát chương nào.' }}
        columns={[
          {
            title: 'Chương',
            key: 'chuong',
            width: 230,
            render: (_: unknown, c) => `${c.thuTu}. ${c.tenChuong}`,
          },
          {
            title: 'Số lần thi',
            key: 'lan',
            width: 90,
            render: (_: unknown, c) => c.lanThi.length,
          },
          { title: 'Đạt', dataIndex: 'soDat', width: 80 },
          { title: 'Chưa đạt', dataIndex: 'soChuaDat', width: 90 },
        ]}
      />
    </Space>
  );
};

interface LopTabProps {
  campusId: string;
  lopId: string | null;
  thang: number;
  nam: number;
  onChonLop: (lopHocId: number) => void;
  onXemHocSinh: (hocSinhId: number) => void;
}

/** Báo cáo của một lớp. Giáo viên chỉ chọn được lớp mình phụ trách (UC13) */
export const LopTab: React.FC<LopTabProps> = ({
  campusId,
  lopId,
  thang,
  nam,
  onChonLop,
  onXemHocSinh,
}) => {
  const { dsLop, loi, taiLai } = useLopDangMo(campusId);
  const lop = dsLop?.find((c) => c.id === lopId) ?? dsLop?.[0];

  if (!dsLop && loi) return <LoadError error={loi} onRetry={taiLai} />;
  if (dsLop?.length === 0) return <Alert type="info" showIcon title="Không có lớp nào." />;
  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Select
        showSearch={{ optionFilterProp: 'label' }}
        style={{ width: 220 }}
        loading={!dsLop}
        placeholder="Chọn lớp"
        value={lop?.id}
        onChange={(id) => onChonLop(Number(id))}
        options={(dsLop ?? []).map((c) => ({ value: c.id, label: ghiTenLop(c) }))}
      />
      {lop && (
        <BaoCaoLop
          key={`${lop.id}-${nam}-${thang}`}
          lopHocId={Number(lop.id)}
          thang={thang}
          nam={nam}
          onXemHocSinh={onXemHocSinh}
        />
      )}
    </Space>
  );
};
