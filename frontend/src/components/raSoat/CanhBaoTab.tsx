import React, { useCallback, useState } from 'react';
import { Button, message, Select, Space, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { SearchOutlined } from '@ant-design/icons';
import { useNavigate } from 'react-router';
import { layDiemDanh } from '../../api/buoiHocApi';
import { danhDauDaXuLy, layCanhBao, raSoatNgay } from '../../api/canhBaoApi';
import { showApiError } from '../../api/client';
import { NAV_ITEMS } from '../../config/navigation';
import { useAuth } from '../../context/useAuth';
import { useTaiDuLieu } from '../../hooks/useTaiDuLieu';
import type { ApiCanhBaoDto, ApiLoaiCanhBao, ApiTrangThaiCanhBao } from '../../types/api';
import { duongDanDiemDanh } from '../../utils/buoiHoc';
import { formatDateVN } from '../../utils/format';
import { taoLuaChon } from '../../utils/nhanHocTap';
import { BangRong } from '../BangRong';

const { Text } = Typography;

const NHAN_LOAI: Record<ApiLoaiCanhBao, string> = {
  ThieuDiemDanh: 'Thiếu điểm danh',
  ThieuKetQua: 'Thiếu điểm kiểm tra',
  ThieuDiemKscl: 'Thiếu điểm khảo sát',
  ChuaChotSo: 'Chưa chốt sổ tháng',
  ThieuThongTin: 'Thiếu thông tin học sinh',
  NghiQuaNua: 'Nghỉ quá nửa số buổi',
};

const NHAN_TRANG_THAI: Record<ApiTrangThaiCanhBao, string> = {
  ChuaXuLy: 'Chưa bổ sung',
  DaXuLy: 'Đã bổ sung',
};

/** Màn hình để nhập phần còn thiếu của từng loại cảnh báo */
const MAN_HINH_NHAP: Record<ApiLoaiCanhBao, string> = {
  ThieuDiemDanh: '/diem-danh-ket-qua',
  ThieuKetQua: '/diem-danh-ket-qua',
  ThieuDiemKscl: '/diem-khao-sat',
  ChuaChotSo: '/so-hoc-tap-thang',
  ThieuThongTin: '/ho-so-hoc-sinh',
  NghiQuaNua: '/ho-so-hoc-sinh',
};

/** Đường dẫn mở đúng lớp, đúng buổi, đúng tháng của cảnh báo */
async function layDuongDan(c: ApiCanhBaoDto): Promise<string> {
  const manHinh = MAN_HINH_NHAP[c.loai];
  if (c.buoiHocId) return duongDanDiemDanh((await layDiemDanh(c.buoiHocId)).buoi);
  if (c.loai === 'ThieuDiemKscl') return `${manHinh}?lop=${c.lopHocId}&bai=${c.baiKsclId}`;
  if (c.loai === 'ChuaChotSo') {
    return `${manHinh}?lop=${c.lopHocId}&thang=${c.nam}-${String(c.thang).padStart(2, '0')}`;
  }
  return `${manHinh}?hocSinh=${c.hocSinhId}`;
}

/** Danh sách chỗ còn nhập thiếu, bấm Mở để nhập bổ sung (UC12) */
export const CanhBaoTab: React.FC<{ coSoId: number }> = ({ coSoId }) => {
  const { session } = useAuth();
  const navigate = useNavigate();
  const laQuanLyCoSo = Boolean(session?.roles.includes('QLcs'));
  const [loai, setLoai] = useState<ApiLoaiCanhBao>();
  const [trangThai, setTrangThai] = useState<ApiTrangThaiCanhBao>('ChuaXuLy');
  const [trang, setTrang] = useState(1);
  const [dangRaSoat, setDangRaSoat] = useState(false);
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(
      () => layCanhBao({ coSoId, loai, trangThai, Trang: trang, SoDong: 20 }),
      [coSoId, loai, trangThai, trang],
    ),
  );

  const raSoat = async () => {
    setDangRaSoat(true);
    try {
      const kq = await raSoatNgay(coSoId);
      if (kq.soConLai === 0) message.success('Dữ liệu đã nhập đủ.');
      else message.info(`Còn ${kq.soConLai} chỗ chưa bổ sung, trong đó ${kq.soMoi} chỗ mới.`);
      taiLai();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangRaSoat(false);
    }
  };

  const mo = async (c: ApiCanhBaoDto) => {
    try {
      await navigate(await layDuongDan(c));
    } catch (err) {
      showApiError(err);
    }
  };

  const xemXet = async (c: ApiCanhBaoDto) => {
    try {
      await danhDauDaXuLy(c.id);
      message.success('Đã đánh dấu là đã xem xét.');
      taiLai();
    } catch (err) {
      showApiError(err);
    }
  };

  /** Quản lý cơ sở chỉ theo dõi, không có màn hình điểm danh, nhập điểm */
  const moDuoc = (c: ApiCanhBaoDto) =>
    NAV_ITEMS.find((m) => m.path === MAN_HINH_NHAP[c.loai])?.allowedRoles.some((r) =>
      session?.roles.includes(r),
    );

  const cot: ColumnsType<ApiCanhBaoDto> = [
    { title: 'Nội dung', dataIndex: 'noiDung', width: 400 },
    {
      title: 'Loại',
      key: 'loai',
      width: 190,
      render: (_, c) => (
        <Tag color={c.loai === 'NghiQuaNua' ? 'red' : 'orange'}>{NHAN_LOAI[c.loai]}</Tag>
      ),
    },
    {
      title: trangThai === 'ChuaXuLy' ? 'Báo từ ngày' : 'Ngày bổ sung',
      key: 'ngay',
      width: 115,
      render: (_, c) =>
        formatDateVN(new Date(trangThai === 'ChuaXuLy' ? c.ngayTao : (c.ngayXuLy ?? c.ngayTao))),
    },
    ...(trangThai === 'ChuaXuLy'
      ? [
          {
            title: '',
            key: 'mo',
            width: 170,
            render: (_: unknown, c: ApiCanhBaoDto) => (
              <Space>
                {moDuoc(c) && (
                  <Button size="small" type="primary" onClick={() => void mo(c)}>
                    Mở
                  </Button>
                )}
                {c.loai === 'NghiQuaNua' && laQuanLyCoSo && (
                  <Button size="small" onClick={() => void xemXet(c)}>
                    Đã xem xét
                  </Button>
                )}
              </Space>
            ),
          },
        ]
      : []),
  ];

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap>
        <Select
          allowClear
          style={{ width: 220 }}
          placeholder="Tất cả loại cảnh báo"
          value={loai}
          onChange={(v) => {
            setLoai(v);
            setTrang(1);
          }}
          options={taoLuaChon(NHAN_LOAI)}
        />
        <Select
          style={{ width: 150 }}
          value={trangThai}
          onChange={(v) => {
            setTrangThai(v);
            setTrang(1);
          }}
          options={taoLuaChon(NHAN_TRANG_THAI)}
        />
        {laQuanLyCoSo && (
          <Button
            type="primary"
            icon={<SearchOutlined />}
            loading={dangRaSoat}
            onClick={() => void raSoat()}
          >
            Rà soát ngay
          </Button>
        )}
      </Space>
      <Text type="secondary">
        Hệ thống tự rà soát mỗi ngày. Nhập đủ dữ liệu thì cảnh báo tự đóng ở lần rà soát sau.
      </Text>
      <Table
        rowKey="id"
        size="small"
        loading={dangTai}
        dataSource={duLieu?.duLieu ?? []}
        columns={cot}
        scroll={{ x: 875 }}
        pagination={{
          current: trang,
          pageSize: 20,
          total: duLieu?.tongSo ?? 0,
          showSizeChanger: false,
          showTotal: (tong) => `${tong} cảnh báo`,
          onChange: setTrang,
        }}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text={trangThai === 'ChuaXuLy' ? 'Dữ liệu đã nhập đủ.' : 'Chưa có cảnh báo nào.'}
              onRetry={taiLai}
            />
          ),
        }}
      />
    </Space>
  );
};
