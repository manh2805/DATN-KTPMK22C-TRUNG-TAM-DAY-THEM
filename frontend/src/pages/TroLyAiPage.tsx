import React, { useCallback, useState } from 'react';
import { Alert, Button, Card, Input, Pagination, Space, Spin, Typography } from 'antd';
import { SendOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import { ApiRequestError, getErrorText } from '../api/client';
import { hoiTroLyAi, layLichSuHoiDap } from '../api/troLyAiApi';
import { BangRong } from '../components/BangRong';
import { BangSoLieuAi } from '../components/BangSoLieuAi';
import { NoiDungTraLoi } from '../components/NoiDungTraLoi';
import { useTaiDuLieu } from '../hooks/useTaiDuLieu';
import type { ApiTraLoiAiDto } from '../types/api';

const { Text, Title } = Typography;

const CAU_HOI_MAU = [
  'Tháng này lớp 9A1 môn Toán có ai nghỉ từ 3 buổi trở lên?',
  'Tháng này học sinh nào cần chú ý?',
  'Lớp nào có điểm trung bình thấp nhất tháng này?',
];

/** Màn hình Hỏi đáp trợ lý AI (UC14) */
export const TroLyAiPage: React.FC = () => {
  const [cauHoi, setCauHoi] = useState('');
  const [dangHoi, setDangHoi] = useState(false);
  const [loiHoi, setLoiHoi] = useState<string | null>(null);
  const [vuaHoi, setVuaHoi] = useState<(ApiTraLoiAiDto & { cauHoi: string }) | null>(null);
  const [trang, setTrang] = useState(1);
  const { duLieu, loi, dangTai, taiLai } = useTaiDuLieu(
    useCallback(() => layLichSuHoiDap(trang), [trang]),
  );

  // Câu vừa hỏi đã hiện ở trên nên không lặp lại trong lịch sử
  const dsHoiDap = (duLieu?.duLieu ?? []).filter((h) => h.id !== vuaHoi?.id);

  const gui = async () => {
    const noiDung = cauHoi.trim();
    if (!noiDung || dangHoi) return;
    setDangHoi(true);
    setLoiHoi(null);
    setVuaHoi(null);
    try {
      const traLoi = await hoiTroLyAi(noiDung);
      setVuaHoi({ ...traLoi, cauHoi: noiDung });
      setCauHoi('');
    } catch (err) {
      const matKetNoi = err instanceof ApiRequestError && err.status === 0;
      setLoiHoi(matKetNoi ? 'Không kết nối được trợ lý AI, hãy thử lại sau.' : getErrorText(err));
    } finally {
      setDangHoi(false);
      setTrang(1);
      taiLai();
    }
  };

  return (
    <Space orientation="vertical" size={14} style={{ width: '100%' }}>
      <Card size="small">
        <Title level={4} style={{ margin: 0 }}>
          Trợ lý AI
        </Title>
        <Text type="secondary">
          Hỏi về điểm, chuyên cần, khảo sát của học sinh trong phạm vi bạn được xem. Họ tên học sinh
          được thay bằng mã trước khi gửi đi.
        </Text>
        <Input.TextArea
          style={{ marginTop: 12 }}
          autoSize={{ minRows: 2, maxRows: 6 }}
          maxLength={1000}
          value={cauHoi}
          disabled={dangHoi}
          placeholder="Nhập câu hỏi, bấm Enter để gửi"
          onChange={(e) => setCauHoi(e.target.value)}
          onPressEnter={(e) => {
            if (e.shiftKey) return;
            e.preventDefault();
            void gui();
          }}
        />
        <Space wrap style={{ marginTop: 10 }}>
          <Button
            type="primary"
            icon={<SendOutlined />}
            loading={dangHoi}
            disabled={!cauHoi.trim()}
            onClick={() => void gui()}
          >
            Gửi câu hỏi
          </Button>
          {CAU_HOI_MAU.map((c) => (
            <Button
              key={c}
              size="small"
              style={{ height: 'auto', whiteSpace: 'normal', textAlign: 'left' }}
              disabled={dangHoi}
              onClick={() => setCauHoi(c)}
            >
              {c}
            </Button>
          ))}
        </Space>
        {dangHoi && (
          <div style={{ marginTop: 12 }}>
            <Spin size="small" /> <Text type="secondary">Đang tra số liệu và trả lời...</Text>
          </div>
        )}
        {loiHoi && <Alert style={{ marginTop: 12 }} type="error" showIcon title={loiHoi} />}
        {vuaHoi && (
          <div style={{ marginTop: 16 }}>
            <Text strong>{vuaHoi.cauHoi}</Text>
            <div style={{ marginTop: 4 }}>
              <NoiDungTraLoi noiDung={vuaHoi.cauTraLoi} />
            </div>
            {vuaHoi.bang && vuaHoi.bang.length > 0 && <BangSoLieuAi dsDong={vuaHoi.bang} />}
            {vuaHoi.nguon.length > 0 && (
              <Text type="secondary" style={{ fontSize: 12 }}>
                Số liệu lấy từ: {vuaHoi.nguon.join('; ')}
              </Text>
            )}
          </div>
        )}
      </Card>

      <Card size="small" title="Các câu đã hỏi">
        <Spin spinning={dangTai}>
          {dsHoiDap.length === 0 && (
            <BangRong
              loading={dangTai}
              error={loi}
              text="Chưa có câu hỏi nào trước đó."
              onRetry={taiLai}
            />
          )}
          {dsHoiDap.map((h) => (
            <div key={h.id} style={{ marginBottom: 16 }}>
              <Text strong>{h.cauHoi}</Text>{' '}
              <Text type="secondary" style={{ fontSize: 12 }}>
                {dayjs(h.thoiGian).format('HH:mm DD/MM/YYYY')}
              </Text>
              <div style={{ marginTop: 4 }}>
                {h.cauTraLoi ? (
                  <NoiDungTraLoi noiDung={h.cauTraLoi} />
                ) : (
                  <Text type="secondary">Lần này trợ lý AI bị lỗi, chưa trả lời được.</Text>
                )}
              </div>
            </div>
          ))}
          <Pagination
            size="small"
            hideOnSinglePage
            showSizeChanger={false}
            current={trang}
            pageSize={10}
            total={duLieu?.tongSo ?? 0}
            onChange={setTrang}
          />
        </Spin>
      </Card>
    </Space>
  );
};
