import React, { useEffect, useState } from 'react';
import { Button, Form, Input, InputNumber, message, Modal, Select, Space, Table } from 'antd';
import { applyServerErrorsToForm, getErrorText } from '../../api/client';
import { layChuong, luuChuong } from '../../api/khaoSatApi';
import type { ApiChuongDto, ApiMonHoc } from '../../types/api';
import { BangRong } from '../BangRong';

interface DanhMucChuongModalProps {
  monHoc: ApiMonHoc[];
  onCancel: () => void;
}

/** Danh mục chương theo môn và khối, dùng khi xếp lịch thi khảo sát (UC8) */
export const DanhMucChuongModal: React.FC<DanhMucChuongModalProps> = ({ monHoc, onCancel }) => {
  const [form] = Form.useForm<{ thuTu: number; tenChuong: string }>();
  const [monHocId, setMonHocId] = useState(monHoc[0]?.id ?? 0);
  const [khoi, setKhoi] = useState(9);
  const [dsChuong, setDsChuong] = useState<ApiChuongDto[]>([]);
  const [dangTai, setDangTai] = useState(true);
  const [loi, setLoi] = useState<string | null>(null);
  const [lanTai, setLanTai] = useState(0);
  const [dangSua, setDangSua] = useState<ApiChuongDto | null>(null);
  const [dangLuu, setDangLuu] = useState(false);

  useEffect(() => {
    let active = true;
    layChuong(monHocId, khoi)
      .then((ds) => {
        if (!active) return;
        setDsChuong(ds);
        setLoi(null);
        // Gợi ý số thứ tự kế tiếp cho chương mới
        form.setFieldsValue({ thuTu: (ds.at(-1)?.thuTu ?? 0) + 1, tenChuong: '' });
      })
      .catch((err: unknown) => {
        if (!active) return;
        setDsChuong([]);
        setLoi(getErrorText(err));
      })
      .finally(() => {
        if (active) setDangTai(false);
      });
    return () => {
      active = false;
    };
  }, [monHocId, khoi, lanTai, form]);

  const taiLai = () => {
    setDangSua(null);
    setDangTai(true);
    setLanTai((n) => n + 1);
  };

  const luu = async (v: { thuTu: number; tenChuong: string }) => {
    setDangLuu(true);
    try {
      await luuChuong(dangSua?.id ?? null, { ...v, monHocId, khoi });
      message.success(dangSua ? 'Đã sửa chương.' : 'Đã thêm chương.');
      taiLai();
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setDangLuu(false);
    }
  };

  return (
    <Modal open title="Danh mục chương" footer={null} onCancel={onCancel} width={560}>
      <Space style={{ marginBottom: 12 }}>
        <Select
          style={{ width: 160 }}
          value={monHocId}
          onChange={(v) => {
            setMonHocId(v);
            taiLai();
          }}
          options={monHoc.map((m) => ({ value: m.id, label: m.tenMon }))}
        />
        <Select
          style={{ width: 110 }}
          value={khoi}
          onChange={(v) => {
            setKhoi(v);
            taiLai();
          }}
          options={[6, 7, 8, 9].map((k) => ({ value: k, label: `Khối ${k}` }))}
        />
      </Space>
      <Table
        rowKey="id"
        size="small"
        loading={dangTai}
        dataSource={dsChuong}
        pagination={false}
        locale={{
          emptyText: (
            <BangRong
              loading={dangTai}
              error={loi}
              text="Môn và khối này chưa có chương nào."
              onRetry={taiLai}
            />
          ),
        }}
        columns={[
          { title: 'Thứ tự', dataIndex: 'thuTu', width: 75 },
          { title: 'Tên chương', dataIndex: 'tenChuong' },
          {
            title: '',
            key: 'sua',
            width: 65,
            render: (_: unknown, c: ApiChuongDto) => (
              <Button
                size="small"
                onClick={() => {
                  setDangSua(c);
                  form.setFieldsValue({ thuTu: c.thuTu, tenChuong: c.tenChuong ?? '' });
                }}
              >
                Sửa
              </Button>
            ),
          },
        ]}
      />
      <Form
        form={form}
        layout="inline"
        style={{ marginTop: 16, rowGap: 8 }}
        onFinish={(v) => void luu(v)}
      >
        <Form.Item
          name="thuTu"
          style={{ width: 90 }}
          rules={[{ required: true, message: 'Nhập thứ tự' }]}
        >
          <InputNumber min={1} max={100} style={{ width: 70 }} />
        </Form.Item>
        <Form.Item
          name="tenChuong"
          style={{ flex: 1, minWidth: 180 }}
          rules={[{ required: true, whitespace: true, message: 'Nhập tên chương' }]}
        >
          <Input maxLength={150} placeholder="Tên chương" />
        </Form.Item>
        <Button type="primary" htmlType="submit" loading={dangLuu}>
          {dangSua ? 'Lưu' : 'Thêm chương'}
        </Button>
        {dangSua && (
          <Button style={{ marginLeft: 8 }} onClick={taiLai}>
            Thôi
          </Button>
        )}
      </Form>
    </Modal>
  );
};
