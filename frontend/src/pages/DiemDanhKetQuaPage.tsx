import React, { useEffect, useState } from 'react';
import {
  Alert,
  Button,
  Card,
  DatePicker,
  Modal,
  Select,
  Space,
  Spin,
  Tabs,
  Tag,
  Typography,
} from 'antd';
import { LeftOutlined, RightOutlined } from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import { useSearchParams } from 'react-router';
import { layBuoiTheoNgay } from '../api/buoiHocApi';
import { getErrorText } from '../api/client';
import { LoadError } from '../components/BangRong';
import { DiemDanhTab } from '../components/diemDanh/DiemDanhTab';
import { KetQuaTab } from '../components/diemDanh/KetQuaTab';
import type { ApiBuoiHocDto } from '../types/api';
import { ghiGioHoc, ghiNgayHoc, ghiTrangThaiBuoi } from '../utils/buoiHoc';
import { toApiDate } from '../utils/format';

const { Title, Text } = Typography;

/** Màn hình Điểm danh và nhập kết quả buổi học (UC6, UC7) */
export const DiemDanhKetQuaPage: React.FC = () => {
  // Ngày và buổi nằm trên đường dẫn nên màn hình khác mở thẳng được buổi cần nhập
  const [thamSo, setThamSo] = useSearchParams();
  const ngay = thamSo.get('ngay') ?? toApiDate();
  const buoiChon = Number(thamSo.get('buoi'));

  // Ghi kèm ngày để khi đổi ngày không hiện nhầm buổi của ngày cũ
  const [duLieu, setDuLieu] = useState<{ ngay: string; buoi: ApiBuoiHocDto[] } | null>(null);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);
  const [tab, setTab] = useState('diem-danh');
  const [suaDiemDanh, setSuaDiemDanh] = useState(false);
  const [suaKetQua, setSuaKetQua] = useState(false);

  useEffect(() => {
    let active = true;
    layBuoiTheoNgay(ngay)
      .then((ds) => {
        if (!active) return;
        setDuLieu({ ngay, buoi: ds.filter((b) => b.trangThai !== 'DaHuy') });
        setLoi(null);
      })
      .catch((err: unknown) => {
        if (active) setLoi(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [ngay, lanTai]);

  const dsBuoi = duLieu?.ngay === ngay ? duLieu.buoi : null;
  const buoi =
    dsBuoi?.find((b) => b.id === buoiChon) ??
    dsBuoi?.find((b) => b.trangThai === 'ChuaHoc') ??
    dsBuoi?.[0];
  const chuaDenNgay = ngay > toApiDate();

  const taiLai = () => {
    setLoi(null);
    setLanTai((n) => n + 1);
  };

  const chuyenSang = (ngayMoi: string, buoiMoi?: number) => {
    const doi = () => {
      setSuaDiemDanh(false);
      setSuaKetQua(false);
      setTab('diem-danh');
      setThamSo(buoiMoi ? { ngay: ngayMoi, buoi: String(buoiMoi) } : { ngay: ngayMoi });
    };
    if (!suaDiemDanh && !suaKetQua) {
      doi();
      return;
    }
    Modal.confirm({
      title: 'Bỏ phần chưa lưu?',
      content: 'Buổi học đang mở còn thay đổi chưa lưu.',
      okText: 'Bỏ và chuyển',
      cancelText: 'Ở lại',
      onOk: doi,
    });
  };

  const doiNgay = (d: Dayjs) => chuyenSang(d.format('YYYY-MM-DD'));

  const daLuuDiemDanh = () => {
    if (!buoi) return;
    taiLai();
    // Ghi buổi vào đường dẫn để sau khi tải lại vẫn đứng ở buổi này
    setThamSo({ ngay, buoi: String(buoi.id) }, { replace: true });
    // Buổi mới điểm danh lần đầu thì mở luôn phần nhập kết quả
    if (buoi.trangThai === 'ChuaHoc') setTab('ket-qua');
  };

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Card size="small">
        <Title level={4} style={{ margin: 0 }}>
          Điểm danh và kết quả buổi học
        </Title>
        <Text type="secondary">Chọn ngày và buổi học, điểm danh trước rồi nhập kết quả.</Text>
        <Space wrap style={{ marginTop: 12, width: '100%' }}>
          <Space.Compact>
            <Button
              icon={<LeftOutlined />}
              aria-label="Ngày trước"
              onClick={() => doiNgay(dayjs(ngay).subtract(1, 'day'))}
            />
            <DatePicker
              format="DD/MM/YYYY"
              allowClear={false}
              value={dayjs(ngay)}
              onChange={(d) => {
                if (d) doiNgay(d);
              }}
            />
            <Button
              icon={<RightOutlined />}
              aria-label="Ngày sau"
              onClick={() => doiNgay(dayjs(ngay).add(1, 'day'))}
            />
          </Space.Compact>
          <Select
            style={{ minWidth: 260 }}
            popupMatchSelectWidth={false}
            placeholder="Chọn buổi học"
            value={buoi?.id}
            onChange={(id) => chuyenSang(ngay, id)}
            options={(dsBuoi ?? []).map((b) => ({
              value: b.id,
              label: `${ghiGioHoc(b)} · ${b.tenLop} · ${b.tenMon}`,
            }))}
          />
          {buoi && <Tag color={ghiTrangThaiBuoi(buoi).mau}>{ghiTrangThaiBuoi(buoi).chu}</Tag>}
          {buoi?.phong && <Text type="secondary">Phòng {buoi.phong}</Text>}
        </Space>
      </Card>

      {!dsBuoi && loi && (
        <Card size="small">
          <LoadError error={loi} onRetry={taiLai} />
        </Card>
      )}
      <Spin spinning={!dsBuoi && !loi}>
        {dsBuoi && !buoi && (
          <Alert
            type="info"
            showIcon
            title={`${ghiNgayHoc(ngay)} không có buổi học nào của lớp bạn phụ trách.`}
          />
        )}
        {buoi && chuaDenNgay && (
          <Alert
            type="info"
            showIcon
            title="Buổi này chưa đến ngày học nên chưa điểm danh được."
            style={{ marginBottom: 12 }}
          />
        )}
        {buoi && (
          <Card size="small" key={buoi.id}>
            <Tabs
              activeKey={tab}
              onChange={setTab}
              items={[
                {
                  key: 'diem-danh',
                  label: 'Điểm danh',
                  children: (
                    <DiemDanhTab
                      buoiId={buoi.id}
                      onDaSua={setSuaDiemDanh}
                      onDaLuu={daLuuDiemDanh}
                    />
                  ),
                },
                {
                  key: 'ket-qua',
                  label: 'Kết quả buổi học',
                  disabled: buoi.trangThai !== 'DaHoc',
                  children: (
                    <KetQuaTab
                      buoiId={buoi.id}
                      lanTai={lanTai}
                      onDaSua={setSuaKetQua}
                      onDaLuu={taiLai}
                    />
                  ),
                },
              ]}
            />
          </Card>
        )}
      </Spin>
    </Space>
  );
};
