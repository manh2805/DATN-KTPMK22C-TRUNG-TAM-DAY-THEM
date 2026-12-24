import React, { useCallback, useState } from 'react';
import { Alert, Button, Input, Segmented, Space, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { fromApiStudentStatus } from '../../api/hoSoHocSinhApi';
import { layCongNo } from '../../api/hocPhiApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiCongNoDto } from '../../types/api';
import { formatCurrencyVND, formatDateVN } from '../../utils/format';
import { BangRong } from '../BangRong';
import { HocPhiHocSinhModal } from './HocPhiHocSinhModal';

const { Text } = Typography;

type Loc = 'conNo' | 'noQuaHaiThang' | 'tatCa';

interface CongNoTabProps {
  coSoId: number;
  laKeToan: boolean;
}

/** Tìm học sinh, xem số còn nợ và mở phiếu để thu tiền (UC11) */
export const CongNoTab: React.FC<CongNoTabProps> = ({ coSoId, laKeToan }) => {
  const [loc, setLoc] = useState<Loc>('conNo');
  const [tuKhoa, setTuKhoa] = useState('');
  const [phanTrang, setPhanTrang] = useState({ trang: 1, soDong: 20 });
  const [hocSinhId, setHocSinhId] = useState<number | null>(null);

  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(
      () =>
        layCongNo({
          coSoId,
          tuKhoa: tuKhoa || undefined,
          chiConNo: loc === 'conNo',
          noQuaHaiThang: loc === 'noQuaHaiThang',
          Trang: phanTrang.trang,
          SoDong: phanTrang.soDong,
        }),
      [coSoId, tuKhoa, loc, phanTrang],
    ),
  );
  // Đếm riêng số em nợ quá 2 tháng để nhắc ngay khi mở màn hình
  const { duLieu: noLau, taiLai: demLai } = useTaiDuLieu(
    useCallback(() => layCongNo({ coSoId, noQuaHaiThang: true, Trang: 1, SoDong: 1 }), [coSoId]),
  );

  const doiLoc = (moi: Loc) => {
    setLoc(moi);
    setPhanTrang((cu) => ({ ...cu, trang: 1 }));
  };

  const cot: ColumnsType<ApiCongNoDto> = [
    {
      title: 'Học sinh',
      key: 'hocSinh',
      width: 190,
      render: (_, h) => (
        <>
          <Text strong>{h.hoTen}</Text>
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {h.maHs} · Khối {h.khoi}
            </Text>
          </div>
        </>
      ),
    },
    {
      title: 'Trạng thái',
      key: 'trangThai',
      width: 120,
      render: (_, h) => (
        <Tag color={h.trangThai === 'DinhChi' ? 'red' : 'default'}>
          {fromApiStudentStatus(h.trangThai)}
        </Tag>
      ),
    },
    {
      title: 'Còn nợ',
      key: 'tongNo',
      width: 120,
      align: 'right',
      render: (_, h) =>
        h.tongNo > 0 ? <Text type="danger">{formatCurrencyVND(h.tongNo)}</Text> : '0đ',
    },
    { title: 'Số phiếu nợ', dataIndex: 'soPhieuNo', width: 105, align: 'right' },
    {
      title: 'Hạn nộp cũ nhất',
      key: 'hanNop',
      width: 170,
      render: (_, h) => (
        <>
          {h.hanNopCuNhat ? formatDateVN(h.hanNopCuNhat) : ''}
          {h.noQuaHaiThang && (
            <div>
              <Tag color="red">Nợ quá 2 tháng</Tag>
            </div>
          )}
        </>
      ),
    },
    {
      title: '',
      key: 'mo',
      width: 100,
      render: (_, h) => (
        <Button
          size="small"
          type={laKeToan && h.tongNo > 0 ? 'primary' : 'default'}
          onClick={() => setHocSinhId(h.hocSinhId)}
        >
          {laKeToan && h.tongNo > 0 ? 'Thu tiền' : 'Xem phiếu'}
        </Button>
      ),
    },
  ];

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      {noLau && noLau.tongSo > 0 && loc !== 'noQuaHaiThang' && (
        <Alert
          type="warning"
          showIcon
          title={`Có ${noLau.tongSo} học sinh nợ học phí quá 2 tháng`}
          action={
            <Button size="small" onClick={() => doiLoc('noQuaHaiThang')}>
              Xem
            </Button>
          }
        />
      )}
      <Space wrap>
        <Input.Search
          allowClear
          style={{ width: 250 }}
          placeholder="Tìm theo mã hoặc họ tên"
          onSearch={(v) => {
            setTuKhoa(v.trim());
            setPhanTrang((cu) => ({ ...cu, trang: 1 }));
          }}
        />
        <Segmented<Loc>
          value={loc}
          onChange={doiLoc}
          options={[
            { value: 'conNo', label: 'Còn nợ' },
            { value: 'noQuaHaiThang', label: 'Nợ quá 2 tháng' },
            { value: 'tatCa', label: 'Tất cả' },
          ]}
        />
      </Space>
      {loc === 'noQuaHaiThang' && (
        <Text type="secondary">
          Quản lý cơ sở liên hệ phụ huynh, nếu cần thì chuyển em sang Đình chỉ ở màn hình Hồ sơ học
          sinh. Khi nộp hết phần nợ quá hạn, em tự được học lại.
        </Text>
      )}
      <Table
        rowKey="hocSinhId"
        size="small"
        loading={dangTai}
        dataSource={duLieu?.duLieu ?? []}
        columns={cot}
        scroll={{ x: 805 }}
        pagination={{
          current: phanTrang.trang,
          pageSize: phanTrang.soDong,
          total: duLieu?.tongSo ?? 0,
          showSizeChanger: false,
          showTotal: (tong) => `${tong} học sinh`,
          onChange: (trang, soDong) => setPhanTrang({ trang, soDong }),
        }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text={loc === 'tatCa' ? 'Không tìm thấy học sinh.' : 'Không có học sinh nào còn nợ.'}
              onRetry={taiLai}
            />
          ),
        }}
      />
      {hocSinhId !== null && (
        <HocPhiHocSinhModal
          hocSinhId={hocSinhId}
          laKeToan={laKeToan}
          onDong={() => setHocSinhId(null)}
          onDaDoi={() => {
            taiLai();
            demLai();
          }}
        />
      )}
    </Space>
  );
};
