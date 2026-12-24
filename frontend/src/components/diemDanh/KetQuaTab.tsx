import React, { useEffect, useState } from 'react';
import { Button, Checkbox, Input, message, Select, Space, Tag, Typography } from 'antd';
import { SaveOutlined, ThunderboltOutlined } from '@ant-design/icons';
import { layKetQua, luuKetQua } from '../../api/buoiHocApi';
import { getErrorText, showApiError } from '../../api/client';
import { fetchDanhMucLoaiLoi } from '../../api/danhMucApi';
import { useSuaDong } from '../../hooks/useSuaDong';
import type { ApiBangKetQuaDto, ApiKetQuaDto, ApiLoaiLoi } from '../../types/api';
import { O_DIEM } from '../../utils/banPhim';
import { formatScoreVN, parseDecimalScore } from '../../utils/format';
import { NHAN_GIO_VE, NHAN_Y_THUC, taoLuaChon } from '../../utils/nhanHocTap';
import { BangNhap, type CotNhap } from '../BangNhap';
import { BangRong } from '../BangRong';
import { TenHocSinh } from '../TenHocSinh';

const { Text } = Typography;

// Hai lỗi điểm quá thấp do máy chủ tự ghi theo điểm, không cho chọn tay
const LOI_TU_GHI = ['BKT3', 'BKT6'];

/** Một dòng kết quả kèm chữ đang gõ trong ô điểm */
interface DongKetQua extends ApiKetQuaDto {
  oDiem: string;
}

interface KetQuaTabProps {
  buoiId: number;
  lanTai: number; // Tăng lên khi điểm danh đổi để tải lại danh sách
  onDaSua: (daSua: boolean) => void;
  onDaLuu: () => void;
}

/** Câu báo lỗi của ô điểm, để trống là chưa nhập nên không báo */
function loiDiem(d: DongKetQua): string | undefined {
  return d.oDiem.trim() === '' ? undefined : parseDecimalScore(d.oDiem).error;
}

/** Bảng nhập điểm kiểm tra, lỗi, ý thức của các em có mặt và học bù (UC7) */
export const KetQuaTab: React.FC<KetQuaTabProps> = ({ buoiId, lanTai, onDaSua, onDaLuu }) => {
  const [bang, setBang] = useState<ApiBangKetQuaDto | null>(null);
  const [loaiLoi, setLoaiLoi] = useState<ApiLoaiLoi[]>([]);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanThu, setLanThu] = useState(0);
  const [dangLuu, setDangLuu] = useState(false);
  const { phanSua, suaDong, boPhanSua, daSua } = useSuaDong<DongKetQua>();

  useEffect(() => {
    let active = true;
    Promise.all([layKetQua(buoiId), fetchDanhMucLoaiLoi()])
      .then(([duLieu, danhMuc]) => {
        if (!active) return;
        setBang(duLieu);
        setLoaiLoi(danhMuc);
        setLoi(null);
      })
      .catch((err: unknown) => {
        if (active) setLoi(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [buoiId, lanTai, lanThu]);

  useEffect(() => {
    onDaSua(daSua);
  }, [daSua, onDaSua]);

  const cacDong: DongKetQua[] = (bang?.hocSinh ?? []).map((h) => ({
    ...h,
    oDiem: h.diemKiemTra === null ? '' : formatScoreVN(h.diemKiemTra),
    ...phanSua[h.hocSinhId],
  }));
  const duocSua = bang?.duocSua ?? false;
  const coKiemTra = bang?.buoi.coKiemTra ?? true;
  const chuaCoDiem = cacDong.filter((d) => !d.khongKiemTra && d.oDiem.trim() === '').length;
  const idTuGhi = loaiLoi.filter((l) => LOI_TU_GHI.includes(l.maLoi ?? '')).map((l) => l.id);

  const dienNhanh = () => {
    cacDong
      .filter((d) => !d.yThuc || !d.gioVe)
      .forEach((d) =>
        suaDong(d.hocSinhId, { yThuc: d.yThuc ?? 'BinhThuong', gioVe: d.gioVe ?? 'DungGio' }),
      );
  };

  const luu = async () => {
    const canLuu = cacDong.filter((d) => phanSua[d.hocSinhId]);
    if (canLuu.some(loiDiem)) {
      message.error('Có ô điểm chưa đúng, hãy sửa ô báo đỏ.');
      return;
    }
    setDangLuu(true);
    try {
      setBang(
        await luuKetQua(
          buoiId,
          canLuu.map((d) => ({
            hocSinhId: d.hocSinhId,
            diemKiemTra: d.khongKiemTra ? null : (parseDecimalScore(d.oDiem).value ?? null),
            khongKiemTra: d.khongKiemTra,
            yThuc: d.yThuc,
            gioVe: d.gioVe,
            nguoiTraoDoi: d.nguoiTraoDoi,
            ghiChu: d.ghiChu,
            loaiLoiIds: d.loaiLoiIds,
          })),
        ),
      );
      boPhanSua();
      message.success(`Đã lưu kết quả của ${canLuu.length} học sinh.`);
      onDaLuu();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  const cotDiem: CotNhap<DongKetQua> = {
    key: 'diem',
    title: 'Điểm kiểm tra',
    width: 145,
    render: (d) => (
      <Space orientation="vertical" size={2}>
        <Input
          {...O_DIEM}
          size="small"
          inputMode="decimal"
          style={{ width: 90 }}
          disabled={!duocSua || d.khongKiemTra}
          placeholder="0 đến 10"
          value={d.oDiem}
          status={loiDiem(d) ? 'error' : undefined}
          onChange={(e) => suaDong(d.hocSinhId, { oDiem: e.target.value })}
        />
        {loiDiem(d) && (
          <Text type="danger" style={{ fontSize: 12 }}>
            {loiDiem(d)}
          </Text>
        )}
        <Checkbox
          disabled={!duocSua}
          checked={d.khongKiemTra}
          onChange={(e) =>
            suaDong(d.hocSinhId, {
              khongKiemTra: e.target.checked,
              oDiem: e.target.checked ? '' : d.oDiem,
            })
          }
        >
          <span style={{ fontSize: 12, whiteSpace: 'nowrap' }}>Không kiểm tra</span>
        </Checkbox>
      </Space>
    ),
  };

  const cot: CotNhap<DongKetQua>[] = [
    {
      key: 'ten',
      title: 'Học sinh',
      width: 160,
      render: (d, i) => (
        <>
          <TenHocSinh viTri={i} maHs={d.maHs} hoTen={d.hoTen} />
          {d.diemDanh === 'HocBu' && <Tag color="blue">Học bù</Tag>}
        </>
      ),
    },
    ...(coKiemTra ? [cotDiem] : []),
    {
      key: 'loi',
      title: 'Lỗi',
      width: 200,
      render: (d) => (
        <Select
          mode="multiple"
          size="small"
          style={{ width: '100%' }}
          disabled={!duocSua}
          placeholder="Không có lỗi"
          optionFilterProp="label"
          value={d.loaiLoiIds.filter((id) => !idTuGhi.includes(id))}
          onChange={(ids) => suaDong(d.hocSinhId, { loaiLoiIds: ids })}
          options={loaiLoi
            .filter((l) => !idTuGhi.includes(l.id))
            .map((l) => ({ value: l.id, label: l.tenLoi }))}
        />
      ),
    },
    {
      key: 'yThuc',
      title: 'Ý thức, giờ về',
      width: 135,
      render: (d) => (
        <Space orientation="vertical" size={4} style={{ width: '100%' }}>
          <Select
            size="small"
            allowClear
            style={{ width: '100%' }}
            disabled={!duocSua}
            placeholder="Ý thức"
            value={d.yThuc ?? undefined}
            onChange={(v) => suaDong(d.hocSinhId, { yThuc: v ?? null })}
            options={taoLuaChon(NHAN_Y_THUC)}
          />
          <Select
            size="small"
            allowClear
            style={{ width: '100%' }}
            disabled={!duocSua}
            placeholder="Giờ về"
            value={d.gioVe ?? undefined}
            onChange={(v) => suaDong(d.hocSinhId, { gioVe: v ?? null })}
            options={taoLuaChon(NHAN_GIO_VE)}
          />
        </Space>
      ),
    },
    {
      key: 'ghiChu',
      title: 'Trao đổi, ghi chú',
      width: 165,
      render: (d) => (
        <Space orientation="vertical" size={4} style={{ width: '100%' }}>
          <Input
            size="small"
            maxLength={100}
            disabled={!duocSua}
            placeholder="Đã trao đổi với ai"
            value={d.nguoiTraoDoi ?? ''}
            onChange={(e) => suaDong(d.hocSinhId, { nguoiTraoDoi: e.target.value })}
          />
          <Input
            size="small"
            maxLength={300}
            disabled={!duocSua}
            placeholder="Ghi chú"
            value={d.ghiChu ?? ''}
            onChange={(e) => suaDong(d.hocSinhId, { ghiChu: e.target.value })}
          />
        </Space>
      ),
    },
    {
      key: 'nhac',
      title: 'Nhắc và điểm tháng',
      width: 155,
      render: (d) => {
        const diem = parseDecimalScore(d.oDiem).value;
        const loiTuGhi = loaiLoi.find((l) => idTuGhi.includes(l.id) && d.loaiLoiIds.includes(l.id));
        return (
          <Space wrap size={4}>
            {diem !== undefined && diem < (bang?.diemChuan ?? 0) && (
              <Tag color="orange">Dưới điểm chuẩn</Tag>
            )}
            {loiTuGhi && <Tag color="red">{loiTuGhi.tenLoi}</Tag>}
            {d.canGoiPhuHuynh && <Tag color="red">Cần gọi phụ huynh</Tag>}
            {d.baoQuanLy && <Tag color="magenta">Báo quản lý cơ sở</Tag>}
            <Text type="secondary" style={{ fontSize: 12 }}>
              Trung bình tháng: {formatScoreVN(d.diemTrungBinhThang)}
            </Text>
          </Space>
        );
      },
    },
  ];

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
        <Space wrap size={4}>
          {coKiemTra ? (
            <>
              {bang && <Tag color="blue">Điểm chuẩn {formatScoreVN(bang.diemChuan)}</Tag>}
              {chuaCoDiem > 0 && <Tag color="gold">Chưa có điểm {chuaCoDiem}</Tag>}
            </>
          ) : (
            <Tag>Buổi này không có bài kiểm tra</Tag>
          )}
        </Space>
        {duocSua && (
          <Space wrap>
            <Button
              icon={<ThunderboltOutlined />}
              disabled={cacDong.every((d) => d.yThuc && d.gioVe)}
              onClick={dienNhanh}
              title="Điền ý thức Bình thường và Về đúng giờ cho các em chưa chọn"
            >
              Điền ý thức, giờ về
            </Button>
            <Button
              type="primary"
              icon={<SaveOutlined />}
              loading={dangLuu}
              disabled={!daSua}
              onClick={() => void luu()}
            >
              Lưu kết quả
            </Button>
          </Space>
        )}
      </Space>
      <BangNhap
        cot={cot}
        duLieu={cacDong}
        loading={!bang && !loi}
        rongText={
          <BangRong
            loading={!bang && !loi}
            error={loi}
            text="Buổi này không có học sinh nào đi học."
            onRetry={() => {
              setLoi(null);
              setLanThu((n) => n + 1);
            }}
          />
        }
      />
    </Space>
  );
};
