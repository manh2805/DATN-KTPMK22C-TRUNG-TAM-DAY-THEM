import React from 'react';
import { Card, DatePicker, Tabs, Typography, type TabsProps } from 'antd';
import dayjs from 'dayjs';
import { useSearchParams } from 'react-router';
import { CanChuYTab } from '../components/baoCao/CanChuYTab';
import { CoSoTab } from '../components/baoCao/CoSoTab';
import { HocSinhTab } from '../components/baoCao/HocSinhTab';
import { LopTab } from '../components/baoCao/LopTab';
import { TrungTamTab } from '../components/baoCao/TrungTamTab';
import { useAuth } from '../context/useAuth';

const { Title } = Typography;

/**
 * Màn hình Báo cáo học tập (UC13).
 * Tab, lớp, học sinh và tháng đang xem nằm trên đường dẫn nên bấm Quay lại được.
 */
export const BaoCaoHocTapPage: React.FC = () => {
  const { session, switchCampus } = useAuth();
  const [thamSo, setThamSo] = useSearchParams();
  const campusId = session?.currentCampusId ?? '';
  const coSoId = Number(campusId);
  const laQuanLyTrungTam = Boolean(session?.roles.includes('QLtt'));
  const laQuanLy = laQuanLyTrungTam || Boolean(session?.roles.includes('QLcs'));

  const thangChon = dayjs(thamSo.get('thang') ?? undefined);
  const ky = { thang: thangChon.month() + 1, nam: thangChon.year() };

  /** Đổi vài mục trên đường dẫn, giữ nguyên các mục còn lại */
  const doi = (moi: Record<string, string>) =>
    setThamSo((cu) => ({ ...Object.fromEntries(cu), ...moi }));
  const xemLop = (id: number) => doi({ xem: 'lop', lop: String(id) });
  const xemHocSinh = (id: number) => doi({ xem: 'hocSinh', hocSinh: String(id) });

  const cacTab: NonNullable<TabsProps['items']> = [];
  if (laQuanLyTrungTam) {
    cacTab.push({
      key: 'trungTam',
      label: 'Các cơ sở',
      children: (
        <TrungTamTab
          {...ky}
          onXemCoSo={(id) => {
            switchCampus(String(id));
            doi({ xem: 'coSo' });
          }}
        />
      ),
    });
  }
  if (laQuanLy) {
    cacTab.push({
      key: 'coSo',
      label: 'Cơ sở đang chọn',
      children: <CoSoTab coSoId={coSoId} {...ky} onXemLop={xemLop} />,
    });
  }
  cacTab.push(
    {
      key: 'lop',
      label: 'Theo lớp',
      children: (
        <LopTab
          campusId={campusId}
          lopId={thamSo.get('lop')}
          {...ky}
          onChonLop={xemLop}
          onXemHocSinh={xemHocSinh}
        />
      ),
    },
    {
      key: 'hocSinh',
      label: 'Theo học sinh',
      children: (
        <HocSinhTab
          coSoId={coSoId}
          hocSinhId={Number(thamSo.get('hocSinh')) || null}
          {...ky}
          onChonHocSinh={xemHocSinh}
        />
      ),
    },
    {
      key: 'canChuY',
      label: 'Học sinh cần chú ý',
      children: <CanChuYTab coSoId={coSoId} {...ky} onXemHocSinh={xemHocSinh} />,
    },
  );
  const tabMo = cacTab.find((t) => t.key === thamSo.get('xem'))?.key ?? cacTab[0].key;

  return (
    <Card size="small">
      <Title level={4} style={{ margin: 0 }}>
        Báo cáo học tập
      </Title>
      <DatePicker
        picker="month"
        format="[Tháng] MM/YYYY"
        allowClear={false}
        style={{ width: 170, marginTop: 12 }}
        value={thangChon}
        onChange={(d) => doi({ thang: (d ?? dayjs()).format('YYYY-MM') })}
      />
      <Tabs destroyOnHidden activeKey={tabMo} onChange={(xem) => doi({ xem })} items={cacTab} />
    </Card>
  );
};
