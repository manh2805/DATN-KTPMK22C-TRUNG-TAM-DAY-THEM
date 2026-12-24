import React, { useCallback, useEffect, useRef, useState } from 'react';
import { Alert, Button, Card, Col, Grid, message, Row, Select, Space, Typography } from 'antd';
import { PlusOutlined, SortDescendingOutlined } from '@ant-design/icons';
import type { Dayjs } from 'dayjs';
import { useNavigate } from 'react-router';
import { getErrorText, showApiError } from '../api/client';
import { fetchDanhMucMonHoc } from '../api/danhMucApi';
import {
  assignStudentToClass,
  fetchCatchUpStudents,
  fetchOpenClasses,
  fetchUnassignedStudents,
  leaveCatchUpClass,
  updateStudentEntranceScore,
} from '../api/phanLopApi';
import { XepLopHocDuoiModal } from '../components/phanLop/XepLopHocDuoiModal';
import { ChuyenLopModal, type TransferTarget } from '../components/phanLop/ChuyenLopModal';
import { PhanLopTables } from '../components/phanLop/PhanLopTables';
import { useAuth } from '../context/useAuth';
import type { ApiMonHoc } from '../types/api';
import type { CatchUpStudent, GradeLevel, OpenClass, UnassignedStudent } from '../types';
import { formatDateVN, formatScoreVN, parseDecimalScore, toApiDate } from '../utils/format';
import { toSubjectName } from '../utils/monHoc';

const { Title, Text } = Typography;
const { useBreakpoint } = Grid;

const GRADE_OPTIONS: { value: GradeLevel; label: string }[] = [
  { value: 9, label: 'Khối 9' },
  { value: 8, label: 'Khối 8' },
  { value: 7, label: 'Khối 7' },
  { value: 6, label: 'Khối 6' },
];

/** Màn hình Phân lớp học sinh theo từng môn (UC4) */
export const PhanLopPage: React.FC = () => {
  const { session, currentCampus } = useAuth();
  const navigate = useNavigate();
  const screens = useBreakpoint();
  const isMobile = !screens.md;

  const [subjectCatalog, setSubjectCatalog] = useState<ApiMonHoc[]>([]);
  const [grade, setGrade] = useState<GradeLevel>(9);
  const [monHocId, setMonHocId] = useState<number | null>(null); // Có danh mục môn mới biết
  const [waitingStudents, setWaitingStudents] = useState<UnassignedStudent[]>([]);
  const [catchUpStudents, setCatchUpStudents] = useState<CatchUpStudent[]>([]);
  const [classes, setClasses] = useState<OpenClass[]>([]);
  const [loading, setLoading] = useState(true);
  const [submittingId, setSubmittingId] = useState<string | null>(null);
  const [leavingId, setLeavingId] = useState<string | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [reloadCount, setReloadCount] = useState(0); // Tăng lên 1 để tải lại
  const [catalogTry, setCatalogTry] = useState(0);
  const [catchUpTarget, setCatchUpTarget] = useState<CatchUpStudent | null>(null);
  const [transferTarget, setTransferTarget] = useState<TransferTarget | null>(null);
  const savingScores = useRef<Record<string, Promise<boolean>>>({});

  const [scoreRawByStudent, setScoreRawByStudent] = useState<Record<string, string>>({});
  const [scoreErrByStudent, setScoreErrByStudent] = useState<Record<string, string>>({});
  const [selectedClassByStudent, setSelectedClassByStudent] = useState<Record<string, string>>({});
  const [startDateByStudent, setStartDateByStudent] = useState<Record<string, Dayjs>>({});
  const [feedbackBanner, setFeedbackBanner] = useState<{
    type: 'success' | 'warning' | 'error';
    text: string;
  } | null>(null);

  const campusId = session?.currentCampusId ?? '1';
  const subject = toSubjectName(subjectCatalog.find((s) => s.id === monHocId)?.tenMon);

  useEffect(() => {
    let active = true;
    fetchDanhMucMonHoc()
      .then((list) => {
        if (!active || list.length === 0) return;
        setSubjectCatalog(list);
        setMonHocId(list[0].id);
      })
      .catch((err: unknown) => {
        if (!active) return;
        setLoadError(getErrorText(err));
        setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [catalogTry]);

  const syncScoreInputs = useCallback((studentList: UnassignedStudent[]) => {
    const nextRaw: Record<string, string> = {};
    studentList.forEach((st) => {
      nextRaw[st.id] = st.entranceScore === null ? '' : formatScoreVN(st.entranceScore);
    });
    setScoreRawByStudent(nextRaw);
    setScoreErrByStudent({});
  }, []);

  const loadData = () => {
    setLoading(true);
    setReloadCount((n) => n + 1);
  };

  const retryAll = () => {
    if (monHocId === null) setCatalogTry((n) => n + 1);
    loadData();
  };

  useEffect(() => {
    if (monHocId === null) return;
    let active = true;
    void Promise.all([
      fetchUnassignedStudents(campusId, grade, monHocId),
      fetchCatchUpStudents(campusId, grade, monHocId),
      fetchOpenClasses(campusId, grade, monHocId),
    ])
      .then(([waitingList, catchUpList, classList]) => {
        if (!active) return;
        setWaitingStudents(waitingList);
        setCatchUpStudents(catchUpList);
        setClasses(classList);
        syncScoreInputs(waitingList);
        setLoadError(null);
      })
      .catch((err: unknown) => {
        if (!active) return;
        setWaitingStudents([]);
        setCatchUpStudents([]);
        setClasses([]);
        setLoadError(getErrorText(err));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [campusId, grade, monHocId, reloadCount, syncScoreInputs]);

  const handleChangeGrade = (nextGrade: GradeLevel) => {
    setFeedbackBanner(null);
    setSelectedClassByStudent({});
    setStartDateByStudent({});
    setLoading(true);
    setGrade(nextGrade);
  };

  const handleChangeSubject = (nextMonHocId: number) => {
    setFeedbackBanner(null);
    setSelectedClassByStudent({});
    setStartDateByStudent({});
    setLoading(true);
    setMonHocId(nextMonHocId);
  };

  const handleScoreChange = (studentId: string, raw: string) => {
    setScoreRawByStudent((prev) => ({ ...prev, [studentId]: raw }));

    if (raw.trim() === '') {
      setScoreErrByStudent((prev) => {
        const copy = { ...prev };
        delete copy[studentId];
        return copy;
      });
      return;
    }

    const parsed = parseDecimalScore(raw);
    if (!parsed.valid) {
      setScoreErrByStudent((prev) => ({
        ...prev,
        [studentId]: parsed.error ?? 'Điểm không hợp lệ',
      }));
      return;
    }

    setScoreErrByStudent((prev) => {
      const copy = { ...prev };
      delete copy[studentId];
      return copy;
    });
  };

  /** Lưu điểm nếu có thay đổi. Trả về false khi điểm sai hoặc máy chủ không lưu được. */
  const saveScore = async (student: UnassignedStudent): Promise<boolean> => {
    const raw = (scoreRawByStudent[student.id] ?? '').trim();
    const parsed = parseDecimalScore(raw);
    if (raw !== '' && !parsed.valid) return false;

    const score = raw === '' ? null : (parsed.value ?? null);
    if (student.entranceScore === score) return true;
    try {
      await updateStudentEntranceScore(student.registrationId, score);
      student.entranceScore = score;
      message.success(
        score === null
          ? `Đã xóa điểm môn ${subject} của ${student.fullName}.`
          : `Đã lưu điểm môn ${subject} cho ${student.fullName}.`,
      );
      return true;
    } catch (err) {
      showApiError(err);
      return false;
    }
  };

  /**
   * Bấm Xếp lớp ngay sau khi gõ điểm thì ô điểm mất tiêu điểm và cũng gọi lưu.
   * Lần gọi sau chờ lần đang chạy nên điểm chỉ lưu một lần.
   */
  const handleSaveScore = (student: UnassignedStudent): Promise<boolean> => {
    const running = savingScores.current[student.id];
    if (running) return running.then((ok) => (ok ? handleSaveScore(student) : false));
    const task = saveScore(student).finally(() => {
      delete savingScores.current[student.id];
    });
    savingScores.current[student.id] = task;
    return task;
  };

  const handleAssign = async (student: UnassignedStudent) => {
    if (scoreErrByStudent[student.id]) {
      message.error(`Điểm môn ${subject} của ${student.fullName} chưa hợp lệ (phải từ 0 đến 10).`);
      return;
    }

    const classId = selectedClassByStudent[student.id];
    if (!classId) {
      message.warning(`Vui lòng chọn lớp cho ${student.fullName}.`);
      return;
    }

    setSubmittingId(student.id);
    try {
      if (!(await handleSaveScore(student))) return;
      const result = await assignStudentToClass({
        dangKyHocId: student.registrationId,
        lopHocId: Number(classId),
        ngayBatDau: toApiDate(startDateByStudent[student.id]),
      });

      setFeedbackBanner({ type: result.isCatchUp ? 'warning' : 'success', text: result.message });
      setSelectedClassByStudent((prev) => {
        const copy = { ...prev };
        delete copy[student.id];
        return copy;
      });
      loadData();
    } catch (err) {
      setFeedbackBanner({ type: 'error', text: getErrorText(err) });
    } finally {
      setSubmittingId(null);
    }
  };

  const handleMoveToMainClass = (student: CatchUpStudent) => {
    if (monHocId === null) return;
    setTransferTarget({
      studentLabel: `${student.studentCode} — ${student.fullName}`,
      xepLopId: student.xepLopId,
      isCatchUp: true,
      currentClassId: student.classId,
      currentClassName: student.className,
      currentClassType: 'Chính khóa', // Học đuổi luôn là học để vào lớp chính
      currentStartDate: student.startDate,
      campusId,
      grade,
      monHocId,
    });
  };

  const handleLeaveCatchUp = async (student: CatchUpStudent, leaveDate: Dayjs) => {
    setLeavingId(student.id);
    try {
      const text = await leaveCatchUpClass(student.xepLopId, formatDateVN(leaveDate));
      setFeedbackBanner({ type: 'success', text });
      loadData();
    } catch (err) {
      setFeedbackBanner({ type: 'error', text: getErrorText(err) });
    } finally {
      setLeavingId(null);
    }
  };

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Card>
        <Row justify="space-between" align="middle" gutter={[12, 12]}>
          <Col xs={24} md={13}>
            <Title level={4} style={{ margin: 0 }}>
              Phân lớp học sinh
            </Title>
            <Text type="secondary">
              {currentCampus?.name ?? campusId} — Nhập điểm thi đầu vào (0 đến 10) theo đúng môn
              đang chọn rồi xếp vào lớp phù hợp.
            </Text>
          </Col>
          <Col xs={24} md={11} style={{ textAlign: isMobile ? 'left' : 'right' }}>
            <Space wrap>
              <Select
                value={grade}
                onChange={handleChangeGrade}
                options={GRADE_OPTIONS}
                style={{ width: 110 }}
              />
              <Select
                value={monHocId}
                onChange={handleChangeSubject}
                placeholder="Chọn môn"
                options={subjectCatalog.map((m) => ({ value: m.id, label: `Môn ${m.tenMon}` }))}
                style={{ width: 150 }}
              />
              <Button icon={<SortDescendingOutlined />} onClick={loadData}>
                Xếp theo điểm
              </Button>
              <Button icon={<PlusOutlined />} onClick={() => navigate('/lop-hoc')}>
                Mở lớp mới
              </Button>
            </Space>
          </Col>
        </Row>
      </Card>

      {feedbackBanner && (
        <Alert
          type={feedbackBanner.type}
          showIcon
          closable
          onClose={() => setFeedbackBanner(null)}
          title={feedbackBanner.text}
        />
      )}

      <PhanLopTables
        grade={grade}
        subject={subject}
        loading={loading}
        loadError={loadError}
        onRetry={retryAll}
        waitingStudents={waitingStudents}
        catchUpStudents={catchUpStudents}
        classes={classes}
        scoreRawByStudent={scoreRawByStudent}
        scoreErrByStudent={scoreErrByStudent}
        selectedClassByStudent={selectedClassByStudent}
        startDateByStudent={startDateByStudent}
        submittingId={submittingId}
        leavingId={leavingId}
        onScoreChange={handleScoreChange}
        onScoreBlur={(st) => void handleSaveScore(st)}
        onSelectClass={(id, clsId) =>
          setSelectedClassByStudent((prev) => ({ ...prev, [id]: clsId }))
        }
        onSelectStartDate={(id, d) => setStartDateByStudent((prev) => ({ ...prev, [id]: d }))}
        onAssign={(st) => void handleAssign(st)}
        onMoveToMainClass={handleMoveToMainClass}
        onJoinCatchUpClass={setCatchUpTarget}
        onLeaveCatchUp={(st, d) => void handleLeaveCatchUp(st, d)}
      />

      {catchUpTarget && monHocId !== null && (
        <XepLopHocDuoiModal
          student={catchUpTarget}
          campusId={campusId}
          grade={grade}
          monHocId={monHocId}
          onCancel={() => setCatchUpTarget(null)}
          onDone={(text) => {
            setCatchUpTarget(null);
            setFeedbackBanner({ type: 'success', text });
            loadData();
          }}
        />
      )}

      {transferTarget && (
        <ChuyenLopModal
          target={transferTarget}
          onCancel={() => setTransferTarget(null)}
          onDone={(text) => {
            setTransferTarget(null);
            setFeedbackBanner({ type: 'success', text });
            loadData();
          }}
        />
      )}
    </Space>
  );
};
