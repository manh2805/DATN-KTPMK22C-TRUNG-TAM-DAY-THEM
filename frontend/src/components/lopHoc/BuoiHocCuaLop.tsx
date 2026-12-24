import React, { useEffect, useState } from 'react';
import { Button, DatePicker, message, Popconfirm, Space, Table, Tag } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { PlusOutlined } from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import { Link } from 'react-router';
import { huyBuoi, layBuoiTheoThang } from '../../api/buoiHocApi';
import { getErrorText, showApiError } from '../../api/client';
import type { ApiBuoiHocDto } from '../../types/api';
import { duongDanDiemDanh, ghiGioHoc, ghiNgayHoc, ghiTrangThaiBuoi } from '../../utils/buoiHoc';
import { toApiDate } from '../../utils/format';
import { BangRong } from '../BangRong';
import { BuoiHocModal } from './BuoiHocModal';

interface BuoiHocCuaLopProps {
  lopHocId: number;
  duocXepLich: boolean; // Quản lý cơ sở và người phụ trách lớp
  duocDiemDanh: boolean; // Người phụ trách lớp
}

/** Các buổi học trong tháng của một lớp: thêm buổi bù, sửa giờ, hủy buổi (UC5) */
export const BuoiHocCuaLop: React.FC<BuoiHocCuaLopProps> = ({
  lopHocId,
  duocXepLich,
  duocDiemDanh,
}) => {
  const [thang, setThang] = useState<Dayjs>(dayjs());
  const [dsBuoi, setDsBuoi] = useState<ApiBuoiHocDto[]>([]);
  const [dangTai, setDangTai] = useState(true);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);
  // undefined là không mở form, null là thêm buổi mới
  const [buoiSua, setBuoiSua] = useState<ApiBuoiHocDto | null | undefined>(undefined);
  const thangSo = thang.month() + 1;
  const namSo = thang.year();

  useEffect(() => {
    let active = true;
    layBuoiTheoThang(lopHocId, thangSo, namSo)
      .then((ds) => {
        if (!active) return;
        setDsBuoi(ds);
        setLoi(null);
      })
      .catch((err: unknown) => {
        if (!active) return;
        setDsBuoi([]);
        setLoi(getErrorText(err));
      })
      .finally(() => {
        if (active) setDangTai(false);
      });
    return () => {
      active = false;
    };
  }, [lopHocId, thangSo, namSo, lanTai]);

  const taiLai = () => {
    setDangTai(true);
    setLanTai((n) => n + 1);
  };

  const huy = async (id: number) => {
    try {
      await huyBuoi(id);
      message.success('Đã hủy buổi học.');
      taiLai();
    } catch (err) {
      showApiError(err);
    }
  };

  const cot: ColumnsType<ApiBuoiHocDto> = [
    { title: 'Ngày', key: 'ngay', width: 165, render: (_, b) => ghiNgayHoc(b.ngay) },
    { title: 'Giờ', key: 'gio', width: 115, render: (_, b) => ghiGioHoc(b) },
    { title: 'Phòng', key: 'phong', width: 75, render: (_, b) => b.phong ?? '-' },
    {
      title: 'Tình trạng',
      key: 'trangThai',
      width: 195,
      render: (_, b) => (
        <Space size={4} wrap>
          <Tag color={ghiTrangThaiBuoi(b).mau}>{ghiTrangThaiBuoi(b).chu}</Tag>
          {b.trangThai === 'DaHoc' && `${b.soCoMat} đi học, ${b.soNghi} nghỉ`}
          {!b.coKiemTra && <Tag>Không kiểm tra</Tag>}
        </Space>
      ),
    },
    {
      title: '',
      key: 'thaoTac',
      width: 190,
      render: (_, b) =>
        b.trangThai === 'DaHuy' ? null : (
          <Space size={6} wrap>
            {duocDiemDanh && b.ngay <= toApiDate() && (
              <Link to={duongDanDiemDanh(b)}>
                {b.trangThai === 'ChuaHoc' ? 'Điểm danh' : 'Xem kết quả'}
              </Link>
            )}
            {duocXepLich && (
              <Button size="small" onClick={() => setBuoiSua(b)}>
                Sửa
              </Button>
            )}
            {duocXepLich && b.trangThai === 'ChuaHoc' && (
              <Popconfirm
                title={`Hủy buổi học ${ghiNgayHoc(b.ngay)}?`}
                okText="Hủy buổi"
                cancelText="Không"
                onConfirm={() => huy(b.id)}
              >
                <Button size="small" danger>
                  Hủy
                </Button>
              </Popconfirm>
            )}
          </Space>
        ),
    },
  ];

  return (
    <>
      <Space wrap style={{ width: '100%', justifyContent: 'space-between', marginBottom: 8 }}>
        <DatePicker
          picker="month"
          format="MM/YYYY"
          allowClear={false}
          value={thang}
          onChange={(d) => {
            if (!d) return;
            setDangTai(true);
            setThang(d);
          }}
        />
        {duocXepLich && (
          <Button icon={<PlusOutlined />} onClick={() => setBuoiSua(null)}>
            Thêm buổi ngoài lịch
          </Button>
        )}
      </Space>
      <Table
        rowKey="id"
        size="small"
        loading={dangTai}
        dataSource={dsBuoi}
        columns={cot}
        pagination={false}
        scroll={{ x: 740 }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text={`Tháng ${thangSo}/${namSo} chưa có buổi học nào.`}
              onRetry={taiLai}
            />
          ),
        }}
      />
      {buoiSua !== undefined && (
        <BuoiHocModal
          lopHocId={lopHocId}
          buoi={buoiSua}
          onCancel={() => setBuoiSua(undefined)}
          onDaLuu={(ngay) => {
            setBuoiSua(undefined);
            setThang(dayjs(ngay));
            taiLai();
          }}
        />
      )}
    </>
  );
};
