import React, { useState } from 'react';
import { Card, DatePicker, Tabs, Typography } from 'antd';
import dayjs from 'dayjs';
import { GiamHocPhiTab } from '../components/hocPhi/GiamHocPhiTab';
import { HocDuoiTab } from '../components/hocPhi/HocDuoiTab';
import { PhieuThangTab } from '../components/hocPhi/PhieuThangTab';
import { useAuth } from '../context/useAuth';

const { Title, Text } = Typography;

/** Màn hình Phiếu học phí: phiếu tháng, học đuổi, giảm học phí (UC10) */
export const PhieuHocPhiPage: React.FC = () => {
  const { session } = useAuth();
  const [thang, setThang] = useState(dayjs());
  const coSoId = Number(session?.currentCampusId);
  const laKeToan = Boolean(session?.roles.includes('Ketoan'));
  const laQuanLyCoSo = Boolean(session?.roles.includes('QLcs'));

  return (
    <Card size="small">
      <Title level={4} style={{ margin: 0 }}>
        Phiếu học phí
      </Title>
      <Text type="secondary">
        Nộp sau hạn thì phiếu của tháng đó không được giảm khuyến học. Nợ tháng trước chỉ để nhắc,
        không cộng vào phiếu mới.
      </Text>
      <Tabs
        destroyOnHidden
        items={[
          {
            key: 'phieu',
            label: 'Phiếu trong tháng',
            children: (
              <>
                <DatePicker
                  picker="month"
                  format="[Tháng] MM/YYYY"
                  allowClear={false}
                  style={{ width: 170, marginBottom: 14 }}
                  value={thang}
                  onChange={(d) => setThang(d ?? dayjs())}
                />
                {/* Đổi tháng hoặc cơ sở thì bỏ các lựa chọn, bộ lọc của tháng cũ */}
                <PhieuThangTab
                  key={`${coSoId}-${thang.format('YYYY-MM')}`}
                  coSoId={coSoId}
                  thang={thang.month() + 1}
                  nam={thang.year()}
                  laKeToan={laKeToan}
                />
              </>
            ),
          },
          {
            key: 'hocDuoi',
            label: 'Học đuổi',
            children: <HocDuoiTab coSoId={coSoId} laKeToan={laKeToan} />,
          },
          {
            key: 'giam',
            label: 'Giảm học phí',
            children: <GiamHocPhiTab coSoId={coSoId} duocDuyet={laQuanLyCoSo} />,
          },
        ]}
      />
    </Card>
  );
};
