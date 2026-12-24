import React from 'react';
import { Alert, Space, Tag, Typography } from 'antd';
import type { ApiKyLuongDto } from '../../types/api';
import { formatDateVN } from '../../utils/format';
import { MAU_KY_LUONG, NHAN_KY_LUONG } from '../../utils/nhanLuong';

const { Text } = Typography;

interface ThongTinKyProps {
  ky: ApiKyLuongDto;
  children?: React.ReactNode;
}

/** Trạng thái kỳ lương, ai duyệt, ai chốt và các nút thao tác với kỳ */
export const ThongTinKy: React.FC<ThongTinKyProps> = ({ ky, children }) => (
  <Space orientation="vertical" size={8} style={{ width: '100%' }}>
    <Space wrap>
      <Tag color={MAU_KY_LUONG[ky.trangThai]}>{NHAN_KY_LUONG[ky.trangThai]}</Tag>
      {ky.ngayDuyet && (
        <Text type="secondary">
          {ky.nguoiDuyet} duyệt công ngày {formatDateVN(new Date(ky.ngayDuyet))}
        </Text>
      )}
      {ky.ngayChot && (
        <Text type="secondary">
          {ky.nguoiChot} chốt lương ngày {formatDateVN(new Date(ky.ngayChot))}
        </Text>
      )}
      {children}
    </Space>
    {ky.lyDoMoLai && (
      <Alert type="warning" showIcon title={`Kỳ này được mở lại để sửa: ${ky.lyDoMoLai}`} />
    )}
    {ky.soCongPhatSinh > 0 && (
      <Alert
        type="warning"
        showIcon
        title={`Có ${ky.soCongPhatSinh} buổi công mới sau khi duyệt, chưa tính vào kỳ này. Muốn tính thì trả công về rồi duyệt lại.`}
      />
    )}
  </Space>
);
