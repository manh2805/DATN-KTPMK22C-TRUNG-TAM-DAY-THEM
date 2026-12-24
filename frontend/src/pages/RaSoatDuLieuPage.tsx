import React from 'react';
import { Card, Tabs, Typography } from 'antd';
import { CanhBaoTab } from '../components/raSoat/CanhBaoTab';
import { ViecCanXemTab } from '../components/raSoat/ViecCanXemTab';
import { useAuth } from '../context/useAuth';

const { Title } = Typography;

/** Màn hình Rà soát dữ liệu nhập thiếu (UC12) */
export const RaSoatDuLieuPage: React.FC = () => {
  const { session } = useAuth();
  const coSoId = Number(session?.currentCampusId);
  const laQuanLyCoSo = Boolean(session?.roles.includes('QLcs'));

  return (
    <Card size="small">
      <Title level={4} style={{ margin: 0 }}>
        Rà soát dữ liệu nhập thiếu
      </Title>
      {laQuanLyCoSo ? (
        <Tabs
          items={[
            {
              key: 'canhBao',
              label: 'Dữ liệu còn thiếu',
              children: <CanhBaoTab key={coSoId} coSoId={coSoId} />,
            },
            {
              key: 'viecCanXem',
              label: 'Việc quản lý cần xem',
              children: <ViecCanXemTab coSoId={coSoId} />,
            },
          ]}
        />
      ) : (
        <div style={{ marginTop: 12 }}>
          <CanhBaoTab key={coSoId} coSoId={coSoId} />
        </div>
      )}
    </Card>
  );
};
