import React from 'react';
import { Card, Tabs, Typography } from 'antd';
import { CongNoTab } from '../components/hocPhi/CongNoTab';
import { QuyetToanTab } from '../components/hocPhi/QuyetToanTab';
import { useAuth } from '../context/useAuth';

const { Title } = Typography;

/** Màn hình Thu học phí: thu tiền, theo dõi nợ, quyết toán khi nghỉ hẳn (UC11) */
export const ThuHocPhiPage: React.FC = () => {
  const { session } = useAuth();
  const coSoId = Number(session?.currentCampusId);
  const laKeToan = Boolean(session?.roles.includes('Ketoan'));

  return (
    <Card size="small">
      <Title level={4} style={{ margin: 0 }}>
        Thu học phí
      </Title>
      <Tabs
        destroyOnHidden
        items={[
          {
            key: 'congNo',
            label: 'Học sinh còn nợ',
            children: <CongNoTab key={coSoId} coSoId={coSoId} laKeToan={laKeToan} />,
          },
          {
            key: 'quyetToan',
            label: 'Quyết toán nghỉ hẳn',
            children: <QuyetToanTab key={coSoId} coSoId={coSoId} laKeToan={laKeToan} />,
          },
        ]}
      />
    </Card>
  );
};
