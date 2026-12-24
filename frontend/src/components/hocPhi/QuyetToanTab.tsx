import React, { useCallback, useState } from 'react';
import { Alert, Button, Descriptions, message, Modal, Table, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { showApiError } from '../../api/client';
import { layChoQuyetToan, quyetToan } from '../../api/hocPhiApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiQuyetToanDto } from '../../types/api';
import { formatCurrencyVND, formatDateVN } from '../../utils/format';
import { BangRong } from '../BangRong';

const { Text } = Typography;

/** Câu kết luận sau khi trừ nợ vào tiền hoàn và tiền cọc */
function ghiKetLuan(q: ApiQuyetToanDto): string {
  if (q.traPhuHuynh > 0) return `Trả phụ huynh ${formatCurrencyVND(q.traPhuHuynh)}`;
  if (q.conPhaiNop > 0) return `Phụ huynh còn phải nộp ${formatCurrencyVND(q.conPhaiNop)}`;
  return 'Vừa đủ, không phải trả lại';
}

interface QuyetToanTabProps {
  coSoId: number;
  laKeToan: boolean;
}

/** Quyết toán cho học sinh đã nghỉ hẳn: hoàn buổi chưa học, trả cọc, trừ nợ (UC11) */
export const QuyetToanTab: React.FC<QuyetToanTabProps> = ({ coSoId, laKeToan }) => {
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layChoQuyetToan(coSoId), [coSoId]),
  );
  const [dangXem, setDangXem] = useState<ApiQuyetToanDto | null>(null);
  const [dangLuu, setDangLuu] = useState(false);

  const luu = async (q: ApiQuyetToanDto) => {
    setDangLuu(true);
    try {
      const kq = await quyetToan(q.hocSinhId);
      message.success(`Đã quyết toán cho ${q.hoTen}. ${ghiKetLuan(kq)}.`);
      setDangXem(null);
      taiLai();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  const cotTien = (title: string, dataIndex: 'tongHoan' | 'tienCoc' | 'tongNo') => ({
    title,
    dataIndex,
    width: 115,
    align: 'right' as const,
    render: (soTien: number) => formatCurrencyVND(soTien),
  });

  const cot: ColumnsType<ApiQuyetToanDto> = [
    {
      title: 'Học sinh',
      key: 'hocSinh',
      width: 180,
      render: (_, q) => (
        <>
          <Text strong>{q.hoTen}</Text>
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {q.maHs} · Nghỉ từ {formatDateVN(q.ngayNghi)}
            </Text>
          </div>
        </>
      ),
    },
    cotTien('Học phí hoàn', 'tongHoan'),
    cotTien('Tiền cọc', 'tienCoc'),
    cotTien('Còn nợ', 'tongNo'),
    { title: 'Kết quả', key: 'ketQua', width: 230, render: (_, q) => ghiKetLuan(q) },
    {
      title: '',
      key: 'mo',
      width: 105,
      render: (_, q) => (
        <Button size="small" onClick={() => setDangXem(q)}>
          {laKeToan ? 'Quyết toán' : 'Xem'}
        </Button>
      ),
    },
  ];

  return (
    <>
      <Text type="secondary">
        Học sinh đã nghỉ hẳn mà chưa quyết toán. Nợ được trừ vào học phí hoàn trước, còn thiếu mới
        trừ vào tiền cọc.
      </Text>
      <Table
        rowKey="hocSinhId"
        size="small"
        style={{ marginTop: 12 }}
        loading={dangTai}
        dataSource={duLieu ?? []}
        columns={cot}
        scroll={{ x: 860 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text="Không có học sinh nào chờ quyết toán."
              onRetry={taiLai}
            />
          ),
        }}
      />
      {dangXem && (
        <Modal
          open
          title={`Quyết toán: ${dangXem.hoTen} (${dangXem.maHs})`}
          okText="Xác nhận quyết toán"
          cancelText="Đóng"
          confirmLoading={dangLuu}
          footer={laKeToan ? undefined : null}
          onOk={() => void luu(dangXem)}
          onCancel={() => setDangXem(null)}
        >
          <Descriptions
            column={1}
            size="small"
            bordered
            items={[
              { key: 'ngay', label: 'Nghỉ hẳn từ', children: formatDateVN(dangXem.ngayNghi) },
              ...dangXem.khoanHoan.map((k) => ({
                key: `${k.tenMon}-${k.tenLop}`,
                label: `Hoàn ${k.tenMon}, lớp ${k.tenLop}`,
                children: `${k.soBuoi} buổi x ${formatCurrencyVND(k.donGia)} = ${formatCurrencyVND(k.soTien)}`,
              })),
              {
                key: 'tongHoan',
                label: 'Tổng học phí hoàn',
                children: formatCurrencyVND(dangXem.tongHoan),
              },
              { key: 'coc', label: 'Tiền cọc', children: formatCurrencyVND(dangXem.tienCoc) },
              { key: 'no', label: 'Còn nợ', children: formatCurrencyVND(dangXem.tongNo) },
            ]}
          />
          <Alert
            style={{ marginTop: 12 }}
            type={dangXem.conPhaiNop > 0 ? 'warning' : 'success'}
            showIcon
            title={ghiKetLuan(dangXem)}
          />
          {dangXem.luuY && (
            <Alert style={{ marginTop: 12 }} type="warning" showIcon title={dangXem.luuY} />
          )}
        </Modal>
      )}
    </>
  );
};
