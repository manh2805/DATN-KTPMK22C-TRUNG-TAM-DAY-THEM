import React, { useCallback, useState } from 'react';
import { Alert, Button, message, Modal, Space, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import dayjs from 'dayjs';
import { showApiError } from '../../api/client';
import { phatHanhPhieuThang, xemTruocPhieuThang } from '../../api/hocPhiApi';
import { useAuth } from '../../context/useAuth';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiPhieuHocPhiDto } from '../../types/api';
import { formatCurrencyVND } from '../../utils/format';
import { BangRong } from '../BangRong';
import { NoiDungPhieu } from './NoiDungPhieu';

const { Text } = Typography;

interface LapPhieuThangModalProps {
  coSoId: number;
  thang: number;
  nam: number;
  onDong: () => void;
  onDaPhatHanh: () => void;
}

/** Tính thử phiếu của tháng để kế toán kiểm tra, rồi phát hành (UC10) */
export const LapPhieuThangModal: React.FC<LapPhieuThangModalProps> = ({
  coSoId,
  thang,
  nam,
  onDong,
  onDaPhatHanh,
}) => {
  const { currentCampus } = useAuth();
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => xemTruocPhieuThang(coSoId, thang, nam), [coSoId, thang, nam]),
  );
  const [boChon, setBoChon] = useState<number[]>([]); // Các em kế toán bỏ ra, chưa phát hành
  const [dangLuu, setDangLuu] = useState(false);

  const dsPhieu = duLieu ?? [];
  const daChon = dsPhieu.filter((p) => !boChon.includes(p.hocSinhId));
  const tongTien = daChon.reduce((tong, p) => tong + p.tongTien, 0);
  const chuaDenThang = dayjs(new Date(nam, thang - 1, 1)).isAfter(dayjs());

  const phatHanh = async () => {
    setDangLuu(true);
    try {
      const soPhieu = await phatHanhPhieuThang(
        coSoId,
        thang,
        nam,
        boChon.length > 0 ? daChon.map((p) => p.hocSinhId) : undefined,
      );
      message.success(`Đã phát hành ${soPhieu} phiếu tháng ${thang}/${nam}.`);
      onDaPhatHanh();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  const cot: ColumnsType<ApiPhieuHocPhiDto> = [
    {
      title: 'Học sinh',
      key: 'hocSinh',
      width: 200,
      render: (_, p) => (
        <>
          <Text strong>{p.hoTen}</Text>
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {p.maHs} · Khối {p.khoi}
            </Text>
          </div>
          {p.id !== 0 && <Tag color="cyan">Thêm môn vào phiếu đã có</Tag>}
        </>
      ),
    },
    {
      title: 'Các môn',
      key: 'mon',
      width: 260,
      render: (_, p) => p.chiTiet.map((c) => `${c.tenMon} ${c.soBuoi} buổi`).join(', '),
    },
    {
      title: 'Tiền phiếu',
      key: 'tongTien',
      width: 120,
      align: 'right',
      render: (_, p) => <Text strong>{formatCurrencyVND(p.tongTien)}</Text>,
    },
    {
      title: 'Nợ tháng trước',
      key: 'no',
      width: 130,
      align: 'right',
      render: (_, p) =>
        p.noThangTruoc > 0 ? (
          <Text type="danger">{formatCurrencyVND(p.noThangTruoc)}</Text>
        ) : (
          <Text type="secondary">Không</Text>
        ),
    },
  ];

  return (
    <Modal
      open
      title={`Tạo phiếu học phí tháng ${thang}/${nam}`}
      width={860}
      onCancel={onDong}
      footer={
        <Space wrap>
          <Text type="secondary">Tổng tiền: {formatCurrencyVND(tongTien)}</Text>
          <Button onClick={onDong}>Đóng</Button>
          <Button
            type="primary"
            loading={dangLuu}
            disabled={chuaDenThang || dangTai || daChon.length === 0}
            onClick={() => void phatHanh()}
          >
            Phát hành {daChon.length} phiếu
          </Button>
        </Space>
      }
    >
      <Space orientation="vertical" size={10} style={{ width: '100%' }}>
        {chuaDenThang ? (
          <Alert
            type="info"
            showIcon
            title="Chưa đến tháng này nên chỉ xem trước, chưa phát hành được."
          />
        ) : (
          <Text type="secondary">
            Đây là số tiền tính thử, chưa lưu. Bấm dấu cộng để xem từng phiếu, bỏ chọn em nào chưa
            muốn phát hành.
          </Text>
        )}
        <Table
          rowKey="hocSinhId"
          size="small"
          loading={dangTai}
          dataSource={dsPhieu}
          columns={cot}
          scroll={{ x: 780 }}
          pagination={{ pageSize: 10, showSizeChanger: false }}
          rowSelection={{
            selectedRowKeys: daChon.map((p) => p.hocSinhId),
            onChange: (ids) =>
              setBoChon(dsPhieu.map((p) => p.hocSinhId).filter((id) => !ids.includes(id))),
          }}
          expandable={{
            expandedRowRender: (p) => <NoiDungPhieu phieu={p} coSo={currentCampus} />,
          }}
          locale={{
            emptyText: (
              <BangRong
                loading={dangTai}
                error={loi}
                text="Mọi học sinh có buổi học trong tháng đều đã có phiếu."
                onRetry={taiLai}
              />
            ),
          }}
        />
      </Space>
    </Modal>
  );
};
