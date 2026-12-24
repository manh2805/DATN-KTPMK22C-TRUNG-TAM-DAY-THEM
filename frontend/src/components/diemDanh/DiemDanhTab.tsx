import React, { useEffect, useState } from 'react';
import {
  Button,
  DatePicker,
  Input,
  message,
  Modal,
  Radio,
  Select,
  Space,
  Tag,
  Typography,
} from 'antd';
import { CheckOutlined, SaveOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import { layDiemDanh, layNguoiDayBu, luuDiemDanh } from '../../api/buoiHocApi';
import { getErrorText, showApiError } from '../../api/client';
import { useSuaDong } from '../../hooks/useSuaDong';
import type {
  ApiBangDiemDanhDto,
  ApiDiemDanhDto,
  ApiNhanSuDto,
  ApiTrangThaiDiemDanh,
} from '../../types/api';
import { toApiDate } from '../../utils/format';
import { NHAN_DIEM_DANH, ghiLienHe, taoLuaChon } from '../../utils/nhanHocTap';
import { BangNhap, type CotNhap } from '../BangNhap';
import { BangRong } from '../BangRong';
import { TenHocSinh } from '../TenHocSinh';

const { Text } = Typography;

interface DiemDanhTabProps {
  buoiId: number;
  onDaSua: (daSua: boolean) => void; // Báo cho trang biết còn phần chưa lưu
  onDaLuu: () => void;
}

/** Học bù phải có ngày học và người dạy */
function thieuHocBu(d: ApiDiemDanhDto): boolean {
  return d.trangThai === 'HocBu' && (!d.ngayHocBu || !d.nguoiDayBuId);
}

/** Bảng điểm danh cả lớp trong một buổi (UC6) */
export const DiemDanhTab: React.FC<DiemDanhTabProps> = ({ buoiId, onDaSua, onDaLuu }) => {
  const [bang, setBang] = useState<ApiBangDiemDanhDto | null>(null);
  const [nguoiDay, setNguoiDay] = useState<ApiNhanSuDto[]>([]);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);
  const [dangLuu, setDangLuu] = useState(false);
  const [hienThieu, setHienThieu] = useState(false); // Tô đỏ chỗ thiếu sau khi bấm Lưu
  const { phanSua, suaDong, boPhanSua, daSua } = useSuaDong<ApiDiemDanhDto>();

  useEffect(() => {
    let active = true;
    layDiemDanh(buoiId)
      .then(async (duLieu) => {
        const dsNguoiDay = duLieu.duocSua ? await layNguoiDayBu(duLieu.buoi.lopHocId) : [];
        if (!active) return;
        setBang(duLieu);
        setNguoiDay(dsNguoiDay);
        setLoi(null);
      })
      .catch((err: unknown) => {
        if (active) setLoi(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [buoiId, lanTai]);

  useEffect(() => {
    onDaSua(daSua);
  }, [daSua, onDaSua]);

  const cacDong = (bang?.hocSinh ?? []).map((h) => ({ ...h, ...phanSua[h.hocSinhId] }));
  const duocSua = bang?.duocSua ?? false;
  const dem = (t: ApiTrangThaiDiemDanh | null) => cacDong.filter((d) => d.trangThai === t).length;
  const chuaDanhDau = dem(null);

  const doiTrangThai = (d: ApiDiemDanhDto, trangThai: ApiTrangThaiDiemDanh) => {
    suaDong(d.hocSinhId, {
      trangThai,
      lyDoNghi: trangThai === 'CoMat' ? null : d.lyDoNghi,
      ngayHocBu: trangThai === 'HocBu' ? (d.ngayHocBu ?? toApiDate()) : null,
      nguoiDayBuId: trangThai === 'HocBu' ? d.nguoiDayBuId : null,
    });
  };

  // Em đã đánh Nghỉ hoặc Học bù thì giữ nguyên
  const coMatTatCa = () => {
    cacDong.filter((d) => d.trangThai === null).forEach((d) => doiTrangThai(d, 'CoMat'));
  };

  const luu = async () => {
    setDangLuu(true);
    try {
      setBang(
        await luuDiemDanh(
          buoiId,
          cacDong.map((d) => ({
            hocSinhId: d.hocSinhId,
            trangThai: d.trangThai!,
            lyDoNghi: d.lyDoNghi,
            ngayHocBu: d.ngayHocBu,
            nguoiDayBuId: d.nguoiDayBuId,
          })),
        ),
      );
      boPhanSua();
      setHienThieu(false);
      message.success('Đã lưu điểm danh.');
      onDaLuu();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  const bamLuu = () => {
    if (chuaDanhDau > 0 || cacDong.some(thieuHocBu)) {
      setHienThieu(true);
      message.warning(
        chuaDanhDau > 0
          ? `Còn ${chuaDanhDau} học sinh chưa điểm danh.`
          : 'Học sinh học bù cần có ngày học bù và người dạy bù.',
      );
      return;
    }
    // Đổi sang Nghỉ thì máy chủ xóa điểm và lỗi đã nhập của buổi này
    const thanhNghi = (bang?.hocSinh ?? []).filter(
      (h) =>
        h.trangThai !== null &&
        h.trangThai !== 'Nghi' &&
        phanSua[h.hocSinhId]?.trangThai === 'Nghi',
    );
    if (thanhNghi.length > 0) {
      Modal.confirm({
        title: 'Đổi sang Nghỉ?',
        content: `Điểm và lỗi đã nhập trong buổi này của ${thanhNghi.map((h) => h.hoTen).join(', ')} sẽ bị xóa.`,
        okText: 'Lưu',
        cancelText: 'Quay lại',
        onOk: luu,
      });
      return;
    }
    void luu();
  };

  const cot: CotNhap<ApiDiemDanhDto>[] = [
    {
      key: 'ten',
      title: 'Học sinh',
      width: 200,
      render: (d, i) => <TenHocSinh viTri={i} maHs={d.maHs} hoTen={d.hoTen} />,
    },
    {
      key: 'diemDanh',
      title: 'Điểm danh',
      width: 220,
      render: (d) => (
        <div>
          <Radio.Group
            size="small"
            optionType="button"
            buttonStyle="solid"
            disabled={!duocSua}
            value={d.trangThai}
            options={taoLuaChon(NHAN_DIEM_DANH)}
            onChange={(e) => doiTrangThai(d, e.target.value as ApiTrangThaiDiemDanh)}
          />
          {hienThieu && d.trangThai === null && (
            <div>
              <Text type="danger" style={{ fontSize: 12 }}>
                Chưa điểm danh
              </Text>
            </div>
          )}
        </div>
      ),
    },
    {
      key: 'chiTiet',
      title: 'Lý do nghỉ, học bù',
      width: 360,
      render: (d) => {
        if (d.trangThai === 'Nghi') {
          return (
            <Space orientation="vertical" size={4} style={{ width: '100%' }}>
              <Input
                size="small"
                maxLength={200}
                disabled={!duocSua}
                placeholder="Lý do nghỉ, để trống là chưa xin phép"
                value={d.lyDoNghi ?? ''}
                onChange={(e) => suaDong(d.hocSinhId, { lyDoNghi: e.target.value })}
              />
              {!d.lyDoNghi?.trim() && (
                <Text type="warning" style={{ fontSize: 12 }}>
                  Chưa xin phép. Gọi {d.phuHuynh.map(ghiLienHe).join('; ') || 'phụ huynh'}
                </Text>
              )}
            </Space>
          );
        }
        if (d.trangThai === 'HocBu') {
          return (
            <Space wrap size={6}>
              <DatePicker
                size="small"
                format="DD/MM/YYYY"
                disabled={!duocSua}
                placeholder="Ngày học bù"
                status={hienThieu && !d.ngayHocBu ? 'error' : undefined}
                disabledDate={(ngay) => ngay.isAfter(dayjs(), 'day')}
                value={d.ngayHocBu ? dayjs(d.ngayHocBu) : null}
                onChange={(ngay) =>
                  suaDong(d.hocSinhId, { ngayHocBu: ngay ? ngay.format('YYYY-MM-DD') : null })
                }
              />
              <Select
                size="small"
                showSearch
                optionFilterProp="label"
                style={{ width: 180 }}
                disabled={!duocSua}
                placeholder="Người dạy bù"
                status={hienThieu && !d.nguoiDayBuId ? 'error' : undefined}
                value={d.nguoiDayBuId ?? undefined}
                onChange={(id) => suaDong(d.hocSinhId, { nguoiDayBuId: id })}
                options={
                  duocSua
                    ? nguoiDay.map((n) => ({ value: n.id, label: n.hoTen }))
                    : [{ value: d.nguoiDayBuId, label: d.nguoiDayBu }]
                }
              />
            </Space>
          );
        }
        return null;
      },
    },
  ];

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
        <Space wrap size={4}>
          <Tag color="green">Có mặt {dem('CoMat')}</Tag>
          <Tag color="red">Nghỉ {dem('Nghi')}</Tag>
          <Tag color="blue">Học bù {dem('HocBu')}</Tag>
          {chuaDanhDau > 0 && <Tag>Chưa điểm danh {chuaDanhDau}</Tag>}
        </Space>
        {duocSua && (
          <Space wrap>
            <Button icon={<CheckOutlined />} disabled={chuaDanhDau === 0} onClick={coMatTatCa}>
              Có mặt tất cả
            </Button>
            <Button
              type="primary"
              icon={<SaveOutlined />}
              loading={dangLuu}
              disabled={!daSua}
              onClick={bamLuu}
            >
              Lưu điểm danh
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
            text="Lớp chưa có học sinh vào ngày này."
            onRetry={() => {
              setLoi(null);
              setLanTai((n) => n + 1);
            }}
          />
        }
      />
    </Space>
  );
};
