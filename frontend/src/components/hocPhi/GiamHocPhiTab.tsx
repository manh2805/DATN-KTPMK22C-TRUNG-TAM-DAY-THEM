import React, { useCallback, useState } from 'react';
import {
  Button,
  Checkbox,
  DatePicker,
  message,
  Popconfirm,
  Space,
  Table,
  Tag,
  Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { PlusOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import { showApiError } from '../../api/client';
import { dungGiamHocPhi, layGiamHocPhi } from '../../api/hocPhiApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiGiamHocPhiDto } from '../../types/api';
import { formatDateVN, toApiDate } from '../../utils/format';
import { NHAN_LOAI_GIAM } from '../../utils/nhanHocPhi';
import { BangRong } from '../BangRong';
import { ThemGiamModal } from './ThemGiamModal';

const { Text } = Typography;

interface GiamHocPhiTabProps {
  coSoId: number;
  duocDuyet: boolean;
}

/** Khuyến học, miễn học phí theo từng môn do quản lý cơ sở duyệt (UC10, bước 1a) */
export const GiamHocPhiTab: React.FC<GiamHocPhiTabProps> = ({ coSoId, duocDuyet }) => {
  const [caDaDung, setCaDaDung] = useState(false);
  const [dangThem, setDangThem] = useState(false);
  const [ngayDung, setNgayDung] = useState(dayjs());
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layGiamHocPhi(coSoId, !caDaDung), [coSoId, caDaDung]),
  );

  const dung = async (giam: ApiGiamHocPhiDto) => {
    try {
      await dungGiamHocPhi(giam.id, toApiDate(ngayDung));
      message.success(`Đã dừng khoản giảm của ${giam.hoTen}.`);
      taiLai();
    } catch (err) {
      showApiError(err);
    }
  };

  const cot: ColumnsType<ApiGiamHocPhiDto> = [
    {
      title: 'Học sinh',
      key: 'hocSinh',
      width: 180,
      render: (_, g) => (
        <>
          <Text strong>{g.hoTen}</Text>
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {g.maHs}
            </Text>
          </div>
        </>
      ),
    },
    { title: 'Môn', dataIndex: 'tenMon', width: 110 },
    {
      title: 'Mức giảm',
      key: 'muc',
      width: 140,
      render: (_, g) => (
        <Tag color={g.loai === 'MienHocPhi' ? 'purple' : 'blue'}>
          {NHAN_LOAI_GIAM[g.loai]}
          {g.loai === 'KhuyenHoc' ? ` ${g.phanTram}%` : ''}
        </Tag>
      ),
    },
    { title: 'Lý do', dataIndex: 'lyDo', width: 180 },
    {
      title: 'Thời gian',
      key: 'thoiGian',
      width: 190,
      render: (_, g) =>
        g.denNgay
          ? `${formatDateVN(g.tuNgay)} đến ${formatDateVN(g.denNgay)}`
          : `Từ ${formatDateVN(g.tuNgay)}`,
    },
    { title: 'Người duyệt', dataIndex: 'nguoiDuyet', width: 130 },
    ...(duocDuyet
      ? [
          {
            title: '',
            key: 'dung',
            width: 70,
            render: (_: unknown, g: ApiGiamHocPhiDto) =>
              !g.denNgay || g.denNgay >= toApiDate() ? (
                <Popconfirm
                  title="Ngày cuối cùng còn được giảm"
                  description={
                    <DatePicker
                      format="DD/MM/YYYY"
                      allowClear={false}
                      value={ngayDung}
                      onChange={(d) => setNgayDung(d ?? dayjs())}
                    />
                  }
                  okText="Dừng giảm"
                  cancelText="Thôi"
                  onConfirm={() => dung(g)}
                >
                  <Button size="small">Dừng</Button>
                </Popconfirm>
              ) : null,
          },
        ]
      : []),
  ];

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap>
        {duocDuyet && (
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setDangThem(true)}>
            Thêm khoản giảm
          </Button>
        )}
        <Checkbox checked={caDaDung} onChange={(e) => setCaDaDung(e.target.checked)}>
          Hiện cả khoản đã dừng
        </Checkbox>
      </Space>
      <Text type="secondary">
        Khoản giảm được tính vào các phiếu phát hành sau đó, phiếu đã phát hành không đổi.
      </Text>
      <Table
        rowKey="id"
        size="small"
        loading={dangTai}
        dataSource={duLieu ?? []}
        columns={cot}
        scroll={{ x: 930 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text="Chưa có học sinh nào được giảm học phí."
              onRetry={taiLai}
            />
          ),
        }}
      />
      {dangThem && (
        <ThemGiamModal
          coSoId={coSoId}
          onDong={() => setDangThem(false)}
          onDaThem={() => {
            setDangThem(false);
            taiLai();
          }}
        />
      )}
    </Space>
  );
};
