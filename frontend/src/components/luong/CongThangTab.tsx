import React, { useCallback, useState } from 'react';
import { Alert, Button, Checkbox, Input, message, Popconfirm, Space, Table, Tag } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { PlusOutlined } from '@ant-design/icons';
import type { Dayjs } from 'dayjs';
import { showApiError } from '../../api/client';
import { duyetCong, layBangCong, traLaiCong } from '../../api/luongApi';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiChamCongDto, ApiLoaiCong } from '../../types/api';
import { NHAN_LOAI_CONG } from '../../utils/nhanLuong';
import { BangRong } from '../BangRong';
import { BangBuoiCong } from './BangBuoiCong';
import { LyDoModal } from './LyDoModal';
import { SuaCongModal } from './SuaCongModal';
import { ThemCongModal } from './ThemCongModal';
import { ThongTinKy } from './ThongTinKy';

interface CongThangTabProps {
  coSoId: number;
  thang: Dayjs;
  laQuanLyCoSo: boolean;
}

interface CongMotNguoi {
  nhanSuId: number;
  hoTen: string | null;
  cong: ApiChamCongDto[];
}

function gopTheoNguoi(cong: ApiChamCongDto[]): CongMotNguoi[] {
  const theoNguoi = new Map<number, CongMotNguoi>();
  for (const c of cong) {
    const nguoi = theoNguoi.get(c.nhanSuId);
    if (nguoi) nguoi.cong.push(c);
    else theoNguoi.set(c.nhanSuId, { nhanSuId: c.nhanSuId, hoTen: c.hoTen, cong: [c] });
  }
  return [...theoNguoi.values()].sort((a, b) =>
    (a.hoTen ?? '').localeCompare(b.hoTen ?? '', 'vi'),
  );
}

/** Công của mọi người trong tháng, quản lý cơ sở sửa rồi duyệt (UC15) */
export const CongThangTab: React.FC<CongThangTabProps> = ({ coSoId, thang, laQuanLyCoSo }) => {
  const [tuKhoa, setTuKhoa] = useState('');
  const [chiChoXem, setChiChoXem] = useState(false);
  const [dangSua, setDangSua] = useState<ApiChamCongDto | null>(null);
  const [dangThem, setDangThem] = useState(false);
  const [dangTraLai, setDangTraLai] = useState(false);
  const ky = { coSoId, thang: thang.month() + 1, nam: thang.year() };
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(
      () => layBangCong({ coSoId, thang: thang.month() + 1, nam: thang.year() }),
      [coSoId, thang],
    ),
  );
  const soChoXem = duLieu?.cong.filter((c) => c.choXuLy).length ?? 0;
  const duocSua = laQuanLyCoSo && duLieu?.ky.trangThai === 'DangChamCong';
  // Lọc theo người để số buổi trên dòng luôn là số của cả tháng
  const dsNguoi = gopTheoNguoi(duLieu?.cong ?? []).filter(
    (n) =>
      (!chiChoXem || n.cong.some((c) => c.choXuLy)) &&
      (n.hoTen ?? '').toLowerCase().includes(tuKhoa.trim().toLowerCase()),
  );

  const duyet = async () => {
    try {
      await duyetCong(ky);
      message.success(`Đã duyệt công tháng ${ky.thang}/${ky.nam}.`);
      taiLai();
    } catch (err) {
      showApiError(err);
    }
  };

  const cotLoai = (loai: ApiLoaiCong): ColumnsType<CongMotNguoi>[number] => ({
    title: NHAN_LOAI_CONG[loai],
    key: loai,
    width: 95,
    align: 'right',
    render: (_, n) => n.cong.filter((c) => c.loai === loai && c.duocTinh).length || '',
  });

  const cot: ColumnsType<CongMotNguoi> = [
    { title: 'Họ tên', dataIndex: 'hoTen', width: 180 },
    cotLoai('DayChinh'),
    cotLoai('DayThay'),
    cotLoai('DayBu'),
    cotLoai('QuanSinh'),
    {
      title: 'Tổng buổi',
      key: 'tong',
      width: 95,
      align: 'right',
      render: (_, n) => <strong>{n.cong.filter((c) => c.duocTinh).length}</strong>,
    },
    {
      title: 'Cần chú ý',
      key: 'chuY',
      width: 200,
      render: (_, n) => {
        const khongTinh = n.cong.filter((c) => !c.duocTinh).length;
        const choXem = n.cong.filter((c) => c.choXuLy).length;
        return (
          <>
            {choXem > 0 && <Tag color="orange">{choXem} buổi báo sai</Tag>}
            {khongTinh > 0 && <Tag color="red">{khongTinh} buổi không tính</Tag>}
          </>
        );
      },
    },
  ];

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      {duLieu && (
        <ThongTinKy ky={duLieu.ky}>
          {duocSua && (
            <Popconfirm
              title={`Duyệt công tháng ${ky.thang}/${ky.nam}?`}
              description="Duyệt xong thì không sửa công được nữa, kế toán sẽ tính lương."
              okText="Duyệt"
              cancelText="Thôi"
              onConfirm={duyet}
            >
              <Button type="primary">Duyệt công</Button>
            </Popconfirm>
          )}
          {duLieu.ky.trangThai === 'DaDuyetCong' && (
            <Button onClick={() => setDangTraLai(true)}>
              {laQuanLyCoSo ? 'Bỏ duyệt để sửa' : 'Trả lại quản lý cơ sở'}
            </Button>
          )}
        </ThongTinKy>
      )}
      {duLieu && duLieu.soBuoiChuaDiemDanh > 0 && (
        <Alert
          type="info"
          showIcon
          title={`Còn ${duLieu.soBuoiChuaDiemDanh} buổi chưa điểm danh nên chưa có công.`}
        />
      )}
      <Space wrap>
        <Input.Search
          allowClear
          style={{ width: 220 }}
          placeholder="Tìm họ tên"
          onSearch={setTuKhoa}
        />
        <Checkbox checked={chiChoXem} onChange={(e) => setChiChoXem(e.target.checked)}>
          Chỉ hiện buổi báo sai chờ xem ({soChoXem})
        </Checkbox>
        {duocSua && (
          <Button icon={<PlusOutlined />} onClick={() => setDangThem(true)}>
            Thêm công đột xuất
          </Button>
        )}
      </Space>
      <Table
        // Bật lọc thì mở sẵn các dòng để thấy ngay buổi cần xem
        key={chiChoXem ? `choXem-${dangTai}` : 'tatCa'}
        rowKey="nhanSuId"
        size="small"
        loading={dangTai}
        dataSource={dsNguoi}
        columns={cot}
        scroll={{ x: 860 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
        expandable={{
          defaultExpandAllRows: chiChoXem,
          expandRowByClick: true,
          expandedRowRender: (n) => (
            <BangBuoiCong
              cong={chiChoXem ? n.cong.filter((c) => c.choXuLy) : n.cong}
              nut={duocSua ? 'Sửa' : undefined}
              onBam={setDangSua}
            />
          ),
        }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text={chiChoXem ? 'Không có buổi nào chờ xem.' : 'Tháng này chưa có buổi công nào.'}
              onRetry={taiLai}
            />
          ),
        }}
      />

      {dangSua && (
        <SuaCongModal
          cong={dangSua}
          onDong={() => setDangSua(null)}
          onDaSua={() => {
            setDangSua(null);
            taiLai();
          }}
        />
      )}
      {dangThem && (
        <ThemCongModal
          coSoId={coSoId}
          thang={thang}
          onDong={() => setDangThem(false)}
          onDaThem={() => {
            setDangThem(false);
            taiLai();
          }}
        />
      )}
      {dangTraLai && (
        <LyDoModal
          tieuDe={`Trả lại công tháng ${ky.thang}/${ky.nam}`}
          nhan="Lý do"
          okText="Trả lại"
          onDong={() => setDangTraLai(false)}
          onLuu={async (lyDo) => {
            await traLaiCong(ky, lyDo);
            message.success('Đã trả lại công để sửa.');
            setDangTraLai(false);
            taiLai();
          }}
        />
      )}
    </Space>
  );
};
