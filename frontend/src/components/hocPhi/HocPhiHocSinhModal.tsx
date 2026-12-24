import React, { useCallback, useState } from 'react';
import { Button, Descriptions, Modal, Space, Spin, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { fromApiStudentStatus } from '../../api/hoSoHocSinhApi';
import { layHocPhiHocSinh } from '../../api/hocPhiApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiPhieuHocPhiDto } from '../../types/api';
import { formatCurrencyVND, formatDateVN } from '../../utils/format';
import { ghiTenPhieu, MAU_TRANG_THAI_PHIEU, NHAN_TRANG_THAI_PHIEU } from '../../utils/nhanHocPhi';
import { ghiLienHe } from '../../utils/nhanHocTap';
import { LoadError } from '../BangRong';
import { PhieuModal } from './PhieuModal';
import { ThuTienModal } from './ThuTienModal';

const { Text } = Typography;

interface HocPhiHocSinhModalProps {
  hocSinhId: number;
  laKeToan: boolean;
  onDong: () => void;
  onDaDoi: () => void; // Thu tiền hoặc sửa phiếu xong, danh sách nợ cần tải lại
}

/** Mọi phiếu của một học sinh, thu tiền từng phiếu (UC11) */
export const HocPhiHocSinhModal: React.FC<HocPhiHocSinhModalProps> = ({
  hocSinhId,
  laKeToan,
  onDong,
  onDaDoi,
}) => {
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layHocPhiHocSinh(hocSinhId), [hocSinhId]),
  );
  const [phieuThu, setPhieuThu] = useState<ApiPhieuHocPhiDto | null>(null);
  const [phieuXem, setPhieuXem] = useState<number | null>(null);

  const taiLaiHet = () => {
    taiLai();
    onDaDoi();
  };

  const cot: ColumnsType<ApiPhieuHocPhiDto> = [
    {
      title: 'Phiếu',
      key: 'phieu',
      width: 180,
      render: (_, p) => (
        <>
          {ghiTenPhieu(p)}
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              Hạn {formatDateVN(p.hanNop)}
            </Text>
          </div>
        </>
      ),
    },
    {
      title: 'Phải nộp',
      key: 'tongTien',
      width: 110,
      align: 'right',
      render: (_, p) => formatCurrencyVND(p.tongTien),
    },
    {
      title: 'Còn nợ',
      key: 'conNo',
      width: 110,
      align: 'right',
      render: (_, p) =>
        p.conNo > 0 ? <Text type="danger">{formatCurrencyVND(p.conNo)}</Text> : '0đ',
    },
    {
      title: 'Trạng thái',
      key: 'trangThai',
      width: 125,
      render: (_, p) => (
        <Tag color={MAU_TRANG_THAI_PHIEU[p.trangThai]}>{NHAN_TRANG_THAI_PHIEU[p.trangThai]}</Tag>
      ),
    },
    {
      title: '',
      key: 'thaoTac',
      width: 150,
      render: (_, p) => (
        <Space>
          <Button size="small" onClick={() => setPhieuXem(p.id)}>
            Xem
          </Button>
          {laKeToan && p.trangThai !== 'DaNop' && (
            <Button size="small" type="primary" onClick={() => setPhieuThu(p)}>
              Thu tiền
            </Button>
          )}
        </Space>
      ),
    },
  ];

  return (
    <Modal
      open
      title={duLieu ? `Học phí của ${duLieu.hoTen} (${duLieu.maHs})` : 'Học phí của học sinh'}
      width={760}
      footer={null}
      onCancel={onDong}
    >
      {loi && <LoadError error={loi} onRetry={taiLai} />}
      {!duLieu && !loi && <Spin style={{ display: 'block', margin: 40 }} />}
      {duLieu && (
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <Descriptions
            size="small"
            column={{ xs: 1, sm: 3 }}
            items={[
              {
                key: 'trangThai',
                label: 'Trạng thái',
                children: fromApiStudentStatus(duLieu.trangThai),
              },
              { key: 'tongNo', label: 'Tổng nợ', children: formatCurrencyVND(duLieu.tongNo) },
              {
                key: 'tienCoc',
                label: 'Tiền cọc đang giữ',
                children: duLieu.tienCoc === null ? 'Không có' : formatCurrencyVND(duLieu.tienCoc),
              },
              {
                key: 'phuHuynh',
                label: 'Phụ huynh',
                span: 'filled',
                children: duLieu.phuHuynh.map(ghiLienHe).join('; ') || 'Chưa có',
              },
            ]}
          />
          <Table
            rowKey="id"
            size="small"
            loading={dangTai}
            dataSource={duLieu.phieu}
            columns={cot}
            scroll={{ x: 675 }}
            pagination={{ pageSize: 10, hideOnSinglePage: true, showSizeChanger: false }}
            locale={{ emptyText: 'Học sinh chưa có phiếu học phí nào.' }}
          />
        </Space>
      )}
      {phieuThu && (
        <ThuTienModal
          phieu={phieuThu}
          onDong={() => setPhieuThu(null)}
          onDaThu={() => {
            setPhieuThu(null);
            taiLaiHet();
          }}
        />
      )}
      {phieuXem !== null && (
        <PhieuModal phieuId={phieuXem} onDong={() => setPhieuXem(null)} onDaSua={taiLaiHet} />
      )}
    </Modal>
  );
};
