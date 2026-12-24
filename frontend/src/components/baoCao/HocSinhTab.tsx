import React, { useCallback } from 'react';
import { Alert, Card, Descriptions, Select, Space, Spin, Table, Tag, Typography } from 'antd';
import { layBaoCaoHocSinh, layDanhBaHocSinh } from '../../api/baoCaoApi';
import { fromApiStudentStatus } from '../../api/hoSoHocSinhApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiHocTapMonDto } from '../../types/api';
import { formatDateVN, formatScoreVN } from '../../utils/format';
import { NHAN_DIEM_DANH, NHAN_TIEP_THU, NHAN_Y_THUC } from '../../utils/nhanHocTap';
import { LoadError } from '../BangRong';

const { Text } = Typography;

/** Kết quả một môn: tổng kết tháng, từng buổi học, khảo sát */
const KetQuaMon: React.FC<{ mon: ApiHocTapMonDto }> = ({ mon }) => {
  const { tongKet } = mon;
  return (
    <Card size="small" type="inner" title={`${mon.tenMon}, lớp ${mon.tenLop}`}>
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        {tongKet && (
          <Descriptions
            size="small"
            column={{ xs: 1, sm: 2, md: 4 }}
            items={[
              { key: 'diem', label: 'Điểm TB', children: formatScoreVN(tongKet.diemTrungBinh) },
              { key: 'hang', label: 'Xếp hạng', children: tongKet.xepHang ?? '-' },
              { key: 'nghi', label: 'Số buổi nghỉ', children: tongKet.soBuoiNghi },
              {
                key: 'tiepThu',
                label: 'Tiếp thu',
                children: tongKet.mucTiepThu ? NHAN_TIEP_THU[tongKet.mucTiepThu] : '-',
              },
              {
                key: 'nhanXet',
                label: 'Nhận xét của giáo viên',
                span: 'filled',
                children: tongKet.nhanXet || 'Chưa có',
              },
            ]}
          />
        )}
        {mon.nhanXetAi && (
          <Alert type="info" title="Nhận xét của trợ lý AI" description={mon.nhanXetAi} />
        )}
        <Table
          rowKey="ngay"
          size="small"
          dataSource={mon.buoi}
          pagination={false}
          scroll={{ x: 640 }}
          columns={[
            { title: 'Ngày', key: 'ngay', width: 105, render: (_, b) => formatDateVN(b.ngay) },
            {
              title: 'Điểm danh',
              key: 'diemDanh',
              width: 150,
              render: (_, b) =>
                b.lyDoNghi
                  ? `${NHAN_DIEM_DANH[b.trangThai]} (${b.lyDoNghi})`
                  : NHAN_DIEM_DANH[b.trangThai],
            },
            {
              title: 'Điểm',
              key: 'diem',
              width: 65,
              align: 'right',
              render: (_, b) => formatScoreVN(b.diem),
            },
            {
              title: 'Ý thức',
              key: 'yThuc',
              width: 105,
              render: (_, b) => (b.yThuc ? NHAN_Y_THUC[b.yThuc] : ''),
            },
            {
              title: 'Lỗi và ghi chú',
              key: 'loi',
              width: 215,
              render: (_, b) => [...b.loi, b.ghiChu].filter(Boolean).join('. '),
            },
          ]}
        />
        {mon.kscl.length > 0 && (
          <div>
            <Text strong>Khảo sát chất lượng</Text>
            {mon.kscl.map((k) => (
              <div key={`${k.tenChuong}-${k.lanThi}`} style={{ marginTop: 4 }}>
                {k.tenChuong}, lần {k.lanThi} ({formatDateVN(k.ngayThi)}):{' '}
                {k.diem === null ? 'vắng' : `${formatScoreVN(k.diem)} điểm`}{' '}
                <Tag color={k.dat ? 'green' : 'red'}>{k.dat ? 'Đạt' : 'Chưa đạt'}</Tag>
              </div>
            ))}
          </div>
        )}
      </Space>
    </Card>
  );
};

interface BaoCaoHocSinhProps {
  hocSinhId: number;
  thang: number;
  nam: number;
}

const BaoCaoHocSinh: React.FC<BaoCaoHocSinhProps> = ({ hocSinhId, thang, nam }) => {
  const { duLieu, loi, taiLai } = useTaiDuLieu(
    useCallback(() => layBaoCaoHocSinh(hocSinhId, thang, nam), [hocSinhId, thang, nam]),
  );
  if (loi) return <LoadError error={loi} onRetry={taiLai} />;
  if (!duLieu) return <Spin style={{ display: 'block', margin: 40 }} />;
  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Text>
        <Text strong>{duLieu.hoTen}</Text> ({duLieu.maHs}), khối {duLieu.khoi}, {duLieu.tenCoSo}.
        Trạng thái: {fromApiStudentStatus(duLieu.trangThai).toLowerCase()}.
      </Text>
      {duLieu.mon.length === 0 && (
        <Alert type="info" showIcon title={`Học sinh chưa có dữ liệu tháng ${thang}/${nam}.`} />
      )}
      {duLieu.mon.map((m) => (
        <KetQuaMon key={m.lopHocId} mon={m} />
      ))}
    </Space>
  );
};

interface HocSinhTabProps {
  coSoId: number;
  hocSinhId: number | null;
  thang: number;
  nam: number;
  onChonHocSinh: (hocSinhId: number) => void;
}

/** Kết quả từng môn của một học sinh, dùng khi trả lời phụ huynh (UC13) */
export const HocSinhTab: React.FC<HocSinhTabProps> = ({
  coSoId,
  hocSinhId,
  thang,
  nam,
  onChonHocSinh,
}) => {
  const {
    duLieu: danhBa,
    loi,
    taiLai,
  } = useTaiDuLieu(useCallback(() => layDanhBaHocSinh(coSoId), [coSoId]));

  if (loi) return <LoadError error={loi} onRetry={taiLai} />;
  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Select
        showSearch={{ optionFilterProp: 'label' }}
        style={{ width: '100%', maxWidth: 380 }}
        loading={!danhBa}
        placeholder="Gõ mã hoặc họ tên học sinh"
        value={danhBa?.find((h) => h.hocSinhId === hocSinhId)?.hocSinhId}
        onChange={onChonHocSinh}
        options={(danhBa ?? []).map((h) => ({
          value: h.hocSinhId,
          label: `${h.maHs} ${h.hoTen}`,
        }))}
      />
      {hocSinhId ? (
        <BaoCaoHocSinh
          key={`${hocSinhId}-${nam}-${thang}`}
          hocSinhId={hocSinhId}
          thang={thang}
          nam={nam}
        />
      ) : (
        <Text type="secondary">Chọn học sinh để xem kết quả từng buổi, từng môn.</Text>
      )}
    </Space>
  );
};
