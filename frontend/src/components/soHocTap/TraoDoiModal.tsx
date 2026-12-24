import React from 'react';
import { DatePicker, Form, Input, Modal, Select, Typography } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import type { ApiChiTietSoDto, ApiMucQuanTam } from '../../types/api';
import { NHAN_QUAN_TAM, ghiLienHe, taoLuaChon } from '../../utils/nhanHocTap';

const { Text } = Typography;

interface TraoDoiForm {
  ngayTraoDoi?: Dayjs | null;
  nguoiTraoDoi?: string;
  noiDungTraoDoi?: string;
  mucQuanTam?: ApiMucQuanTam;
  yKienPhuHuynh?: string;
  lyDoKhongLienLac?: string;
}

interface TraoDoiModalProps {
  hocSinh: ApiChiTietSoDto;
  duocSua: boolean;
  onCancel: () => void;
  onXong: (thayDoi: Partial<ApiChiTietSoDto>) => void;
}

/** Ghi lần trao đổi với phụ huynh trong tháng của một học sinh (UC9) */
export const TraoDoiModal: React.FC<TraoDoiModalProps> = ({
  hocSinh,
  duocSua,
  onCancel,
  onXong,
}) => {
  const [form] = Form.useForm<TraoDoiForm>();

  const xong = (v: TraoDoiForm) =>
    onXong({
      ngayTraoDoi: v.ngayTraoDoi ? v.ngayTraoDoi.format('YYYY-MM-DD') : null,
      nguoiTraoDoi: v.nguoiTraoDoi || null,
      noiDungTraoDoi: v.noiDungTraoDoi || null,
      mucQuanTam: v.mucQuanTam ?? null,
      yKienPhuHuynh: v.yKienPhuHuynh || null,
      lyDoKhongLienLac: v.lyDoKhongLienLac || null,
    });

  return (
    <Modal
      open
      title={`Trao đổi với phụ huynh của ${hocSinh.hoTen}`}
      okText="Xong"
      cancelText={duocSua ? 'Hủy' : 'Đóng'}
      okButtonProps={{ hidden: !duocSua }}
      onOk={form.submit}
      onCancel={onCancel}
    >
      <div style={{ marginBottom: 12 }}>
        {hocSinh.phuHuynh.map((p) => (
          <div key={ghiLienHe(p)}>{ghiLienHe(p)}</div>
        ))}
        {hocSinh.phuHuynh.length === 0 && (
          <Text type="secondary">Hồ sơ chưa có số điện thoại phụ huynh.</Text>
        )}
      </div>
      <Form
        form={form}
        layout="vertical"
        disabled={!duocSua}
        onFinish={xong}
        initialValues={{
          ngayTraoDoi: hocSinh.ngayTraoDoi ? dayjs(hocSinh.ngayTraoDoi) : null,
          nguoiTraoDoi: hocSinh.nguoiTraoDoi ?? '',
          noiDungTraoDoi: hocSinh.noiDungTraoDoi ?? '',
          mucQuanTam: hocSinh.mucQuanTam ?? undefined,
          yKienPhuHuynh: hocSinh.yKienPhuHuynh ?? '',
          lyDoKhongLienLac: hocSinh.lyDoKhongLienLac ?? '',
        }}
      >
        <Form.Item label="Ngày trao đổi" name="ngayTraoDoi">
          <DatePicker
            format="DD/MM/YYYY"
            style={{ width: '100%' }}
            disabledDate={(d) => d.isAfter(dayjs(), 'day')}
          />
        </Form.Item>
        <Form.Item label="Người trao đổi" name="nguoiTraoDoi">
          <Input maxLength={100} placeholder="Ví dụ: Mẹ" />
        </Form.Item>
        <Form.Item label="Nội dung trao đổi" name="noiDungTraoDoi">
          <Input.TextArea rows={3} maxLength={2000} />
        </Form.Item>
        <Form.Item label="Ý kiến phụ huynh" name="yKienPhuHuynh">
          <Input.TextArea rows={2} maxLength={2000} />
        </Form.Item>
        <Form.Item label="Mức quan tâm" name="mucQuanTam">
          <Select allowClear options={taoLuaChon(NHAN_QUAN_TAM)} />
        </Form.Item>
        <Form.Item
          label="Lý do không liên lạc được"
          name="lyDoKhongLienLac"
          extra="Chỉ ghi khi chưa trao đổi được với phụ huynh."
        >
          <Input maxLength={200} />
        </Form.Item>
      </Form>
    </Modal>
  );
};
