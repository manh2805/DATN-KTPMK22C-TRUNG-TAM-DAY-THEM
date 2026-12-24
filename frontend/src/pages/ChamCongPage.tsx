import React, { useState } from 'react';
import { Card, DatePicker, Tabs, Typography } from 'antd';
import dayjs from 'dayjs';
import { CongThangTab } from '../components/luong/CongThangTab';
import { MucLuongTab } from '../components/luong/MucLuongTab';
import { useAuth } from '../context/useAuth';

const { Title, Text } = Typography;

/** Màn hình Chấm công: công trong tháng (UC15), mức lương của từng người (UC16) */
export const ChamCongPage: React.FC = () => {
  const { session } = useAuth();
  // Công thường được duyệt vào đầu tháng sau nên mở sẵn tháng trước
  const [thang, setThang] = useState(dayjs().startOf('month').subtract(1, 'month'));
  const coSoId = Number(session?.currentCampusId);
  const laQuanLyCoSo = Boolean(session?.roles.includes('QLcs'));
  const khoa = `${coSoId}-${thang.format('YYYY-MM')}`;

  return (
    <Card size="small">
      <Title level={4} style={{ margin: 0 }}>
        Chấm công
      </Title>
      <Text type="secondary">
        Công lấy từ các buổi đã điểm danh và phân công của lớp. Hôm có người dạy thay thì tính cho
        người dạy thay.
      </Text>
      <div>
        <DatePicker
          picker="month"
          format="[Tháng] MM/YYYY"
          allowClear={false}
          style={{ width: 170, marginTop: 12 }}
          disabledDate={(d) => d.isAfter(dayjs(), 'month')}
          value={thang}
          onChange={(d) => d && setThang(d.startOf('month'))}
        />
      </div>
      <Tabs
        destroyOnHidden
        items={[
          {
            key: 'cong',
            label: 'Công trong tháng',
            children: (
              <CongThangTab key={khoa} coSoId={coSoId} thang={thang} laQuanLyCoSo={laQuanLyCoSo} />
            ),
          },
          {
            key: 'muc',
            label: 'Mức lương',
            children: (
              <MucLuongTab key={khoa} coSoId={coSoId} thang={thang} duocSua={laQuanLyCoSo} />
            ),
          },
        ]}
      />
    </Card>
  );
};
