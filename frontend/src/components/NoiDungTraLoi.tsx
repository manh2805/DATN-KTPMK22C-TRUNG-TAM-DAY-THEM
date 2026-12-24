import React from 'react';
import { Typography } from 'antd';

const { Text } = Typography;

/** Tách phần nằm giữa hai dấu ** thành chữ đậm */
function doiChuDam(dong: string): React.ReactNode[] {
  return dong.split('**').map((doan, i) =>
    i % 2 === 1 ? (
      <Text strong key={i}>
        {doan}
      </Text>
    ) : (
      doan
    ),
  );
}

/** Hiện câu trả lời của trợ lý AI: chữ thường, có thể có chữ **đậm** và dòng bắt đầu bằng "- " */
export const NoiDungTraLoi: React.FC<{ noiDung: string }> = ({ noiDung }) => (
  <>
    {noiDung.split('\n').map((dong, i) =>
      dong.trimStart().startsWith('- ') ? (
        <div key={i} style={{ paddingLeft: 16 }}>
          • {doiChuDam(dong.trimStart().slice(2))}
        </div>
      ) : (
        <div key={i} style={{ minHeight: 8 }}>
          {doiChuDam(dong)}
        </div>
      ),
    )}
  </>
);
