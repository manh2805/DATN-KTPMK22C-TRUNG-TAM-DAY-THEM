import React, { useCallback, useState } from 'react';
import { Button, Col, Input, Row, Select, Space, Statistic, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { PlusOutlined, PrinterOutlined } from '@ant-design/icons';
import { layPhieu, layTongHopHocPhi } from '../../api/hocPhiApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiLoaiPhieu, ApiPhieuHocPhiDto, ApiTrangThaiPhieu } from '../../types/api';
import { formatCurrencyVND, formatDateVN } from '../../utils/format';
import {
  MAU_TRANG_THAI_PHIEU,
  NHAN_LOAI_PHIEU,
  NHAN_TRANG_THAI_PHIEU,
} from '../../utils/nhanHocPhi';
import { taoLuaChon } from '../../utils/nhanHocTap';
import { BangRong } from '../BangRong';
import { InPhieu } from './InPhieu';
import { LapPhieuThangModal } from './LapPhieuThangModal';
import { PhieuModal } from './PhieuModal';

const { Text } = Typography;

interface PhieuThangTabProps {
  coSoId: number;
  thang: number;
  nam: number;
  laKeToan: boolean;
}

/** Danh sách phiếu đã phát hành trong tháng và số liệu thu của tháng (UC10) */
export const PhieuThangTab: React.FC<PhieuThangTabProps> = ({ coSoId, thang, nam, laKeToan }) => {
  const [loai, setLoai] = useState<ApiLoaiPhieu>();
  const [trangThai, setTrangThai] = useState<ApiTrangThaiPhieu>();
  const [tuKhoa, setTuKhoa] = useState('');
  const [phanTrang, setPhanTrang] = useState({ trang: 1, soDong: 20 });
  const [daChon, setDaChon] = useState<ApiPhieuHocPhiDto[]>([]);
  const [dangIn, setDangIn] = useState(false);
  const [phieuXem, setPhieuXem] = useState<number | null>(null);
  const [dangLap, setDangLap] = useState(false);
  const inXong = useCallback(() => setDangIn(false), []);

  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(
      () =>
        layPhieu({
          coSoId,
          thang,
          nam,
          loai,
          trangThai,
          tuKhoa: tuKhoa || undefined,
          Trang: phanTrang.trang,
          SoDong: phanTrang.soDong,
        }),
      [coSoId, thang, nam, loai, trangThai, tuKhoa, phanTrang],
    ),
  );
  const { duLieu: tongHop, taiLai: taiLaiTongHop } = useTaiDuLieu(
    useCallback(() => layTongHopHocPhi(coSoId, thang, nam), [coSoId, thang, nam]),
  );

  const veTrangDau = () => {
    setDaChon([]);
    setPhanTrang((cu) => ({ ...cu, trang: 1 }));
  };

  const taiLaiHet = () => {
    taiLai();
    taiLaiTongHop();
  };

  const cot: ColumnsType<ApiPhieuHocPhiDto> = [
    {
      title: 'Học sinh',
      key: 'hocSinh',
      width: 190,
      render: (_, p) => (
        <>
          <Text strong>{p.hoTen}</Text>
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {p.maHs} · Khối {p.khoi}
            </Text>
          </div>
        </>
      ),
    },
    {
      title: 'Số phiếu',
      key: 'soPhieu',
      width: 170,
      render: (_, p) => (
        <>
          {p.soPhieu}
          {p.loai === 'HocDuoi' && (
            <div>
              <Tag color="purple">Học đuổi</Tag>
            </div>
          )}
        </>
      ),
    },
    {
      title: 'Các môn',
      key: 'mon',
      width: 200,
      render: (_, p) => p.chiTiet.map((c) => `${c.tenMon} ${c.soBuoi} buổi`).join(', '),
    },
    {
      title: 'Phải nộp',
      key: 'tongTien',
      width: 115,
      align: 'right',
      render: (_, p) => formatCurrencyVND(p.tongTien),
    },
    {
      title: 'Còn nợ',
      key: 'conNo',
      width: 115,
      align: 'right',
      render: (_, p) =>
        p.conNo > 0 ? <Text type="danger">{formatCurrencyVND(p.conNo)}</Text> : '0đ',
    },
    {
      title: 'Trạng thái',
      key: 'trangThai',
      width: 140,
      render: (_, p) => (
        <>
          <Tag color={MAU_TRANG_THAI_PHIEU[p.trangThai]}>{NHAN_TRANG_THAI_PHIEU[p.trangThai]}</Tag>
          {p.trangThai !== 'DaNop' && (
            <div>
              <Text type="secondary" style={{ fontSize: 12 }}>
                Hạn {formatDateVN(p.hanNop)}
              </Text>
            </div>
          )}
        </>
      ),
    },
    {
      title: '',
      key: 'xem',
      width: 75,
      render: (_, p) => (
        <Button size="small" onClick={() => setPhieuXem(p.id)}>
          Xem
        </Button>
      ),
    },
  ];

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Row gutter={[12, 12]}>
        <Col xs={12} md={6}>
          <Statistic
            title="Phiếu đã nộp đủ"
            value={tongHop ? `${tongHop.soPhieuDaNop}/${tongHop.soPhieu}` : '-'}
          />
        </Col>
        <Col xs={12} md={6}>
          <Statistic title="Phải thu" value={tongHop ? formatCurrencyVND(tongHop.phaiThu) : '-'} />
        </Col>
        <Col xs={12} md={6}>
          <Statistic title="Đã thu" value={tongHop ? formatCurrencyVND(tongHop.daThu) : '-'} />
        </Col>
        <Col xs={12} md={6}>
          <Statistic title="Còn nợ" value={tongHop ? formatCurrencyVND(tongHop.conNo) : '-'} />
        </Col>
      </Row>

      <Space wrap>
        <Input.Search
          allowClear
          style={{ width: 250 }}
          placeholder="Tìm mã, họ tên, số phiếu"
          onSearch={(v) => {
            setTuKhoa(v.trim());
            veTrangDau();
          }}
        />
        <Select
          allowClear
          style={{ width: 160 }}
          placeholder="Loại phiếu"
          value={loai}
          onChange={(v) => {
            setLoai(v);
            veTrangDau();
          }}
          options={taoLuaChon(NHAN_LOAI_PHIEU)}
        />
        <Select
          allowClear
          style={{ width: 150 }}
          placeholder="Trạng thái"
          value={trangThai}
          onChange={(v) => {
            setTrangThai(v);
            veTrangDau();
          }}
          options={taoLuaChon(NHAN_TRANG_THAI_PHIEU)}
        />
        <Button
          icon={<PrinterOutlined />}
          disabled={daChon.length === 0}
          onClick={() => setDangIn(true)}
        >
          In {daChon.length > 0 ? `${daChon.length} phiếu` : 'phiếu đã chọn'}
        </Button>
        {laKeToan && (
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setDangLap(true)}>
            Tạo phiếu tháng {thang}/{nam}
          </Button>
        )}
      </Space>

      <Table
        rowKey="id"
        size="small"
        loading={dangTai}
        dataSource={duLieu?.duLieu ?? []}
        columns={cot}
        scroll={{ x: 1050 }}
        rowSelection={{
          selectedRowKeys: daChon.map((p) => p.id),
          onChange: (_, dong) => setDaChon(dong),
          preserveSelectedRowKeys: true,
        }}
        pagination={{
          current: phanTrang.trang,
          pageSize: phanTrang.soDong,
          total: duLieu?.tongSo ?? 0,
          pageSizeOptions: [20, 50, 100],
          showSizeChanger: true,
          showTotal: (tong) => `${tong} phiếu`,
          onChange: (trang, soDong) => setPhanTrang({ trang, soDong }),
        }}
        locale={{
          emptyText: (
            <BangRong loading={dangTai} error={loi} text="Không có phiếu nào." onRetry={taiLai} />
          ),
        }}
      />

      {dangIn && <InPhieu danhSach={daChon} onXong={inXong} />}
      {phieuXem !== null && (
        <PhieuModal phieuId={phieuXem} onDong={() => setPhieuXem(null)} onDaSua={taiLaiHet} />
      )}
      {dangLap && (
        <LapPhieuThangModal
          coSoId={coSoId}
          thang={thang}
          nam={nam}
          onDong={() => setDangLap(false)}
          onDaPhatHanh={() => {
            setDangLap(false);
            taiLaiHet();
          }}
        />
      )}
    </Space>
  );
};
