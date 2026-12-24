import React, { useCallback, useState } from 'react';
import { Button, Form, InputNumber, message, Modal, Space, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { applyServerErrorsToForm } from '../../api/client';
import { lapPhieuHocDuoi, layHocDuoiHocPhi } from '../../api/hocPhiApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiHocDuoiHocPhiDto } from '../../types/api';
import { formatDateVN } from '../../utils/format';
import { BangRong } from '../BangRong';
import { PhieuModal } from './PhieuModal';
import { TinhLaiHocDuoiModal } from './TinhLaiHocDuoiModal';

const { Text } = Typography;

interface LapPhieuHocDuoiModalProps {
  em: ApiHocDuoiHocPhiDto;
  onDong: () => void;
  onDaLap: (phieuId: number) => void;
}

/** Nhập số buổi ước lượng để lập phiếu thu trước */
const LapPhieuHocDuoiModal: React.FC<LapPhieuHocDuoiModalProps> = ({ em, onDong, onDaLap }) => {
  const [form] = Form.useForm<{ soBuoi: number }>();
  const [dangLuu, setDangLuu] = useState(false);

  const luu = async (v: { soBuoi: number }) => {
    setDangLuu(true);
    try {
      const phieu = await lapPhieuHocDuoi(em.hocSinhId, em.lopHocId, v.soBuoi);
      message.success(`Đã lập phiếu ${phieu.soPhieu}.`);
      onDaLap(phieu.id);
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal
      open
      title={`Lập phiếu học đuổi: ${em.hoTen}`}
      okText="Lập phiếu"
      cancelText="Đóng"
      confirmLoading={dangLuu}
      onOk={form.submit}
      onCancel={onDong}
    >
      <p>
        Môn {em.tenMon}, lớp {em.tenLop}. Giá một buổi tính theo số em đang ở lớp học đuổi. Khi em
        học đuổi xong, phiếu được tính lại theo số buổi đã học.
      </p>
      <Form form={form} layout="vertical" onFinish={(v) => void luu(v)}>
        <Form.Item
          name="soBuoi"
          label="Số buổi dự kiến"
          rules={[{ required: true, message: 'Nhập số buổi dự kiến' }]}
        >
          <InputNumber min={1} max={100} precision={0} style={{ width: '100%' }} />
        </Form.Item>
      </Form>
    </Modal>
  );
};

interface HocDuoiTabProps {
  coSoId: number;
  laKeToan: boolean;
}

/** Học sinh ở lớp học đuổi: lập phiếu thu trước, tính lại khi học xong (UC10) */
export const HocDuoiTab: React.FC<HocDuoiTabProps> = ({ coSoId, laKeToan }) => {
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layHocDuoiHocPhi(coSoId), [coSoId]),
  );
  const [emLapPhieu, setEmLapPhieu] = useState<ApiHocDuoiHocPhiDto | null>(null);
  const [emTinhLai, setEmTinhLai] = useState<{ phieuId: number; lopHocId: number } | null>(null);
  const [phieuXem, setPhieuXem] = useState<number | null>(null);

  const cot: ColumnsType<ApiHocDuoiHocPhiDto> = [
    {
      title: 'Học sinh',
      key: 'hocSinh',
      width: 180,
      render: (_, em) => (
        <>
          <Text strong>{em.hoTen}</Text>
          <div>
            <Text type="secondary" style={{ fontSize: 12 }}>
              {em.maHs}
            </Text>
          </div>
        </>
      ),
    },
    {
      title: 'Lớp học đuổi',
      key: 'lop',
      width: 150,
      render: (_, em) => `${em.tenLop} · ${em.tenMon}`,
    },
    {
      title: 'Bắt đầu',
      key: 'ngayBatDau',
      width: 105,
      render: (_, em) => formatDateVN(em.ngayBatDau),
    },
    { title: 'Buổi có mặt', dataIndex: 'soBuoiCoMat', width: 100, align: 'right' },
    {
      title: 'Tình trạng',
      key: 'tinhTrang',
      width: 110,
      render: (_, em) =>
        em.daHocXong ? <Tag color="green">Đã học xong</Tag> : <Tag color="blue">Đang học</Tag>,
    },
    {
      title: 'Phiếu học phí',
      key: 'phieu',
      width: 210,
      render: (_, em) => {
        const { phieuId } = em;
        if (phieuId === null) {
          return laKeToan ? (
            <Button size="small" type="primary" onClick={() => setEmLapPhieu(em)}>
              Lập phiếu
            </Button>
          ) : (
            <Text type="secondary">Chưa có phiếu</Text>
          );
        }
        return (
          <Space>
            <Button size="small" onClick={() => setPhieuXem(phieuId)}>
              Xem phiếu
            </Button>
            {laKeToan && em.daHocXong && (
              <Button size="small" onClick={() => setEmTinhLai({ phieuId, lopHocId: em.lopHocId })}>
                Tính lại
              </Button>
            )}
          </Space>
        );
      },
    },
  ];

  return (
    <>
      <Table
        rowKey={(em) => `${em.lopHocId}-${em.hocSinhId}`}
        size="small"
        loading={dangTai}
        dataSource={duLieu ?? []}
        columns={cot}
        pagination={false}
        scroll={{ x: 855 }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text="Không có học sinh nào đang học đuổi."
              onRetry={taiLai}
            />
          ),
        }}
      />
      {emLapPhieu && (
        <LapPhieuHocDuoiModal
          em={emLapPhieu}
          onDong={() => setEmLapPhieu(null)}
          onDaLap={(phieuId) => {
            setEmLapPhieu(null);
            setPhieuXem(phieuId);
            taiLai();
          }}
        />
      )}
      {emTinhLai && (
        <TinhLaiHocDuoiModal
          phieuId={emTinhLai.phieuId}
          lopHocId={emTinhLai.lopHocId}
          onDong={() => setEmTinhLai(null)}
          onDaLuu={() => {
            setEmTinhLai(null);
            taiLai();
          }}
        />
      )}
      {phieuXem !== null && (
        <PhieuModal phieuId={phieuXem} onDong={() => setPhieuXem(null)} onDaSua={taiLai} />
      )}
    </>
  );
};
