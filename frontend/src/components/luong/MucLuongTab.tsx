import React, { useCallback, useState } from 'react';
import {
  Button,
  Checkbox,
  DatePicker,
  Input,
  InputNumber,
  message,
  Space,
  Table,
  Tag,
  Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import type { Dayjs } from 'dayjs';
import { showApiError } from '../../api/client';
import { layMucLuong, luuMucLuong } from '../../api/luongApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiMucLuongDto } from '../../types/api';
import { formatCurrencyVND, formatDateVN, toApiDate } from '../../utils/format';
import { NHAN_LOAI_CONG } from '../../utils/nhanLuong';
import { BangRong } from '../BangRong';

const { Text } = Typography;

interface MucLuongTabProps {
  coSoId: number;
  thang: Dayjs;
  duocSua: boolean;
}

const khoa = (m: ApiMucLuongDto) => `${m.nhanSuId}-${m.lopHocId}-${m.loai}`;

/** Mức lương một buổi của từng người ở từng lớp, do quản lý cơ sở đặt (UC16) */
export const MucLuongTab: React.FC<MucLuongTabProps> = ({ coSoId, thang, duocSua }) => {
  const [tuKhoa, setTuKhoa] = useState('');
  const [chiThieu, setChiThieu] = useState(false);
  const [phanSua, setPhanSua] = useState<Record<string, number | null>>({});
  const [apDungTu, setApDungTu] = useState(thang.startOf('month'));
  const [dangLuu, setDangLuu] = useState(false);
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(
      () => layMucLuong({ coSoId, thang: thang.month() + 1, nam: thang.year() }),
      [coSoId, thang],
    ),
  );

  // Xóa trống một ô thì coi như không sửa ô đó
  const dongSua = (duLieu ?? []).flatMap((m) => {
    const donGia = phanSua[khoa(m)];
    return donGia === undefined || donGia === null || donGia === m.donGia ? [] : [{ m, donGia }];
  });
  const hienThi = (duLieu ?? []).filter(
    (m) =>
      (!chiThieu || m.donGia === null || m.soBuoiThieuMuc > 0) &&
      `${m.hoTen} ${m.tenLop} ${m.tenMon}`.toLowerCase().includes(tuKhoa.trim().toLowerCase()),
  );

  const luu = async () => {
    setDangLuu(true);
    try {
      await luuMucLuong(
        dongSua.map(({ m, donGia }) => ({
          nhanSuId: m.nhanSuId,
          lopHocId: m.lopHocId,
          loai: m.loai,
          donGia,
          apDungTu: toApiDate(apDungTu),
        })),
      );
      message.success(`Đã lưu ${dongSua.length} mức lương.`);
      setPhanSua({});
      taiLai();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  const cot: ColumnsType<ApiMucLuongDto> = [
    { title: 'Họ tên', dataIndex: 'hoTen', width: 170 },
    { title: 'Lớp', key: 'lop', width: 130, render: (_, m) => `${m.tenLop} ${m.tenMon}` },
    { title: 'Việc', key: 'loai', width: 100, render: (_, m) => NHAN_LOAI_CONG[m.loai] },
    { title: 'Số buổi', dataIndex: 'soBuoi', width: 80, align: 'right' },
    {
      title: 'Mức một buổi',
      key: 'donGia',
      width: 160,
      align: 'right',
      render: (_, m) =>
        duocSua ? (
          <InputNumber<number>
            aria-label={`Mức lương của ${m.hoTen} ở lớp ${m.tenLop} ${m.tenMon}`}
            style={{ width: '100%' }}
            min={0}
            max={10_000_000}
            step={10_000}
            precision={0}
            placeholder="Chưa đặt"
            value={khoa(m) in phanSua ? phanSua[khoa(m)] : m.donGia}
            formatter={(v) => `${v ?? ''}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}
            parser={(v) => (v ?? '').replace(/\D/g, '') as unknown as number}
            onChange={(v) => setPhanSua((cu) => ({ ...cu, [khoa(m)]: v }))}
          />
        ) : m.donGia === null ? (
          <Tag color="red">Chưa đặt</Tag>
        ) : (
          formatCurrencyVND(m.donGia)
        ),
    },
    {
      title: 'Áp dụng từ',
      key: 'apDungTu',
      width: 170,
      render: (_, m) => (
        <>
          {m.apDungTu && formatDateVN(m.apDungTu)}
          {m.soBuoiThieuMuc > 0 && (
            <div>
              <Tag color="red">{m.soBuoiThieuMuc} buổi chưa có mức</Tag>
            </div>
          )}
        </>
      ),
    },
  ];

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap>
        <Input.Search
          allowClear
          style={{ width: 220 }}
          placeholder="Tìm họ tên, lớp"
          onSearch={setTuKhoa}
        />
        <Checkbox checked={chiThieu} onChange={(e) => setChiThieu(e.target.checked)}>
          Chỉ hiện dòng còn thiếu mức
        </Checkbox>
        {duocSua && (
          <>
            <span>Mức mới áp dụng từ</span>
            <DatePicker
              format="DD/MM/YYYY"
              allowClear={false}
              value={apDungTu}
              onChange={(d) => d && setApDungTu(d)}
            />
            <Button
              type="primary"
              disabled={dongSua.length === 0}
              loading={dangLuu}
              onClick={() => void luu()}
            >
              Lưu {dongSua.length > 0 ? `${dongSua.length} mức đã sửa` : ''}
            </Button>
          </>
        )}
      </Space>
      <Text type="secondary">
        Mỗi người có mức riêng ở từng lớp. Các buổi trước ngày áp dụng vẫn tính theo mức cũ.
      </Text>
      <Table
        rowKey={khoa}
        size="small"
        loading={dangTai}
        dataSource={hienThi}
        columns={cot}
        scroll={{ x: 810 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text={chiThieu ? 'Mọi người đã có mức lương.' : 'Chưa có ai được phân công lớp.'}
              onRetry={taiLai}
            />
          ),
        }}
      />
    </Space>
  );
};
