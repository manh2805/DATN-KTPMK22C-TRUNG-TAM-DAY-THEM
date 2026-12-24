# Hệ thống quản lý trung tâm dạy thêm đa cơ sở

Đồ án tốt nghiệp ngành Kỹ thuật phần mềm. Hệ thống quản lý tuyển sinh, lớp học, sổ học tập, học phí, lương của nhiều cơ sở và có trợ lý AI hỗ trợ theo dõi tình hình học tập.

## Thư mục

| Thư mục | Nội dung |
| --- | --- |
| `backend/TrungTam.Api` | Máy chủ ASP.NET Core Web API (.NET 10), Entity Framework Core |
| `backend/TrungTam.TacVu` | Dịch vụ tác vụ định kỳ bằng Hangfire: rà soát hằng ngày, viết nhận xét đầu tháng |
| `backend/TrungTam.Tests` | Kiểm thử tự động bằng xUnit |
| `tro-ly-ai` | Dịch vụ trợ lý AI bằng Python FastAPI, có bộ câu hỏi đánh giá trong `danh_gia` |
| `frontend` | Giao diện web bằng React, TypeScript và Ant Design |
| `nginx` | Phục vụ giao diện qua HTTPS, chuyển yêu cầu vào Web API và trợ lý AI |
| `docker-compose.yml` | Chạy PostgreSQL 16 hoặc toàn bộ hệ thống bằng Docker |

Trong `TrungTam.Api`:

| Thư mục | Nội dung |
| --- | --- |
| `Controllers` | Nhận yêu cầu HTTP, kiểm tra vai trò, gọi service |
| `Services` | Quy tắc nghiệp vụ |
| `Dtos` | Dữ liệu nhận vào và trả ra của API |
| `Entities` | Mỗi lớp ứng với một bảng trong CSDL |
| `Data` | `AppDbContext`, migration, danh mục ban đầu, dữ liệu mẫu |
| `Common` | Phần dùng chung: xác thực, báo lỗi, quy định của trung tâm |

## Chức năng đã có

- Đăng nhập, đổi mật khẩu; tạo, sửa, khóa tài khoản; một người có nhiều vai trò ở nhiều cơ sở.
- Hồ sơ học sinh, phụ huynh, đặt cọc, đăng ký môn, đổi trạng thái (tạm nghỉ, đình chỉ, nghỉ hẳn), chuyển cơ sở.
- Nhập điểm thi đầu vào, phân lớp, chuyển lớp; học đuổi do giáo viên hoặc quản sinh xác nhận đạt.
- Mở, sửa, đóng lớp; lịch học có kiểm tra trùng phòng; phân công giáo viên chính, dạy thay, quản sinh có kiểm tra trùng lịch.
- Buổi học tự tạo từ lịch hằng tuần; điểm danh, học bù; điểm kiểm tra, lỗi, ý thức từng buổi.
- Khảo sát chất lượng theo chương, nhiều lần thi, chỉ cần đạt một lần.
- Sổ học tập tháng: điểm trung bình, xếp hạng, nhận xét; chốt sổ và mở lại có lý do.
- Học phí: duyệt khuyến học, miễn giảm theo môn; phiếu tháng, phiếu học đuổi; thu tiền, tự bỏ khuyến học khi quá hạn; công nợ, quyết toán khi nghỉ hẳn.
- Chấm công: công của giáo viên, quản sinh tự tạo từ buổi đã điểm danh và phân công, có dạy thay, dạy bù; người dạy báo sai, quản lý cơ sở sửa và duyệt.
- Lương theo số buổi: mức lương riêng của từng người ở từng lớp, khoản điều chỉnh có lý do, chốt kỳ lương tháng, mở lại có lý do; tổng hợp một người làm ở nhiều cơ sở.
- Rà soát dữ liệu nhập thiếu, tạo cảnh báo cho người phụ trách và tự đóng khi đã nhập đủ.
- Báo cáo học tập theo trung tâm, cơ sở, lớp, học sinh; danh sách học sinh cần chú ý.
- Trợ lý AI: hỏi đáp về tình hình học tập trên dữ liệu người hỏi được xem, viết nhận xét tháng cho từng lớp. Họ tên học sinh được đổi thành mã trước khi gửi cho mô hình.

## Chạy trên máy cá nhân

Cần cài [.NET SDK 10](https://dotnet.microsoft.com/download) và PostgreSQL 16 (hoặc Docker).

1. Chạy PostgreSQL. Nếu dùng Docker: chép `.env.example` thành `.env`, đặt `DB_PASSWORD`, rồi chạy `docker compose up -d db`. Nếu cài PostgreSQL trực tiếp thì dùng tài khoản đã tạo khi cài.

2. Đặt cấu hình riêng. Các giá trị này lưu ngoài thư mục mã nguồn nên không bị đưa lên GitHub.

   ```
   cd backend/TrungTam.Api
   dotnet user-secrets set "ConnectionStrings:TrungTam" "Host=localhost;Database=trung_tam;Username=trungtam;Password=MẬT_KHẨU_CSDL"
   dotnet user-secrets set "Jwt:Khoa" "MỘT_CHUỖI_NGẪU_NHIÊN_TỪ_32_KÝ_TỰ"
   dotnet user-secrets set "KhoaDichVu" "MỘT_CHUỖI_NGẪU_NHIÊN_KHÁC_TỪ_32_KÝ_TỰ"
   dotnet user-secrets set "DuLieuMau:MatKhau" "MẬT_KHẨU_CHO_TÀI_KHOẢN_DÙNG_THỬ"
   ```

   `KhoaDichVu` là khóa để các dịch vụ nội bộ gọi `/api/noi-bo`, không phải mật khẩu của người dùng.

3. Tạo bảng và dữ liệu mẫu, chỉ cần chạy một lần. Toàn bộ là dữ liệu giả.

   ```
   dotnet run -- --du-lieu-mau
   ```

   Muốn tạo lại từ đầu thì xóa CSDL cũ trước: `dotnet tool restore`, `dotnet ef database drop`, rồi chạy lại lệnh trên.

4. Chạy máy chủ rồi mở http://localhost:5059/swagger để xem và gọi thử API.

   ```
   dotnet run
   ```

   Gọi `POST /api/xac-thuc/dang-nhap`, chép `token` nhận được, bấm nút Authorize và dán vào.

| Tài khoản dùng thử | Vai trò |
| --- | --- |
| `quanly` | Quản lý trung tâm |
| `qlcs1`, `qlcs2`, `qlcs3` | Quản lý cơ sở 1, 2, 3 |
| `quansinh1a` | Quản sinh cơ sở 1 |
| `gv.toan1` | Giáo viên Toán cơ sở 1 |
| `gvqs1` | Vừa là giáo viên vừa là quản sinh ở cơ sở 1, có dạy thay ở cơ sở 2 |
| `ketoan1` | Kế toán cơ sở 1 |

Khi lấy mã nguồn mới về mà có thêm migration, chạy `dotnet tool restore` rồi `dotnet ef database update` trong `backend/TrungTam.Api`. Dữ liệu cũ được giữ nguyên.

### Giao diện

Cần Node.js từ 20.19 trở lên. Chạy Web API trước, sau đó:

```
cd frontend
npm install
npm run dev
```

Mở http://localhost:5173 và đăng nhập bằng một tài khoản dùng thử.

### Trợ lý AI

Cần Python 3.13 và một khóa của nhà cung cấp mô hình ngôn ngữ có API dạng Chat Completions.

1. Chép `tro-ly-ai/.env.example` thành `tro-ly-ai/.env` rồi điền. `KHOA_DICH_VU` phải giống `KhoaDichVu` của Web API.

2. Cài thư viện và chạy. Trên Windows thay `source .venv/bin/activate` bằng `.venv\Scripts\activate`.

   ```
   cd tro-ly-ai
   python -m venv .venv
   source .venv/bin/activate
   pip install -r requirements-dev.txt
   uvicorn app.main:app --port 8000 --env-file .env
   ```

### Tác vụ định kỳ

```
cd backend/TrungTam.TacVu
dotnet user-secrets set "KhoaDichVu" "GIỐNG_KHÓA_CỦA_WEB_API"
dotnet run
```

Mở http://localhost:5070/hangfire để xem lịch và chạy thử từng việc. Rà soát chạy 6 giờ sáng mỗi ngày. Nhận xét tháng trước chạy từ ngày 3 đến ngày 10, lớp nào đã có nhận xét thì bỏ qua. Đổi giờ trong `appsettings.json`.

## Chạy toàn bộ bằng Docker

Chép `.env.example` thành `.env`, điền đủ các dòng. Tạo chứng chỉ HTTPS dùng thử:

```
mkdir -p nginx/chung-chi
openssl req -x509 -newkey rsa:2048 -nodes -days 365 -subj "/CN=localhost" -addext "subjectAltName=DNS:localhost" -keyout nginx/chung-chi/trung-tam.key -out nginx/chung-chi/trung-tam.crt
```

Khi có tên miền thật thì thay hai tệp này bằng chứng chỉ của tên miền. Sau đó chạy:

```
docker compose up -d --build
docker compose run --rm api --du-lieu-mau
```

Lệnh thứ hai tạo dữ liệu mẫu, chỉ chạy một lần khi CSDL còn trống. Web API ở cổng 5059, trợ lý AI ở cổng 8000, chỉ mở cho chính máy đang chạy. Mở https://localhost để dùng giao diện, trình duyệt sẽ cảnh báo vì chứng chỉ dùng thử là tự ký.

## Kiểm thử

```
cd backend
dotnet test
```

```
cd tro-ly-ai
python -m pytest
```

Đánh giá trợ lý AI bằng bộ câu hỏi thử, cần chạy sẵn Web API có dữ liệu mẫu và trợ lý AI:

```
cd tro-ly-ai
MAT_KHAU_THU=MẬT_KHẨU_TÀI_KHOẢN_DÙNG_THỬ python danh_gia/chay.py
```

Kết quả ghi vào `tro-ly-ai/danh_gia/ket_qua.md`.

Kiểm thử chạy trên hai CSDL riêng tên `trung_tam_test` và `trung_tam_test_luong`, tự tạo lại mỗi lần chạy, nên tài khoản PostgreSQL cần quyền tạo CSDL.

## Đổi cấu trúc bảng

Sửa lớp trong `Entities` hoặc `AppDbContext`, sau đó tạo migration mới:

```
cd backend/TrungTam.Api
dotnet tool restore
dotnet ef migrations add TenThayDoi -o Data/Migrations
dotnet ef database update
```
