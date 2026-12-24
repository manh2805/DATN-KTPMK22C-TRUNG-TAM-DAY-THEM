# Hệ thống quản lý trung tâm dạy thêm đa cơ sở

Giao diện web của hệ thống quản lý trung tâm dạy thêm nhiều cơ sở, có trợ lý AI trả lời câu hỏi về tình hình học tập. Giao diện gọi hai máy chủ: máy chủ API (ASP.NET Core) và dịch vụ trợ lý AI.

## Công nghệ sử dụng

- React 19, TypeScript, Vite
- Ant Design (`antd`, `@ant-design/icons`)
- React Router (`react-router`)
- `axios` để gọi API, `dayjs` để xử lý ngày giờ Việt Nam

## Cách chạy

Cần Node.js từ `20.19` trở lên và máy chủ API đang chạy.

```bash
npm install
npm run dev      # mở http://localhost:5173
npm run lint     # kiểm tra mã nguồn
npm run build    # tạo bản triển khai trong thư mục dist
```

Tài khoản dùng thử xem trong README ở thư mục gốc, có sau khi máy chủ API nạp dữ liệu mẫu.

## Cấu hình

Địa chỉ mặc định đã khớp khi chạy trên cùng một máy. Muốn đổi thì chép `.env.example` thành `.env` rồi sửa:

- `VITE_API_BASE_URL`: địa chỉ máy chủ API, mặc định `http://localhost:5059/api`
- `VITE_TRO_LY_AI_URL`: địa chỉ dịch vụ trợ lý AI, mặc định `http://localhost:8000`

## Cấu trúc thư mục

```text
src/
├── api/          # Hàm gọi API, mỗi nhóm chức năng một tệp; client.ts gắn token và xử lý lỗi chung
├── components/   # Khung trang và các thành phần tách theo màn hình
├── config/       # Địa chỉ máy chủ, vai trò và menu
├── context/      # Phiên đăng nhập, cơ sở đang chọn
├── hooks/        # Tải dữ liệu, lấy lớp đang mở, nhập liệu theo bảng
├── pages/        # Mỗi màn hình một tệp
├── types/        # Kiểu dữ liệu của máy chủ (api.ts) và của giao diện (index.ts)
└── utils/        # Định dạng ngày, tiền, điểm và tên gọi hiển thị
```

## Các màn hình

| Màn hình | Vai trò | Chức năng chính |
| --- | --- | --- |
| Đăng nhập, đổi mật khẩu | Tất cả | Lần đầu đăng nhập phải đổi mật khẩu tạm |
| Tài khoản | Quản lý trung tâm | Tạo, sửa, khóa tài khoản; một người có thể có nhiều vai trò ở nhiều cơ sở |
| Hồ sơ học sinh | Quản lý cơ sở, quản sinh | Thêm hồ sơ, phụ huynh, môn học, đặt cọc, đổi trạng thái |
| Phân lớp | Quản lý cơ sở | Nhập điểm đầu vào, xếp lớp, xếp lớp học đuổi, chuyển vào lớp chính |
| Lớp học | Quản lý cơ sở, giáo viên, quản sinh | Mở lớp, lịch học, phân công, tạo buổi học tháng, danh mục chương |
| Điểm danh và kết quả buổi | Giáo viên, quản sinh | Điểm danh, điểm kiểm tra, bài tập, lỗi trong buổi |
| Điểm khảo sát | Giáo viên, quản sinh | Tạo bài khảo sát theo chương, nhập điểm, khảo sát lại |
| Sổ học tập tháng | Giáo viên, quản sinh | Tổng hợp tháng, nhận xét, trao đổi phụ huynh, chốt sổ |
| Phiếu học phí | Kế toán, quản lý cơ sở | Lập và phát hành phiếu tháng, học đuổi, giảm học phí, in phiếu |
| Thu học phí | Kế toán, quản lý cơ sở | Thu tiền, xem học sinh còn nợ, quyết toán khi nghỉ hẳn |
| Rà soát dữ liệu nhập thiếu | Quản lý cơ sở, giáo viên, quản sinh | Danh sách chỗ nhập thiếu, bấm Mở để tới đúng màn hình cần nhập |
| Báo cáo học tập | Quản lý trung tâm, quản lý cơ sở, giáo viên | Báo cáo theo trung tâm, cơ sở, lớp, học sinh |
| Trợ lý AI | Quản lý trung tâm, quản lý cơ sở | Hỏi đáp bằng tiếng Việt về số liệu trong phạm vi được xem |
