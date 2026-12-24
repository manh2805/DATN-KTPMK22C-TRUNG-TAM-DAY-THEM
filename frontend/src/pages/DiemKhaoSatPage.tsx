import React, { useEffect, useState } from 'react';
import { Button, Card, Modal, Select, Space, Table, Tag, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { PlusOutlined } from '@ant-design/icons';
import { useSearchParams } from 'react-router';
import { getErrorText } from '../api/client';
import { layKhaoSatCuaLop } from '../api/khaoSatApi';
import { BangRong, LoadError } from '../components/BangRong';
import { BangDiemKhaoSat } from '../components/khaoSat/BangDiemKhaoSat';
import { XepLanThiModal } from '../components/khaoSat/XepLanThiModal';
import { useAuth } from '../context/useAuth';
import { ghiTenLop, useLopDangMo } from '../hooks/useLopDangMo';
import type { ApiKsclChuongDto } from '../types/api';
import { formatDateVN } from '../utils/format';

const { Title, Text } = Typography;

/** Màn hình Điểm khảo sát chất lượng theo chương (UC8) */
export const DiemKhaoSatPage: React.FC = () => {
  const { session } = useAuth();
  const { dsLop, loi: loiLop, taiLai: taiLaiLop } = useLopDangMo(session?.currentCampusId ?? '1');
  const [thamSo, setThamSo] = useSearchParams();
  const lop = dsLop?.find((c) => c.id === thamSo.get('lop')) ?? dsLop?.[0];
  const lopId = lop?.id;

  const [duLieu, setDuLieu] = useState<{ lopId: string; chuong: ApiKsclChuongDto[] } | null>(null);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);
  const [baiId, setBaiId] = useState<number | null>(Number(thamSo.get('bai')) || null);
  const [daSua, setDaSua] = useState(false);
  const [chuongXepThi, setChuongXepThi] = useState<ApiKsclChuongDto | null>(null);

  useEffect(() => {
    if (!lopId) return;
    let active = true;
    layKhaoSatCuaLop(Number(lopId))
      .then((chuong) => {
        if (!active) return;
        setDuLieu({ lopId, chuong });
        setLoi(null);
      })
      .catch((err: unknown) => {
        if (active) setLoi(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [lopId, lanTai]);

  const dsChuong = duLieu && duLieu.lopId === lopId ? duLieu.chuong : null;
  const chuongDangMo = dsChuong?.find((c) => c.lanThi.some((l) => l.id === baiId));

  const taiLai = () => {
    setLoi(null);
    setLanTai((n) => n + 1);
  };

  /** Hỏi lại khi bảng điểm đang mở còn phần chưa lưu */
  const neuDaLuu = (lam: () => void) => {
    if (!daSua) {
      lam();
      return;
    }
    Modal.confirm({
      title: 'Bỏ phần chưa lưu?',
      content: 'Bảng điểm đang mở còn thay đổi chưa lưu.',
      okText: 'Bỏ và chuyển',
      cancelText: 'Ở lại',
      onOk: lam,
    });
  };

  const moBai = (id: number | null) => {
    setDaSua(false);
    setBaiId(id);
  };

  const cot: ColumnsType<ApiKsclChuongDto> = [
    {
      title: 'Chương',
      key: 'chuong',
      width: 230,
      render: (_, c) => `${c.thuTu}. ${c.tenChuong}`,
    },
    {
      title: 'Các lần thi',
      key: 'lanThi',
      width: 380,
      render: (_, c) => (
        <Space wrap size={6}>
          {c.lanThi.map((l) => (
            <Button
              key={l.id}
              size="small"
              type={l.id === baiId ? 'primary' : 'default'}
              onClick={() => neuDaLuu(() => moBai(l.id))}
            >
              Lần {l.lanThi} · {formatDateVN(l.ngayThi)} · {l.soDaNhap}/{l.soHocSinh} em
            </Button>
          ))}
          <Button
            size="small"
            type="dashed"
            icon={<PlusOutlined />}
            onClick={() => neuDaLuu(() => setChuongXepThi(c))}
          >
            Xếp lần {c.lanThi.length + 1}
          </Button>
        </Space>
      ),
    },
    {
      title: 'Kết quả của lớp',
      key: 'ketQua',
      width: 170,
      render: (_, c) =>
        c.lanThi.length === 0 ? (
          <Text type="secondary">Chưa thi</Text>
        ) : (
          <Space size={4}>
            <Tag color="green">Đạt {c.soDat}</Tag>
            {c.soChuaDat > 0 && <Tag color="red">Chưa đạt {c.soChuaDat}</Tag>}
          </Space>
        ),
    },
  ];

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Card size="small">
        <Title level={4} style={{ margin: 0 }}>
          Điểm khảo sát chất lượng
        </Title>
        <Text type="secondary">
          Chọn lớp, bấm vào lần thi để nhập điểm. Học sinh đạt một lần là đạt chương đó.
        </Text>
        <div style={{ marginTop: 12 }}>
          <Select
            style={{ minWidth: 220 }}
            loading={!dsLop && !loiLop}
            placeholder="Chọn lớp"
            value={lopId}
            onChange={(id) =>
              neuDaLuu(() => {
                moBai(null);
                setThamSo({ lop: id });
              })
            }
            options={(dsLop ?? []).map((c) => ({ value: c.id, label: ghiTenLop(c) }))}
          />
        </div>
      </Card>

      <Card size="small">
        {!dsLop && loiLop ? (
          <LoadError error={loiLop} onRetry={taiLaiLop} />
        ) : (
          <Table
            rowKey="chuongId"
            size="small"
            loading={dsLop?.length !== 0 && !dsChuong && !loi}
            dataSource={dsChuong ?? []}
            columns={cot}
            pagination={false}
            scroll={{ x: 780 }}
            locale={{
              emptyText: (
                <BangRong
                  loading={false}
                  error={loi}
                  text={
                    dsLop?.length === 0
                      ? 'Bạn chưa được phân công lớp nào.'
                      : 'Môn và khối này chưa có danh mục chương. Quản lý cơ sở thêm ở màn hình Lớp học.'
                  }
                  onRetry={taiLai}
                />
              ),
            }}
          />
        )}
      </Card>

      {baiId !== null && chuongDangMo && (
        <Card size="small">
          <BangDiemKhaoSat
            key={baiId}
            baiId={baiId}
            xoaDuoc={chuongDangMo.lanThi.at(-1)?.id === baiId}
            onDaSua={setDaSua}
            onDaLuu={taiLai}
            onDaXoa={() => {
              moBai(null);
              taiLai();
            }}
          />
        </Card>
      )}

      {lopId && chuongXepThi && (
        <XepLanThiModal
          lopHocId={Number(lopId)}
          chuong={chuongXepThi}
          onCancel={() => setChuongXepThi(null)}
          onDaThem={(id) => {
            setChuongXepThi(null);
            moBai(id);
            taiLai();
          }}
        />
      )}
    </Space>
  );
};
