import React, { useCallback, useState } from 'react';
import { Card, DatePicker, message, Space, Spin, Statistic, Typography } from 'antd';
import dayjs from 'dayjs';
import { baoSaiCong, layCongCuaToi } from '../api/luongApi';
import { LoadError } from '../components/BangRong';
import { BangBuoiCong } from '../components/luong/BangBuoiCong';
import { BangChiTietLuong } from '../components/luong/BangChiTietLuong';
import { LyDoModal } from '../components/luong/LyDoModal';
import { ThongTinKy } from '../components/luong/ThongTinKy';
import { useTaiDuLieu } from '../hooks/useTaiDuLieu';
import type { ApiChamCongDto, ApiCongCuaToiDto } from '../types/api';
import { formatCurrencyVND, formatDateVN } from '../utils/format';

const { Title, Text } = Typography;

/** Công và lương của một cơ sở */
const CongMotCoSo: React.FC<{
  duLieu: ApiCongCuaToiDto;
  onBaoSai: (cong: ApiChamCongDto) => void;
}> = ({ duLieu: { ky, cong, luong }, onBaoSai }) => (
  <Card size="small" title={ky.tenCoSo}>
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <ThongTinKy ky={ky} />
      <Space wrap size={32}>
        <Statistic title="Số buổi được tính" value={cong.filter((c) => c.duocTinh).length} />
        <Statistic
          title="Lương tháng này"
          value={luong ? formatCurrencyVND(luong.tongTien) : 'Chưa chốt'}
        />
      </Space>
      {luong && luong.dieuChinh !== 0 && (
        <Text>
          Tiền công {formatCurrencyVND(luong.tienCong)}, điều chỉnh{' '}
          {formatCurrencyVND(luong.dieuChinh)} ({luong.lyDoDieuChinh}).
        </Text>
      )}
      {luong && <BangChiTietLuong chiTiet={luong.chiTiet} />}
      <BangBuoiCong
        cong={cong}
        nut={ky.trangThai === 'DangChamCong' ? 'Báo sai' : undefined}
        onBam={onBaoSai}
      />
    </Space>
  </Card>
);

/** Màn hình Công của tôi: giáo viên, quản sinh kiểm tra công và xem lương của mình (UC15) */
export const CongCuaToiPage: React.FC = () => {
  const [thang, setThang] = useState(dayjs().startOf('month'));
  const [baoSai, setBaoSai] = useState<ApiChamCongDto | null>(null);
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layCongCuaToi(thang.month() + 1, thang.year()), [thang]),
  );

  return (
    <Card size="small">
      <Title level={4} style={{ margin: 0 }}>
        Công của tôi
      </Title>
      <Text type="secondary">
        Thấy buổi nào sai thì bấm Báo sai, quản lý cơ sở sẽ xem lại. Thiếu buổi thì báo trực tiếp
        quản lý cơ sở để thêm.
      </Text>
      <div>
        <DatePicker
          picker="month"
          format="[Tháng] MM/YYYY"
          allowClear={false}
          style={{ width: 170, margin: '12px 0' }}
          disabledDate={(d) => d.isAfter(dayjs(), 'month')}
          value={thang}
          onChange={(d) => d && setThang(d.startOf('month'))}
        />
      </div>
      {loi && <LoadError error={loi} onRetry={taiLai} />}
      <Spin spinning={dangTai}>
        <Space orientation="vertical" size={14} style={{ width: '100%', minHeight: 60 }}>
          {duLieu?.map((d) => (
            <CongMotCoSo key={d.ky.coSoId} duLieu={d} onBaoSai={setBaoSai} />
          ))}
          {duLieu?.length === 0 && <Text>Tháng này bạn chưa có buổi công nào.</Text>}
        </Space>
      </Spin>

      {baoSai && (
        <LyDoModal
          tieuDe={`Báo sai buổi ${formatDateVN(baoSai.ngay)}, lớp ${baoSai.tenLop} ${baoSai.tenMon}`}
          nhan="Sai ở chỗ nào"
          okText="Gửi"
          onDong={() => setBaoSai(null)}
          onLuu={async (noiDung) => {
            await baoSaiCong(baoSai.id, noiDung);
            message.success('Đã báo quản lý cơ sở.');
            setBaoSai(null);
            taiLai();
          }}
        />
      )}
    </Card>
  );
};
