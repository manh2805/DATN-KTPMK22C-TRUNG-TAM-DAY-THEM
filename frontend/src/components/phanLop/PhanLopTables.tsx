import React, { useState } from 'react';
import {
  Button,
  Card,
  DatePicker,
  Input,
  Popconfirm,
  Select,
  Space,
  Table,
  Tag,
  Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { CheckCircleOutlined, LogoutOutlined, WarningOutlined } from '@ant-design/icons';
import dayjs, { type Dayjs } from 'dayjs';
import type {
  CatchUpStudent,
  GradeLevel,
  OpenClass,
  SubjectName,
  UnassignedStudent,
} from '../../types';
import { formatEntranceRange, formatScoreVN, parseDecimalScore } from '../../utils/format';
import { formatSchedule } from '../../utils/lichHoc';
import { isPhysics } from '../../utils/monHoc';
import { BangRong } from '../BangRong';
import { buildClassOptions } from './classOptions';

const { Text } = Typography;

interface PhanLopTablesProps {
  grade: GradeLevel;
  subject: SubjectName;
  loading: boolean;
  loadError: string | null;
  onRetry: () => void;
  waitingStudents: UnassignedStudent[];
  catchUpStudents: CatchUpStudent[];
  classes: OpenClass[];
  scoreRawByStudent: Record<string, string>;
  scoreErrByStudent: Record<string, string>;
  selectedClassByStudent: Record<string, string>;
  startDateByStudent: Record<string, Dayjs>;
  submittingId: string | null;
  leavingId: string | null;
  onScoreChange: (studentId: string, raw: string) => void;
  onScoreBlur: (student: UnassignedStudent) => void;
  onSelectClass: (studentId: string, classId: string) => void;
  onSelectStartDate: (studentId: string, date: Dayjs) => void;
  onAssign: (student: UnassignedStudent) => void;
  onMoveToMainClass: (student: CatchUpStudent) => void;
  onJoinCatchUpClass: (student: CatchUpStudent) => void;
  onLeaveCatchUp: (student: CatchUpStudent, leaveDate: Dayjs) => void;
}

/** Ba bảng trong màn hình Phân lớp: chờ phân lớp, lớp đang mở, học sinh đang học đuổi (UC4) */
export const PhanLopTables: React.FC<PhanLopTablesProps> = ({
  grade,
  subject,
  loading,
  loadError,
  onRetry,
  waitingStudents,
  catchUpStudents,
  classes,
  scoreRawByStudent,
  scoreErrByStudent,
  selectedClassByStudent,
  startDateByStudent,
  submittingId,
  leavingId,
  onScoreChange,
  onScoreBlur,
  onSelectClass,
  onSelectStartDate,
  onAssign,
  onMoveToMainClass,
  onJoinCatchUpClass,
  onLeaveCatchUp,
}) => {
  const [leaveDateByStudent, setLeaveDateByStudent] = useState<Record<string, Dayjs>>({});

  const getLeaveDate = (studentId: string): Dayjs => leaveDateByStudent[studentId] ?? dayjs();

  // Điểm đang gõ trong ô, chưa gõ thì lấy điểm xếp lớp máy chủ trả (môn Lý lấy theo điểm Toán)
  const getScore = (student: UnassignedStudent): number | null => {
    const typed = parseDecimalScore(scoreRawByStudent[student.id] ?? '');
    return typed.value ?? student.placementScore;
  };

  const emptyText = (text: string) => (
    <BangRong loading={loading} error={loadError} text={text} onRetry={onRetry} />
  );

  const waitingColumns: ColumnsType<UnassignedStudent> = [
    {
      title: 'Học sinh',
      key: 'student',
      width: 175,
      render: (_, record) => (
        <Space orientation="vertical" size={0}>
          <span>
            <Text strong style={{ whiteSpace: 'nowrap' }}>
              {record.studentCode}
            </Text>{' '}
            — {record.fullName}
          </span>
          {record.schoolName && (
            <Text type="secondary" style={{ fontSize: 12 }}>
              {record.schoolName}
            </Text>
          )}
        </Space>
      ),
    },
    {
      title: `Điểm thi (${subject})`,
      key: 'score',
      width: 165,
      render: (_, record) => {
        const rawVal = scoreRawByStudent[record.id] ?? '';
        const err = scoreErrByStudent[record.id];
        const showMathFallback =
          isPhysics(subject) && record.entranceScore === null && record.placementScore !== null;
        return (
          <Space orientation="vertical" size={2} style={{ width: '100%' }}>
            <Input
              size="small"
              placeholder="Chưa có điểm"
              value={rawVal}
              status={err ? 'error' : undefined}
              onChange={(e) => onScoreChange(record.id, e.target.value)}
              onBlur={() => onScoreBlur(record)}
              onPressEnter={() => onScoreBlur(record)}
            />
            {showMathFallback && (
              <Text type="secondary" style={{ fontSize: 11 }}>
                Xếp lớp: {formatScoreVN(record.placementScore)} (theo điểm Toán)
              </Text>
            )}
            {err && (
              <Text type="danger" style={{ fontSize: 11 }}>
                {err}
              </Text>
            )}
          </Space>
        );
      },
    },
    {
      title: 'Chọn lớp xếp vào',
      key: 'targetClass',
      width: 225,
      render: (_, record) => {
        const chosenId = selectedClassByStudent[record.id];
        const chosenClass = classes.find((c) => c.id === chosenId);
        return (
          <Space orientation="vertical" size={4} style={{ width: '100%' }}>
            <Select
              placeholder="Chọn lớp..."
              style={{ width: '100%' }}
              popupMatchSelectWidth={false} // Để đọc đủ ghi chú của từng lớp
              value={chosenId}
              onChange={(val) => onSelectClass(record.id, val)}
              options={buildClassOptions(classes, getScore(record))}
            />
            {chosenClass?.mustCatchUp && (
              <Text type="warning" style={{ fontSize: 12 }}>
                <WarningOutlined /> Lớp đã học hơn 2 tuần: chuyển sang Học đuổi (sĩ số lớp không
                tăng)
              </Text>
            )}
          </Space>
        );
      },
    },
    {
      title: 'Ngày bắt đầu',
      key: 'startDate',
      width: 145,
      render: (_, record) => (
        <DatePicker
          format="DD/MM/YYYY"
          allowClear={false}
          value={startDateByStudent[record.id] ?? dayjs()}
          onChange={(d) => {
            if (d) onSelectStartDate(record.id, d);
          }}
          style={{ width: '100%' }}
        />
      ),
    },
    {
      title: 'Thao tác',
      key: 'action',
      width: 105,
      render: (_, record) => (
        <Button
          type="primary"
          size="small"
          icon={<CheckCircleOutlined />}
          loading={submittingId === record.id}
          onClick={() => onAssign(record)}
        >
          Xếp lớp
        </Button>
      ),
    },
  ];

  const catchUpColumns: ColumnsType<CatchUpStudent> = [
    {
      title: 'Học sinh',
      key: 'student',
      render: (_, record) => (
        <span>
          <Text strong>{record.studentCode}</Text> — {record.fullName}
        </span>
      ),
    },
    {
      title: 'Lớp mục tiêu',
      key: 'targetClass',
      render: (_, record) => <Tag color="warning">{record.className}</Tag>,
    },
    {
      title: 'Ngày bắt đầu',
      key: 'startDate',
      render: (_, record) => record.startDate,
    },
    {
      title: 'Lớp học đuổi',
      key: 'extraClass',
      render: (_, record) =>
        record.extraClass ??
        (record.confirmedBy ? (
          '-'
        ) : (
          <Button size="small" onClick={() => onJoinCatchUpClass(record)}>
            Xếp lớp
          </Button>
        )),
    },
    {
      title: 'Kết quả học đuổi',
      key: 'status',
      render: (_, record) =>
        record.confirmedBy ? (
          <Text type="success">Đạt, người xác nhận: {record.confirmedBy}</Text>
        ) : (
          <Text type="secondary">Chờ giáo viên, quản sinh xác nhận</Text>
        ),
    },
    {
      title: 'Thao tác',
      key: 'action',
      width: 245,
      render: (_, record) => (
        <Space size={6} wrap>
          {record.confirmedBy && (
            <Button
              type="primary"
              size="small"
              icon={<CheckCircleOutlined />}
              onClick={() => onMoveToMainClass(record)}
            >
              Xếp vào lớp chính
            </Button>
          )}

          <Popconfirm
            title="Chọn ngày rời lớp"
            description={
              <DatePicker
                size="small"
                format="DD/MM/YYYY"
                allowClear={false}
                value={getLeaveDate(record.id)}
                onChange={(d) => {
                  if (d) {
                    setLeaveDateByStudent((prev) => ({ ...prev, [record.id]: d }));
                  }
                }}
              />
            }
            okText="Xác nhận rời lớp"
            cancelText="Hủy"
            onConfirm={() => onLeaveCatchUp(record, getLeaveDate(record.id))}
          >
            <Button size="small" danger icon={<LogoutOutlined />} loading={leavingId === record.id}>
              Rời lớp
            </Button>
          </Popconfirm>
        </Space>
      ),
    },
  ];

  const classColumns: ColumnsType<OpenClass> = [
    {
      title: 'Mã / Tên lớp',
      dataIndex: 'classCode',
      render: (code: string, cls) => (
        <Space orientation="vertical" size={0}>
          <Text strong>{code}</Text>
          <Text type="secondary" style={{ fontSize: 12 }}>
            {cls.className}
          </Text>
        </Space>
      ),
    },
    {
      title: 'Hình thức',
      dataIndex: 'classType',
      render: (type: OpenClass['classType']) => (
        <Tag color={type === 'Phân hóa' ? 'purple' : 'default'}>
          {type} {type === 'Phân hóa' ? '(tối đa 15)' : ''}
        </Tag>
      ),
    },
    {
      title: 'Sĩ số / Còn trống',
      key: 'capacity',
      render: (_, cls) => (
        <Tag color={cls.remainingSlots <= 0 ? 'red' : 'green'}>
          {cls.currentSize}/{cls.maxSize} (
          {cls.remainingSlots <= 0 ? 'Đã đủ' : `Còn ${cls.remainingSlots}`})
        </Tag>
      ),
    },
    {
      title: 'Khai giảng & Học đuổi',
      key: 'weeks',
      render: (_, cls) => (
        <Space orientation="vertical" size={0}>
          <span>Khai giảng: {cls.startDate}</span>
          {cls.classType !== 'Tăng cường' && (
            <Tag color={cls.mustCatchUp ? 'warning' : 'blue'}>
              {cls.mustCatchUp ? 'Đã học hơn 2 tuần (Học đuổi)' : 'Trong 2 tuần đầu'}
            </Tag>
          )}
        </Space>
      ),
    },
    {
      title: 'Lịch học / Thông tin',
      key: 'meta',
      render: (_, cls) => (
        <Space orientation="vertical" size={0} style={{ fontSize: 12 }}>
          <span>{formatSchedule(cls.schedules)}</span>
          {formatEntranceRange(cls.entranceFrom, cls.entranceTo) && (
            <span>Điểm đầu vào: {formatEntranceRange(cls.entranceFrom, cls.entranceTo)}</span>
          )}
        </Space>
      ),
    },
  ];

  return (
    <>
      <Card
        title={`Danh sách học sinh chờ phân lớp — Khối ${grade}, môn ${subject} (${waitingStudents.length})`}
        size="small"
      >
        <Table
          rowKey="id"
          loading={loading}
          dataSource={waitingStudents}
          columns={waitingColumns}
          pagination={false}
          scroll={{ x: 800 }}
          locale={{
            emptyText: emptyText('Không có học sinh nào chờ phân lớp cho khối và môn đã chọn.'),
          }}
        />
      </Card>

      <Card
        title={`Các lớp đang mở còn chỗ — Khối ${grade}, môn ${subject} (${classes.length})`}
        size="small"
      >
        <Table
          rowKey="id"
          loading={loading}
          dataSource={classes}
          columns={classColumns}
          pagination={false}
          scroll={{ x: 760 }}
          locale={{
            emptyText: emptyText('Chưa có lớp phù hợp. Quản lý cơ sở có thể mở lớp mới.'),
          }}
        />
      </Card>

      <Card
        title={`Học sinh đang học đuổi — Khối ${grade}, môn ${subject} (${catchUpStudents.length})`}
        size="small"
      >
        <Table
          rowKey="id"
          loading={loading}
          dataSource={catchUpStudents}
          columns={catchUpColumns}
          pagination={false}
          scroll={{ x: 760 }}
          locale={{
            emptyText: emptyText('Không có học sinh đang học đuổi ở môn đã chọn.'),
          }}
        />
      </Card>
    </>
  );
};
