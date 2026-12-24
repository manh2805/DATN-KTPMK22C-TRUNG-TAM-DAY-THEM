import React, { useState } from 'react';
import { Card, DatePicker, Tabs, Typography } from 'antd';
import dayjs from 'dayjs';
import { BangLuongTab } from '../components/luong/BangLuongTab';
import { TongHopLuongTab } from '../components/luong/TongHopLuongTab';
import { useAuth } from '../context/useAuth';

const { Title, Text } = Typography;

/** Màn hình Bảng lương tháng (UC16) */
export const BangLuongPage: React.FC = () => {
  const { session, currentCampus } = useAuth();
  const [thang, setThang] = useState(dayjs().startOf('month').subtract(1, 'month'));
  const coSoId = Number(session?.currentCampusId);
  const laQuanLyTrungTam = Boolean(session?.roles.includes('QLtt'));
  const ky = { thang: thang.month() + 1, nam: thang.year() };

  const bangLuong = (
    <BangLuongTab
      key={`${coSoId}-${thang.format('YYYY-MM')}`}
      coSoId={coSoId}
      {...ky}
      laKeToan={Boolean(session?.roles.includes('Ketoan'))}
      laQuanLyTrungTam={laQuanLyTrungTam}
    />
  );

  return (
    <Card size="small">
      <Title level={4} style={{ margin: 0 }}>
        Bảng lương tháng
      </Title>
      <Text type="secondary">
        Lương bằng số buổi được tính nhân mức lương một buổi ở từng lớp, rồi cộng trừ khoản điều
        chỉnh.
      </Text>
      <div>
        <DatePicker
          picker="month"
          format="[Tháng] MM/YYYY"
          allowClear={false}
          style={{ width: 170, margin: '12px 0' }}
          disabledDate={(d) => d.isAfter(dayjs(), 'month')}
          value={thang}
          onChange={(d) => d && setThang(d.startOf('month'))}
        />
      </div>
      {laQuanLyTrungTam ? (
        <Tabs
          destroyOnHidden
          items={[
            { key: 'tongHop', label: 'Toàn trung tâm', children: <TongHopLuongTab {...ky} /> },
            { key: 'coSo', label: currentCampus?.name ?? 'Cơ sở đang chọn', children: bangLuong },
          ]}
        />
      ) : (
        bangLuong
      )}
    </Card>
  );
};
