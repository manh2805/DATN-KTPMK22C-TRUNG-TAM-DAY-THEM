import React, { useEffect, useState } from 'react';
import {
  Alert,
  Button,
  Card,
  Checkbox,
  DatePicker,
  Input,
  message,
  Modal,
  Popconfirm,
  Select,
  Space,
  Tag,
  Typography,
} from 'antd';
import { LockOutlined, SaveOutlined, UnlockOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import { Link, useSearchParams } from 'react-router';
import { getErrorText, showApiError } from '../api/client';
import { chotSoHocTap, laySoHocTap, luuSoHocTap, moLaiSoHocTap } from '../api/soHocTapApi';
import { BangNhap, type CotNhap } from '../components/BangNhap';
import { BangRong } from '../components/BangRong';
import { MoLaiSoModal } from '../components/soHocTap/MoLaiSoModal';
import { TraoDoiModal } from '../components/soHocTap/TraoDoiModal';
import { TenHocSinh } from '../components/TenHocSinh';
import { useAuth } from '../context/useAuth';
import { ghiTenLop, useLopDangMo } from '../hooks/useLopDangMo';
import { useSuaDong } from '../hooks/useSuaDong';
import type { ApiChiTietSoDto, ApiSoHocTapDto } from '../types/api';
import { duongDanDiemDanh, ghiTrangThaiBuoi } from '../utils/buoiHoc';
import { formatDateVN, formatScoreVN } from '../utils/format';
import { NHAN_TIEP_THU, taoLuaChon } from '../utils/nhanHocTap';

const { Title, Text } = Typography;

/** Những phần còn thiếu nên chưa chốt sổ được. Em tiếp thu chậm phải có đủ nhận xét và trao đổi. */
function conThieu(d: ApiChiTietSoDto): string[] {
  if (!d.mucTiepThu) return ['mức tiếp thu'];
  if (d.mucTiepThu !== 'Cham' && d.mucTiepThu !== 'RatCham') return [];
  const thieu: string[] = [];
  if (!d.nhanXet?.trim()) thieu.push('nhận xét');
  if (!d.giaiPhap?.trim()) thieu.push('giải pháp');
  if (!(d.ngayTraoDoi && d.noiDungTraoDoi) && !d.lyDoKhongLienLac) {
    thieu.push('trao đổi với phụ huynh');
  }
  return thieu;
}

/** Màn hình Sổ học tập tháng: số liệu, đánh giá và chốt sổ (UC9) */
export const SoHocTapThangPage: React.FC = () => {
  const { session } = useAuth();
  const { dsLop, loi: loiLop, taiLai: taiLaiLop } = useLopDangMo(session?.currentCampusId ?? '1');
  const [thamSo, setThamSo] = useSearchParams();
  const lopId = (dsLop?.find((c) => c.id === thamSo.get('lop')) ?? dsLop?.[0])?.id;
  const thang = thamSo.get('thang') ?? dayjs().format('YYYY-MM');
  const [namSo, thangSo] = thang.split('-').map(Number);

  const khoa = `${lopId}/${thang}`; // Để không hiện nhầm sổ của lớp hoặc tháng vừa đổi
  const [duLieu, setDuLieu] = useState<{ khoa: string; so: ApiSoHocTapDto } | null>(null);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);
  const [dangLuu, setDangLuu] = useState(false);
  const [emTraoDoi, setEmTraoDoi] = useState<ApiChiTietSoDto | null>(null);
  const [hoiMoLai, setHoiMoLai] = useState(false);
  const { phanSua, suaDong, boPhanSua, daSua } = useSuaDong<ApiChiTietSoDto>();

  useEffect(() => {
    if (!lopId) return;
    let active = true;
    laySoHocTap(Number(lopId), namSo, thangSo)
      .then((so) => {
        if (!active) return;
        setDuLieu({ khoa, so });
        setLoi(null);
      })
      .catch((err: unknown) => {
        if (active) setLoi(getErrorText(err));
      });
    return () => {
      active = false;
    };
  }, [lopId, namSo, thangSo, khoa, lanTai]);

  const so = duLieu?.khoa === khoa ? duLieu.so : null;
  const duocSua = so?.duocSua ?? false;
  const cacDong = (so?.hocSinh ?? []).map((h) => ({ ...h, ...phanSua[h.hocSinhId] }));
  const soEmThieu = cacDong.filter((d) => conThieu(d).length > 0).length;

  const doiSo = (lopMoi: string | undefined, thangMoi: string) => {
    const doi = () => {
      boPhanSua();
      setLoi(null);
      setThamSo(lopMoi ? { lop: lopMoi, thang: thangMoi } : { thang: thangMoi });
    };
    if (!daSua) {
      doi();
      return;
    }
    Modal.confirm({
      title: 'Bỏ phần chưa lưu?',
      content: 'Sổ đang mở còn thay đổi chưa lưu.',
      okText: 'Bỏ và chuyển',
      cancelText: 'Ở lại',
      onOk: doi,
    });
  };

  /** Lưu các dòng vừa sửa, trả về false khi máy chủ không nhận */
  const luu = async (): Promise<boolean> => {
    if (!daSua) return true;
    setDangLuu(true);
    try {
      const soMoi = await luuSoHocTap(
        Number(lopId),
        namSo,
        thangSo,
        cacDong
          .filter((d) => phanSua[d.hocSinhId])
          .map((d) => ({
            hocSinhId: d.hocSinhId,
            mucTiepThu: d.mucTiepThu,
            tangCuong: d.tangCuong,
            nhanXet: d.nhanXet,
            giaiPhap: d.giaiPhap,
            nguoiTraoDoi: d.nguoiTraoDoi,
            ngayTraoDoi: d.ngayTraoDoi,
            noiDungTraoDoi: d.noiDungTraoDoi,
            mucQuanTam: d.mucQuanTam,
            yKienPhuHuynh: d.yKienPhuHuynh,
            lyDoKhongLienLac: d.lyDoKhongLienLac,
          })),
      );
      setDuLieu({ khoa, so: soMoi });
      boPhanSua();
      return true;
    } catch (err) {
      showApiError(err);
      return false;
    } finally {
      setDangLuu(false);
    }
  };

  const bamLuu = async () => {
    if (await luu()) message.success('Đã lưu sổ học tập.');
  };

  const chot = async () => {
    if (!(await luu())) return;
    setDangLuu(true);
    try {
      setDuLieu({ khoa, so: await chotSoHocTap(Number(lopId), namSo, thangSo) });
      message.success(`Đã chốt sổ tháng ${thangSo}/${namSo}.`);
    } catch (err) {
      showApiError(err);
    } finally {
      setDangLuu(false);
    }
  };

  const moLai = async (lyDo: string) => {
    setDuLieu({ khoa, so: await moLaiSoHocTap(Number(lopId), namSo, thangSo, lyDo) });
    setHoiMoLai(false);
    message.success('Đã mở lại sổ.');
  };

  const cot: CotNhap<ApiChiTietSoDto>[] = [
    {
      key: 'ten',
      title: 'Học sinh',
      width: 160,
      render: (d, i) => (
        <>
          <TenHocSinh viTri={i} maHs={d.maHs} hoTen={d.hoTen} />
          {d.goiYYeu && <Tag color="red">Điểm thấp liên tục</Tag>}
        </>
      ),
    },
    {
      key: 'soLieu',
      title: 'Số liệu tháng',
      width: 140,
      render: (d) => (
        <div style={{ fontSize: 13 }}>
          <div>
            Trung bình <Text strong>{formatScoreVN(d.diemTrungBinh)}</Text>
          </div>
          {d.xepHang !== null && <div>Hạng {d.xepHang}</div>}
          <div>
            Nghỉ {d.soBuoiNghi} buổi, {d.soLoi} lỗi
          </div>
          {d.soLoiDacBiet > 0 && <Text type="danger">{d.soLoiDacBiet} lỗi đặc biệt</Text>}
        </div>
      ),
    },
    {
      key: 'tiepThu',
      title: 'Mức tiếp thu',
      width: 140,
      render: (d) => (
        <Space orientation="vertical" size={4} style={{ width: '100%' }}>
          <Select
            size="small"
            allowClear
            style={{ width: '100%' }}
            disabled={!duocSua}
            placeholder="Chọn mức"
            value={d.mucTiepThu ?? undefined}
            onChange={(v) => suaDong(d.hocSinhId, { mucTiepThu: v ?? null })}
            options={taoLuaChon(NHAN_TIEP_THU)}
          />
          <Checkbox
            disabled={!duocSua}
            checked={d.tangCuong}
            onChange={(e) => suaDong(d.hocSinhId, { tangCuong: e.target.checked })}
          >
            <span style={{ fontSize: 12 }}>Học tăng cường</span>
          </Checkbox>
        </Space>
      ),
    },
    {
      key: 'nhanXet',
      title: 'Nhận xét',
      width: 190,
      render: (d) => (
        <Input.TextArea
          autoSize={{ minRows: 2, maxRows: 6 }}
          maxLength={2000}
          disabled={!duocSua}
          value={d.nhanXet ?? ''}
          onChange={(e) => suaDong(d.hocSinhId, { nhanXet: e.target.value })}
        />
      ),
    },
    {
      key: 'giaiPhap',
      title: 'Giải pháp',
      width: 180,
      render: (d) => (
        <Input.TextArea
          autoSize={{ minRows: 2, maxRows: 6 }}
          maxLength={2000}
          disabled={!duocSua}
          value={d.giaiPhap ?? ''}
          onChange={(e) => suaDong(d.hocSinhId, { giaiPhap: e.target.value })}
        />
      ),
    },
    {
      key: 'traoDoi',
      title: 'Trao đổi phụ huynh',
      width: 160,
      render: (d) => (
        <Space orientation="vertical" size={4} style={{ width: '100%' }}>
          <Button size="small" onClick={() => setEmTraoDoi(d)}>
            {duocSua ? 'Ghi trao đổi' : 'Xem trao đổi'}
          </Button>
          {d.ngayTraoDoi && (
            <Text style={{ fontSize: 12 }}>
              {formatDateVN(d.ngayTraoDoi)}: {d.noiDungTraoDoi || 'chưa ghi nội dung'}
            </Text>
          )}
          {d.lyDoKhongLienLac && (
            <Text type="secondary" style={{ fontSize: 12 }}>
              Không liên lạc được: {d.lyDoKhongLienLac}
            </Text>
          )}
          {duocSua && conThieu(d).length > 0 && (
            <Text type="warning" style={{ fontSize: 12 }}>
              Còn thiếu {conThieu(d).join(', ')}
            </Text>
          )}
        </Space>
      ),
    },
  ];

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Card size="small">
        <Title level={4} style={{ margin: 0 }}>
          Sổ học tập tháng
        </Title>
        <Text type="secondary">
          Em tiếp thu chậm hoặc rất chậm phải có nhận xét, giải pháp và trao đổi với phụ huynh mới
          chốt được sổ.
        </Text>
        <Space wrap style={{ marginTop: 12, width: '100%' }}>
          <Select
            style={{ minWidth: 200 }}
            loading={!dsLop && !loiLop}
            placeholder="Chọn lớp"
            value={lopId}
            onChange={(id) => doiSo(id, thang)}
            options={(dsLop ?? []).map((c) => ({ value: c.id, label: ghiTenLop(c) }))}
          />
          <DatePicker
            picker="month"
            format="MM/YYYY"
            allowClear={false}
            value={dayjs(`${thang}-01`)}
            onChange={(d) => {
              if (d) doiSo(lopId, d.format('YYYY-MM'));
            }}
          />
          {so && (
            <Tag color={so.trangThai === 'DaChot' ? 'green' : 'gold'}>
              {so.trangThai === 'DaChot' ? 'Đã chốt' : 'Đang lập'}
            </Tag>
          )}
        </Space>
      </Card>

      {so?.trangThai === 'DaChot' && (
        <Alert
          type="success"
          showIcon
          title={`Sổ đã chốt bởi ${so.nguoiChot ?? 'người phụ trách'} lúc ${dayjs(so.ngayChot)
            .tz('Asia/Ho_Chi_Minh')
            .format('HH:mm DD/MM/YYYY')}. Điểm danh và điểm của tháng không sửa được nữa.`}
          action={
            <Button size="small" icon={<UnlockOutlined />} onClick={() => setHoiMoLai(true)}>
              Mở lại sổ
            </Button>
          }
        />
      )}
      {so && so.buoiThieu.length > 0 && (
        <Alert
          type="warning"
          showIcon
          title="Các buổi còn thiếu dữ liệu, cần nhập đủ trước khi chốt sổ"
          description={
            <Space wrap size={[12, 4]}>
              {so.buoiThieu.map((b) => (
                <Link key={b.id} to={duongDanDiemDanh(b)}>
                  {formatDateVN(b.ngay)} ({ghiTrangThaiBuoi(b).chu.toLowerCase()})
                </Link>
              ))}
            </Space>
          }
        />
      )}

      <Card size="small">
        {duocSua && (
          <Space wrap style={{ width: '100%', justifyContent: 'space-between', marginBottom: 12 }}>
            <Text type="secondary">
              {soEmThieu > 0
                ? `Còn ${soEmThieu}/${cacDong.length} học sinh chưa đánh giá đủ.`
                : 'Đã đánh giá đủ học sinh trong lớp.'}
            </Text>
            <Space wrap>
              <Button
                icon={<SaveOutlined />}
                loading={dangLuu}
                disabled={!daSua}
                onClick={() => void bamLuu()}
              >
                Lưu nháp
              </Button>
              <Popconfirm
                title={`Chốt sổ tháng ${thangSo}/${namSo}?`}
                description="Sau khi chốt không sửa được điểm danh và điểm của tháng."
                okText="Chốt sổ"
                cancelText="Hủy"
                onConfirm={chot}
              >
                <Button type="primary" icon={<LockOutlined />} disabled={cacDong.length === 0}>
                  Chốt sổ
                </Button>
              </Popconfirm>
            </Space>
          </Space>
        )}
        <BangNhap
          cot={cot}
          duLieu={cacDong}
          loading={(!dsLop && !loiLop) || (Boolean(lopId) && !so && !loi)}
          rongText={
            <BangRong
              loading={false}
              error={loiLop ?? loi}
              text={
                dsLop?.length === 0
                  ? 'Bạn chưa được phân công lớp nào.'
                  : `Lớp chưa có buổi học trong tháng ${thangSo}/${namSo}.`
              }
              onRetry={() => {
                setLoi(null);
                if (dsLop) setLanTai((n) => n + 1);
                else taiLaiLop();
              }}
            />
          }
        />
      </Card>

      {emTraoDoi && (
        <TraoDoiModal
          hocSinh={emTraoDoi}
          duocSua={duocSua}
          onCancel={() => setEmTraoDoi(null)}
          onXong={(thayDoi) => {
            suaDong(emTraoDoi.hocSinhId, thayDoi);
            setEmTraoDoi(null);
          }}
        />
      )}
      {hoiMoLai && <MoLaiSoModal onCancel={() => setHoiMoLai(false)} onMoLai={moLai} />}
    </Space>
  );
};
