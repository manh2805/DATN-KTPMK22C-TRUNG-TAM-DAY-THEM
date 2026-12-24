import React, { useEffect, useState } from 'react';
import {
  Alert,
  Button,
  Checkbox,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Select,
  Space,
} from 'antd';
import { MinusCircleOutlined, PlusOutlined } from '@ant-design/icons';
import { message } from 'antd';
import dayjs from 'dayjs';
import { ApiRequestError, applyServerErrorsToForm } from '../../api/client';
import { createStudentProfile, updateStudentProfile } from '../../api/hoSoHocSinhApi';
import type { ApiMonHoc } from '../../types/api';
import type { GradeLevel, StudentParentEntry, StudentProfile } from '../../types';
import { formatDateVN } from '../../utils/format';

interface HoSoFormModalProps {
  open: boolean;
  campusId: string;
  subjectCatalog: ApiMonHoc[];
  editingStudent?: StudentProfile | null;
  onCancel: () => void;
  onSaved: () => void;
}

/** Modal thêm mới hoặc chỉnh sửa thông tin hồ sơ học sinh (UC3) */
export const HoSoFormModal: React.FC<HoSoFormModalProps> = ({
  open,
  campusId,
  subjectCatalog,
  editingStudent,
  onCancel,
  onSaved,
}) => {
  const [form] = Form.useForm();
  const [saving, setSaving] = useState(false);
  const [duplicateWarning, setDuplicateWarning] = useState<string | null>(null);
  const [allowDuplicate, setAllowDuplicate] = useState(false);
  const depositAmount = Form.useWatch(['datCoc', 'soTien'], form) as number | null | undefined;
  const isEdit = Boolean(editingStudent);

  useEffect(() => {
    if (!open) return;
    if (editingStudent) {
      form.setFieldsValue({
        hoTen: editingStudent.fullName,
        truong: editingStudent.schoolName,
        khoi: editingStudent.grade,
        diaChi: editingStudent.address ?? '',
        ghiChu: editingStudent.note ?? '',
        phuHuynh: editingStudent.parents.map((p) => ({
          id: p.id ?? null,
          hoTen: p.fullName,
          soDienThoai: p.phone,
          quanHe: p.relation,
        })),
      });
    } else {
      form.resetFields();
      form.setFieldsValue({
        khoi: 9,
        ngayDangKy: dayjs(),
        hocPhanHoa: false,
        phuHuynh: [{ id: null, hoTen: '', soDienThoai: '', quanHe: 'Bo' }],
        datCoc: { ngayNop: dayjs(), hinhThuc: 'TienMat' },
      });
    }
  }, [open, editingStudent, form]);

  const handleClose = () => {
    setDuplicateWarning(null);
    setAllowDuplicate(false);
    form.resetFields();
    onCancel();
  };

  // Sửa họ tên hoặc phụ huynh thì bỏ xác nhận cũ, để lần lưu sau máy chủ kiểm tra trùng lại
  const handleValuesChange = (changed: Record<string, unknown>) => {
    if (allowDuplicate && ('hoTen' in changed || 'phuHuynh' in changed)) {
      setDuplicateWarning(null);
      setAllowDuplicate(false);
    }
  };

  const handleSubmit = async () => {
    let values;
    try {
      values = await form.validateFields();
    } catch {
      return;
    }

    const parentInputs: StudentParentEntry[] = (
      (values.phuHuynh as {
        id?: number | null;
        hoTen: string;
        soDienThoai: string;
        quanHe: 'Bo' | 'Me' | 'Khac';
      }[]) ?? []
    ).map((p) => ({
      id: p.id ?? null,
      fullName: p.hoTen,
      phone: p.soDienThoai,
      relation: p.quanHe,
    }));

    setSaving(true);
    try {
      if (editingStudent) {
        await updateStudentProfile(editingStudent.id, {
          fullName: values.hoTen,
          schoolName: values.truong,
          grade: values.khoi as GradeLevel,
          address: values.diaChi,
          note: values.ghiChu,
          parents: parentInputs,
        });
        message.success('Đã cập nhật thông tin hồ sơ học sinh.');
      } else {
        const selectedIds = (values.monHocIds as number[]) ?? [];

        const rawDeposit = values.datCoc as
          | { soTien?: number | null; ngayNop?: dayjs.Dayjs; hinhThuc?: 'TienMat' | 'ChuyenKhoan' }
          | undefined;

        const created = await createStudentProfile({
          fullName: values.hoTen,
          schoolName: values.truong,
          grade: values.khoi as GradeLevel,
          address: values.diaChi,
          note: values.ghiChu,
          campusId,
          registeredDate: values.ngayDangKy
            ? formatDateVN(values.ngayDangKy)
            : formatDateVN(dayjs()),
          monHocIds: selectedIds,
          hocPhanHoa: Boolean(values.hocPhanHoa),
          parents: parentInputs,
          deposit:
            rawDeposit?.soTien && Number(rawDeposit.soTien) > 0
              ? {
                  amount: Number(rawDeposit.soTien),
                  paidDate: formatDateVN(rawDeposit.ngayNop ?? dayjs()),
                  method: rawDeposit.hinhThuc ?? 'TienMat',
                }
              : null,
          confirmDuplicate: allowDuplicate,
        });
        message.success(`Đã tạo hồ sơ ${created.fullName} với mã ${created.studentCode}.`);
      }

      setDuplicateWarning(null);
      setAllowDuplicate(false);
      form.resetFields();
      onSaved();
    } catch (err) {
      if (err instanceof ApiRequestError && err.status === 409) {
        const hasDupKey =
          Boolean(err.errors?.xacNhanTrung) ||
          Boolean(err.errors?.XacNhanTrung) ||
          err.title.toLowerCase().includes('trùng');
        if (hasDupKey && !allowDuplicate) {
          setDuplicateWarning(err.title);
          setAllowDuplicate(true);
          return;
        }
      }
      applyServerErrorsToForm(form, err);
    } finally {
      setSaving(false);
    }
  };

  return (
    <Modal
      title={isEdit ? `Sửa hồ sơ ${editingStudent?.studentCode}` : 'Thêm hồ sơ học sinh mới'}
      open={open}
      onCancel={handleClose}
      onOk={() => void handleSubmit()}
      okText={allowDuplicate ? 'Vẫn tạo hồ sơ mới' : isEdit ? 'Lưu thay đổi' : 'Lưu hồ sơ'}
      confirmLoading={saving}
      width={720}
    >
      <Space orientation="vertical" size={12} style={{ width: '100%' }}>
        {duplicateWarning && (
          <Alert
            type="warning"
            showIcon
            title={duplicateWarning}
            description='Nếu chắc chắn là học sinh khác, bấm "Vẫn tạo hồ sơ mới" để xác nhận.'
          />
        )}

        <Form form={form} layout="vertical" onValuesChange={handleValuesChange}>
          <Row gutter={12}>
            <Col xs={24} sm={12}>
              <Form.Item
                label="Họ tên học sinh"
                name="hoTen"
                rules={[{ required: true, message: 'Vui lòng nhập họ tên học sinh' }]}
              >
                <Input placeholder="Ví dụ: Học sinh 25" />
              </Form.Item>
            </Col>
            <Col xs={24} sm={12}>
              <Form.Item label="Trường đang học" name="truong">
                <Input placeholder="Ví dụ: THCS Mẫu A" />
              </Form.Item>
            </Col>
            <Col xs={12} sm={8}>
              <Form.Item label="Khối" name="khoi" rules={[{ required: true }]}>
                <Select options={[6, 7, 8, 9].map((g) => ({ value: g, label: `Khối ${g}` }))} />
              </Form.Item>
            </Col>
            <Col xs={12} sm={16}>
              <Form.Item label="Địa chỉ" name="diaChi">
                <Input placeholder="Ví dụ: Quận Cầu Giấy, Hà Nội" />
              </Form.Item>
            </Col>
          </Row>

          {!isEdit && (
            <Row gutter={12}>
              <Col xs={24} sm={12}>
                <Form.Item
                  label="Môn đăng ký"
                  name="monHocIds"
                  rules={[{ required: true, message: 'Chọn ít nhất một môn' }]}
                >
                  <Select
                    mode="multiple"
                    placeholder="Chọn môn học..."
                    options={subjectCatalog.map((m) => ({ value: m.id, label: m.tenMon }))}
                  />
                </Form.Item>
              </Col>
              <Col xs={12} sm={6}>
                <Form.Item label="Ngày đăng ký" name="ngayDangKy">
                  <DatePicker format="DD/MM/YYYY" style={{ width: '100%' }} />
                </Form.Item>
              </Col>
              <Col xs={12} sm={6}>
                <Form.Item label=" " name="hocPhanHoa" valuePropName="checked">
                  <Checkbox>Học lớp phân hóa</Checkbox>
                </Form.Item>
              </Col>
            </Row>
          )}

          <Form.Item label="Phụ huynh" style={{ marginBottom: 8 }}>
            <Form.List name="phuHuynh">
              {(fields, { add, remove }) => (
                <Space orientation="vertical" size={8} style={{ width: '100%' }}>
                  {fields.map((field, index) => (
                    <Row key={field.key} gutter={8} align="top">
                      <Form.Item name={[field.name, 'id']} hidden>
                        <Input />
                      </Form.Item>
                      <Col xs={24} sm={9}>
                        <Form.Item
                          name={[field.name, 'hoTen']}
                          rules={[{ required: true, message: 'Nhập họ tên phụ huynh' }]}
                          style={{ marginBottom: 0 }}
                        >
                          <Input placeholder={`Họ tên phụ huynh ${index + 1}`} />
                        </Form.Item>
                      </Col>
                      <Col xs={10} sm={6}>
                        <Form.Item
                          name={[field.name, 'quanHe']}
                          rules={[{ required: true, message: 'Chọn quan hệ' }]}
                          style={{ marginBottom: 0 }}
                        >
                          <Select
                            options={[
                              { value: 'Bo', label: 'Bố' },
                              { value: 'Me', label: 'Mẹ' },
                              { value: 'Khac', label: 'Khác' },
                            ]}
                          />
                        </Form.Item>
                      </Col>
                      <Col xs={11} sm={7}>
                        <Form.Item
                          name={[field.name, 'soDienThoai']}
                          rules={[
                            { required: true, message: 'Nhập SĐT' },
                            { pattern: /^0\d{9}$/, message: 'Gồm 10 số bắt đầu bằng 0' },
                          ]}
                          style={{ marginBottom: 0 }}
                        >
                          <Input placeholder="0900000031" />
                        </Form.Item>
                      </Col>
                      <Col xs={3} sm={2} style={{ textAlign: 'center', paddingTop: 4 }}>
                        {fields.length > 1 && (
                          <Button
                            type="text"
                            danger
                            icon={<MinusCircleOutlined />}
                            onClick={() => remove(field.name)}
                            aria-label="Xóa phụ huynh"
                          />
                        )}
                      </Col>
                    </Row>
                  ))}
                  <Button
                    type="dashed"
                    icon={<PlusOutlined />}
                    onClick={() => add({ id: null, hoTen: '', soDienThoai: '', quanHe: 'Me' })}
                    block
                  >
                    Thêm phụ huynh
                  </Button>
                </Space>
              )}
            </Form.List>
          </Form.Item>

          {!isEdit && (
            <Row gutter={12}>
              <Col xs={24} sm={8}>
                <Form.Item label="Tiền đặt cọc (đ)" name={['datCoc', 'soTien']}>
                  <InputNumber
                    style={{ width: '100%' }}
                    min={0}
                    step={100000}
                    placeholder="Bỏ trống nếu chưa cọc"
                  />
                </Form.Item>
              </Col>
              {Boolean(depositAmount && depositAmount > 0) && (
                <>
                  <Col xs={12} sm={8}>
                    <Form.Item label="Ngày nộp cọc" name={['datCoc', 'ngayNop']}>
                      <DatePicker format="DD/MM/YYYY" style={{ width: '100%' }} />
                    </Form.Item>
                  </Col>
                  <Col xs={12} sm={8}>
                    <Form.Item label="Hình thức nộp" name={['datCoc', 'hinhThuc']}>
                      <Select
                        options={[
                          { value: 'TienMat', label: 'Tiền mặt' },
                          { value: 'ChuyenKhoan', label: 'Chuyển khoản' },
                        ]}
                      />
                    </Form.Item>
                  </Col>
                </>
              )}
            </Row>
          )}

          <Form.Item label="Ghi chú" name="ghiChu" style={{ marginBottom: 0 }}>
            <Input.TextArea rows={2} placeholder="Ghi chú thêm (nếu có)..." />
          </Form.Item>
        </Form>
      </Space>
    </Modal>
  );
};
