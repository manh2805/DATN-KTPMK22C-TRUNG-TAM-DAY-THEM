import React, { useEffect, useState } from 'react';
import { Button, Col, Form, Input, message, Modal, Row, Select, Space } from 'antd';
import { MinusCircleOutlined, PlusOutlined } from '@ant-design/icons';
import { applyServerErrorsToForm } from '../../api/client';
import { createStaffAccount, updateStaffAccount } from '../../api/taiKhoanApi';
import { normalizeApiRoleCode } from '../../api/authApi';
import type { ApiCoSo, ApiVaiTro } from '../../types/api';
import type { StaffAccount } from '../../types';

interface TaiKhoanModalProps {
  open: boolean;
  editingAccount: StaffAccount | null;
  roleCatalog: ApiVaiTro[];
  campusCatalog: ApiCoSo[];
  onCancel: () => void;
  onSaved: (tempPwdInfo?: { username: string; tempPassword: string }) => void;
}

export const TaiKhoanModal: React.FC<TaiKhoanModalProps> = ({
  open,
  editingAccount,
  roleCatalog,
  campusCatalog,
  onCancel,
  onSaved,
}) => {
  const [form] = Form.useForm();
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!open) return;
    if (editingAccount) {
      const rows = (editingAccount.campusRoles ?? []).map((cr) => {
        // Mã vai trò gửi lên phải là mã trong danh mục. Chưa tải được danh mục thì để trống.
        const matchedRole = roleCatalog.find(
          (rc) => normalizeApiRoleCode(rc.maVaiTro) === cr.role,
        )?.maVaiTro;
        return {
          maVaiTro: matchedRole,
          coSoId: cr.campusId ?? undefined,
        };
      });
      form.setFieldsValue({
        hoTen: editingAccount.fullName,
        soDienThoai: editingAccount.phone ?? '',
        tenDangNhap: editingAccount.username,
        vaiTro:
          rows.length > 0 ? rows : [{ maVaiTro: roleCatalog[0]?.maVaiTro, coSoId: undefined }],
      });
    } else {
      form.resetFields();
      const defaultRole =
        roleCatalog.find((r) => normalizeApiRoleCode(r.maVaiTro) === 'GV')?.maVaiTro ??
        roleCatalog[0]?.maVaiTro;
      const defaultCampus = campusCatalog[0] ? String(campusCatalog[0].id) : undefined;
      form.setFieldsValue({
        vaiTro: [{ maVaiTro: defaultRole, coSoId: defaultCampus }],
      });
    }
  }, [open, editingAccount, roleCatalog, campusCatalog, form]);

  const handleSave = async () => {
    let values;
    try {
      values = await form.validateFields();
    } catch {
      return;
    }

    const roleAssignments = ((values.vaiTro as { maVaiTro: string; coSoId?: string }[]) ?? []).map(
      (item) => ({
        roleCode: item.maVaiTro,
        campusId: item.coSoId ?? null,
      }),
    );

    setSaving(true);
    try {
      if (editingAccount) {
        const res = await updateStaffAccount(editingAccount.id, {
          fullName: values.hoTen,
          phone: values.soDienThoai,
          roleAssignments,
        });
        message.success(res.message);
        onSaved();
      } else {
        const res = await createStaffAccount({
          fullName: values.hoTen,
          phone: values.soDienThoai,
          username: values.tenDangNhap,
          roleAssignments,
        });
        message.success(res.message);
        onSaved(
          res.tempPassword && res.username
            ? { username: res.username, tempPassword: res.tempPassword }
            : undefined,
        );
      }
    } catch (err) {
      applyServerErrorsToForm(form, err);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Modal
      title={editingAccount ? `Sửa tài khoản ${editingAccount.username}` : 'Thêm tài khoản mới'}
      open={open}
      onCancel={onCancel}
      onOk={() => void handleSave()}
      okText="Lưu tài khoản"
      confirmLoading={saving}
      width={620}
    >
      <Form form={form} layout="vertical">
        <Row gutter={12}>
          <Col xs={24} sm={12}>
            <Form.Item
              label="Họ tên nhân sự"
              name="hoTen"
              rules={[{ required: true, message: 'Nhập họ tên nhân sự' }]}
            >
              <Input placeholder="Ví dụ: Giáo viên D" />
            </Form.Item>
          </Col>
          <Col xs={24} sm={12}>
            <Form.Item
              label="Số điện thoại"
              name="soDienThoai"
              rules={[
                { pattern: /^(0\d{9,10})?$/, message: 'Số điện thoại gồm 10-11 số bắt đầu bằng 0' },
              ]}
            >
              <Input placeholder="Số mẫu dạng 0900000001" />
            </Form.Item>
          </Col>
        </Row>

        <Form.Item
          label="Tên đăng nhập"
          name="tenDangNhap"
          rules={[
            { required: true, message: 'Nhập tên đăng nhập' },
            {
              pattern: /^[A-Za-z0-9._]{4,50}$/,
              message: 'Từ 4-50 ký tự gồm chữ, số, dấu chấm hoặc gạch dưới',
            },
          ]}
        >
          <Input disabled={Boolean(editingAccount)} placeholder="Ví dụ: gv_d" />
        </Form.Item>

        <Form.List
          name="vaiTro"
          rules={[
            {
              validator: async (_, items) => {
                if (!items || items.length < 1) {
                  return Promise.reject(new Error('Chọn ít nhất một vai trò'));
                }
                return Promise.resolve();
              },
            },
          ]}
        >
          {(fields, { add, remove }, { errors }) => (
            <Space orientation="vertical" size={8} style={{ width: '100%' }}>
              <div style={{ fontWeight: 500 }}>Phân công vai trò theo cơ sở:</div>
              {fields.map(({ key, name, ...restField }) => (
                <Form.Item noStyle shouldUpdate key={key}>
                  {() => {
                    const rowVal = form.getFieldValue(['vaiTro', name]) as
                      | { maVaiTro?: string; coSoId?: string }
                      | undefined;
                    const isQltt = normalizeApiRoleCode(rowVal?.maVaiTro) === 'QLtt';
                    return (
                      <Row gutter={8} align="top">
                        <Col xs={24} sm={11}>
                          <Form.Item
                            {...restField}
                            name={[name, 'maVaiTro']}
                            rules={[{ required: true, message: 'Chọn vai trò' }]}
                            style={{ marginBottom: 6 }}
                          >
                            <Select
                              placeholder="Chọn vai trò"
                              onChange={(val) => {
                                if (normalizeApiRoleCode(val) === 'QLtt') {
                                  form.setFieldValue(['vaiTro', name, 'coSoId'], undefined);
                                }
                              }}
                              options={roleCatalog.map((r) => ({
                                value: r.maVaiTro ?? String(r.id),
                                label: r.tenVaiTro ?? r.maVaiTro ?? String(r.id),
                              }))}
                            />
                          </Form.Item>
                        </Col>
                        <Col xs={20} sm={11}>
                          <Form.Item
                            {...restField}
                            name={[name, 'coSoId']}
                            rules={
                              isQltt
                                ? []
                                : [{ required: true, message: 'Chọn cơ sở cho vai trò này' }]
                            }
                            style={{ marginBottom: 6 }}
                          >
                            <Select
                              disabled={isQltt}
                              placeholder={isQltt ? 'Toàn trung tâm' : 'Chọn cơ sở'}
                              options={campusCatalog.map((c) => ({
                                value: String(c.id),
                                label: c.tenCoSo ?? c.maCoSo ?? `Cơ sở ${c.id}`,
                              }))}
                            />
                          </Form.Item>
                        </Col>
                        <Col xs={4} sm={2}>
                          {fields.length > 1 && (
                            <Button
                              type="text"
                              danger
                              icon={<MinusCircleOutlined />}
                              onClick={() => remove(name)}
                            />
                          )}
                        </Col>
                      </Row>
                    );
                  }}
                </Form.Item>
              ))}
              <Form.ErrorList errors={errors} />
              <Button
                type="dashed"
                onClick={() =>
                  add({
                    maVaiTro: roleCatalog[0]?.maVaiTro,
                    coSoId: campusCatalog[0] ? String(campusCatalog[0].id) : undefined,
                  })
                }
                icon={<PlusOutlined />}
                block
              >
                Thêm dòng vai trò
              </Button>
            </Space>
          )}
        </Form.List>
      </Form>
    </Modal>
  );
};
