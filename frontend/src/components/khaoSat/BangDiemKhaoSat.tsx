import React, { useEffect, useState } from 'react';
import { Button, Checkbox, Input, message, Popconfirm, Space, Tag, Typography } from 'antd';
import { DeleteOutlined, SaveOutlined } from '@ant-design/icons';
import { getErrorText, showApiError } from '../../api/client';
import { layDiemKhaoSat, luuDiemKhaoSat, xoaLanThi } from '../../api/khaoSatApi';
import { useSuaDong } from '../../hooks/useSuaDong';
import type { ApiBangKsclDto, ApiDiemKsclDto } from '../../types/api';
import { O_DIEM } from '../../utils/banPhim';
import { formatDateVN, formatScoreVN, parseDecimalScore, toApiDate } from '../../utils/format';
import { BangNhap, type CotNhap } from '../BangNhap';
import { BangRong } from '../BangRong';
import { TenHocSinh } from '../TenHocSinh';

const { Text } = Typography;

/** Một dòng điểm khảo sát kèm chữ đang gõ trong ô điểm */
interface DongDiem extends ApiDiemKsclDto {
  oDiem: string;
}

interface BangDiemKhaoSatProps {
  baiId: number;
  xoaDuoc: boolean; // Lần thi cuối của chương mới xóa được
  onDaSua: (daSua: boolean) => void;
  onDaLuu: () => void;
  onDaXoa: () => void;
}

/** Bảng nhập điểm một lần thi khảo sát (UC8) */
export const BangDiemKhaoSat: React.FC<BangDiemKhaoSatProps> = ({
  baiId,
  xoaDuoc,
  onDaSua,
  onDaLuu,
  onDaXoa,
}) => {
  const [bang, setBang] = useState<ApiBangKsclDto | null>(null);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);
  const [dangLuu, setDangLuu] = useState(false);
  const { phanSua, suaDong, boPhanSua, daSua } = useSuaDong<DongDiem>();

  useEffect(() => {
    let active = true;
    layDiemKhaoSat(baiId)
      .then((duLieu) => {
        if (!active) return;
        setBang(duLieu);
        setLoi(null);
      })
      .catch((err: unknown) => {
        if (active) setLoi(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [baiId, lanTai]);

  useEffect(() => {
    onDaSua(daSua);
  }, [daSua, onDaSua]);

  const cacDong: DongDiem[] = (bang?.hocSinh ?? []).map((h) => ({
    ...h,
    oDiem: h.diem === null ? '' : formatScoreVN(h.diem),
    ...phanSua[h.hocSinhId],
  }));
  const duocSua = bang?.duocSua ?? false;
  const diemQua = bang?.diemQua ?? 0;
  const daNhap = cacDong.filter((d) => d.vang || d.oDiem.trim() !== '').length;
  const soDat = cacDong.filter((d) => (parseDecimalScore(d.oDiem).value ?? -1) >= diemQua).length;
  const chuaCoDiem = bang !== null && bang.hocSinh.every((h) => h.diem === null && !h.vang);

  const loiDiem = (d: DongDiem) =>
    d.oDiem.trim() === '' ? undefined : parseDecimalScore(d.oDiem).error;

  const luu = async () => {
    const canLuu = cacDong.filter((d) => phanSua[d.hocSinhId]);
    if (canLuu.some(loiDiem)) {
      message.error('Có ô điểm chưa đúng, hãy sửa ô báo đỏ.');
      return;
    }
    const boTrong = canLuu.filter((d) => !d.vang && d.oDiem.trim() === '');
    if (boTrong.length > 0) {
      message.warning(
        `Hãy nhập điểm hoặc chọn Vắng cho ${boTrong.map((d) => d.hoTen).join(', ')}.`,
      );
      return;
    }
    setDangLuu(true);
    try {
      setBang(
        await luuDiemKhaoSat(
          baiId,
          canLuu.map((d) => ({
            hocSinhId: d.hocSinhId,
            diem: d.vang ? null : (parseDecimalScore(d.oDiem).value ?? null),
            vang: d.vang,
          })),
        ),
      );
      boPhanSua();
      message.success(`Đã lưu điểm của ${canLuu.length} học sinh.`);
      onDaLuu();
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  const xoa = async () => {
    try {
      await xoaLanThi(baiId);
      message.success('Đã xóa lần thi.');
      onDaXoa();
    } catch (err) {
      showApiError(err);
    }
  };

  const ghiKetQua = (d: DongDiem) => {
    if (d.vang) return <Tag color="orange">Vắng, thi lần sau</Tag>;
    const diem = parseDecimalScore(d.oDiem).value;
    if (diem === undefined) return <Tag>Chưa nhập</Tag>;
    return diem >= diemQua ? <Tag color="green">Đạt</Tag> : <Tag color="red">Chưa đạt</Tag>;
  };

  const cot: CotNhap<DongDiem>[] = [
    {
      key: 'ten',
      title: 'Học sinh',
      width: 220,
      render: (d, i) => <TenHocSinh viTri={i} maHs={d.maHs} hoTen={d.hoTen} />,
    },
    {
      key: 'diem',
      title: 'Điểm',
      width: 240,
      render: (d) => (
        <div>
          <Space>
            <Input
              {...O_DIEM}
              size="small"
              inputMode="decimal"
              style={{ width: 90 }}
              disabled={!duocSua || d.vang}
              placeholder="0 đến 10"
              value={d.oDiem}
              status={loiDiem(d) ? 'error' : undefined}
              onChange={(e) => suaDong(d.hocSinhId, { oDiem: e.target.value })}
            />
            <Checkbox
              disabled={!duocSua}
              checked={d.vang}
              onChange={(e) =>
                suaDong(d.hocSinhId, {
                  vang: e.target.checked,
                  oDiem: e.target.checked ? '' : d.oDiem,
                })
              }
            >
              Vắng
            </Checkbox>
          </Space>
          {loiDiem(d) && (
            <div>
              <Text type="danger" style={{ fontSize: 12 }}>
                {loiDiem(d)}
              </Text>
            </div>
          )}
        </div>
      ),
    },
    {
      key: 'ketQua',
      title: 'Kết quả',
      width: 240,
      render: (d) => (
        <Space wrap size={4}>
          {ghiKetQua(d)}
          {d.daDatChuong && <Tag color="cyan">Đã đạt chương</Tag>}
        </Space>
      ),
    },
  ];

  return (
    <Space orientation="vertical" size={12} style={{ width: '100%' }}>
      {bang && (
        <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
          <Space wrap size={4}>
            <Text strong>
              {bang.tenChuong} · Lần {bang.lanThi} · {formatDateVN(bang.ngayThi)}
            </Text>
            <Tag color="blue">Điểm qua {formatScoreVN(bang.diemQua)}</Tag>
            <Tag color="green">Đạt {soDat}</Tag>
            <Tag>
              Đã nhập {daNhap}/{cacDong.length}
            </Tag>
          </Space>
          <Space wrap>
            {chuaCoDiem && xoaDuoc && (
              <Popconfirm
                title="Xóa lần thi này?"
                description="Chỉ xóa khi xếp nhầm lịch thi."
                okText="Xóa"
                cancelText="Hủy"
                onConfirm={xoa}
              >
                <Button danger icon={<DeleteOutlined />}>
                  Xóa lần thi
                </Button>
              </Popconfirm>
            )}
            {duocSua && (
              <Button
                type="primary"
                icon={<SaveOutlined />}
                loading={dangLuu}
                disabled={!daSua}
                onClick={() => void luu()}
              >
                Lưu điểm khảo sát
              </Button>
            )}
          </Space>
        </Space>
      )}
      {bang && bang.ngayThi > toApiDate() && (
        <Text type="secondary">Chưa đến ngày thi nên chưa nhập được điểm.</Text>
      )}
      {bang && bang.lanThi >= 4 && (
        <Text type="secondary">Từ lần thi thứ 4 chỉ còn những em chưa đạt lần nào.</Text>
      )}
      <BangNhap
        cot={cot}
        duLieu={cacDong}
        loading={!bang && !loi}
        rongText={
          <BangRong
            loading={!bang && !loi}
            error={loi}
            text="Không còn học sinh nào phải thi lần này."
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
