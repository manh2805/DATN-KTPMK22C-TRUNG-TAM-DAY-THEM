import React, { useCallback, useState } from 'react';
import {
  Button,
  Col,
  message,
  Popconfirm,
  Row,
  Space,
  Statistic,
  Table,
  Tag,
  Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { showApiError } from '../../api/client';
import { chotLuong, layBangLuong, moLaiKyLuong, traLaiCong } from '../../api/luongApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiBangLuongDto } from '../../types/api';
import { formatCurrencyVND } from '../../utils/format';
import { BangRong } from '../BangRong';
import { BangChiTietLuong } from './BangChiTietLuong';
import { DieuChinhLuongModal } from './DieuChinhLuongModal';
import { LyDoModal } from './LyDoModal';
import { ThongTinKy } from './ThongTinKy';

const { Text } = Typography;

interface BangLuongTabProps {
  coSoId: number;
  thang: number;
  nam: number;
  laKeToan: boolean;
  laQuanLyTrungTam: boolean;
}

/** Bảng lương tháng của một cơ sở, kế toán điều chỉnh rồi chốt (UC16) */
export const BangLuongTab: React.FC<BangLuongTabProps> = ({
  coSoId,
  thang,
  nam,
  laKeToan,
  laQuanLyTrungTam,
}) => {
  const [dangSua, setDangSua] = useState<ApiBangLuongDto | null>(null);
  const [hoiLyDo, setHoiLyDo] = useState<'traLai' | 'moLai' | null>(null);
  const ky = { coSoId, thang, nam };
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layBangLuong({ coSoId, thang, nam }), [coSoId, thang, nam]),
  );
  const trangThai = duLieu?.ky.trangThai;
  const soThieuMuc = duLieu?.nhanSu.filter((n) => n.thieuMucLuong).length ?? 0;

  const chot = async () => {
    try {
      await chotLuong(ky);
      message.success(`Đã chốt lương tháng ${thang}/${nam}.`);
      taiLai();
    } catch (err) {
      showApiError(err);
    }
  };

  const cot: ColumnsType<ApiBangLuongDto> = [
    { title: 'Họ tên', dataIndex: 'hoTen', width: 180 },
    { title: 'Số buổi', dataIndex: 'soBuoi', width: 80, align: 'right' },
    {
      title: 'Tiền công',
      key: 'tienCong',
      width: 130,
      align: 'right',
      render: (_, n) => formatCurrencyVND(n.tienCong),
    },
    {
      title: 'Điều chỉnh',
      key: 'dieuChinh',
      width: 180,
      align: 'right',
      render: (_, n) =>
        n.dieuChinh !== 0 && (
          <>
            {n.dieuChinh > 0 ? '+' : ''}
            {formatCurrencyVND(n.dieuChinh)}
            <div>
              <Text type="secondary" style={{ fontSize: 12 }}>
                {n.lyDoDieuChinh}
              </Text>
            </div>
          </>
        ),
    },
    {
      title: 'Thực nhận',
      key: 'tongTien',
      width: 140,
      align: 'right',
      render: (_, n) => (
        <>
          <Text strong>{formatCurrencyVND(n.tongTien)}</Text>
          {n.thieuMucLuong && (
            <div>
              <Tag color="red" style={{ marginInlineEnd: 0 }}>
                Thiếu mức lương
              </Tag>
            </div>
          )}
        </>
      ),
    },
    ...(laKeToan && trangThai !== 'DaChot'
      ? [
          {
            title: '',
            key: 'sua',
            width: 100,
            render: (_: unknown, n: ApiBangLuongDto) => (
              <Button size="small" onClick={() => setDangSua(n)}>
                Điều chỉnh
              </Button>
            ),
          },
        ]
      : []),
  ];

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      {duLieu && (
        <ThongTinKy ky={duLieu.ky}>
          {trangThai === 'DangChamCong' && (
            <Text type="secondary">
              Quản lý cơ sở chưa duyệt công nên số tiền dưới đây còn thay đổi.
            </Text>
          )}
          {laKeToan && trangThai === 'DaDuyetCong' && (
            <>
              <Popconfirm
                title={`Chốt lương tháng ${thang}/${nam}?`}
                description={`${duLieu.nhanSu.length} người, tổng ${formatCurrencyVND(duLieu.tongTien)}. Chốt xong thì số liệu không đổi nữa.`}
                okText="Chốt"
                cancelText="Thôi"
                onConfirm={chot}
              >
                <Button type="primary">Chốt lương</Button>
              </Popconfirm>
              <Button onClick={() => setHoiLyDo('traLai')}>Trả lại quản lý cơ sở</Button>
            </>
          )}
          {laQuanLyTrungTam && trangThai === 'DaChot' && (
            <Button onClick={() => setHoiLyDo('moLai')}>Mở lại kỳ lương</Button>
          )}
        </ThongTinKy>
      )}
      <Row gutter={[12, 12]}>
        <Col xs={12} md={6}>
          <Statistic title="Số người" value={duLieu?.nhanSu.length ?? '-'} />
        </Col>
        <Col xs={12} md={6}>
          <Statistic
            title="Tổng số buổi"
            value={duLieu?.nhanSu.reduce((tong, n) => tong + n.soBuoi, 0) ?? '-'}
          />
        </Col>
        <Col xs={12} md={6}>
          <Statistic
            title="Tổng lương"
            value={duLieu ? formatCurrencyVND(duLieu.tongTien) : '-'}
          />
        </Col>
        <Col xs={12} md={6}>
          <Statistic title="Chưa đủ mức lương" value={duLieu ? `${soThieuMuc} người` : '-'} />
        </Col>
      </Row>
      <Table
        rowKey="nhanSuId"
        size="small"
        loading={dangTai}
        dataSource={duLieu?.nhanSu ?? []}
        columns={cot}
        scroll={{ x: 860 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
        expandable={{ expandedRowRender: (n) => <BangChiTietLuong chiTiet={n.chiTiet} /> }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text="Tháng này chưa có buổi công nào."
              onRetry={taiLai}
            />
          ),
        }}
      />

      {dangSua && (
        <DieuChinhLuongModal
          ky={ky}
          luong={dangSua}
          onDong={() => setDangSua(null)}
          onDaSua={() => {
            setDangSua(null);
            taiLai();
          }}
        />
      )}
      {hoiLyDo && (
        <LyDoModal
          tieuDe={
            hoiLyDo === 'traLai'
              ? `Trả lại công tháng ${thang}/${nam}`
              : `Mở lại kỳ lương tháng ${thang}/${nam}`
          }
          nhan="Lý do"
          okText={hoiLyDo === 'traLai' ? 'Trả lại' : 'Mở lại'}
          onDong={() => setHoiLyDo(null)}
          onLuu={async (lyDo) => {
            await (hoiLyDo === 'traLai' ? traLaiCong(ky, lyDo) : moLaiKyLuong(ky, lyDo));
            message.success(
              hoiLyDo === 'traLai' ? 'Đã trả lại công để sửa.' : 'Đã mở lại kỳ lương.',
            );
            setHoiLyDo(null);
            taiLai();
          }}
        />
      )}
    </Space>
  );
};
