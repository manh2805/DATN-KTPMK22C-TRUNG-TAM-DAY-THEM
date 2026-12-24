# Hệ thống quản lý trung tâm dạy thêm đa cơ sở

Đồ án tốt nghiệp ngành Kỹ thuật phần mềm. Hệ thống quản lý tuyển sinh, lớp học, sổ học tập, học phí của nhiều cơ sở và có trợ lý AI hỗ trợ theo dõi tình hình học tập.

## Thư mục

| Thư mục | Nội dung |
| --- | --- |
| `backend/TrungTam.Api` | Máy chủ ASP.NET Core Web API (.NET 10), Entity Framework Core |
| `backend/TrungTam.Tests` | Kiểm thử tự động bằng xUnit |
| `docker-compose.yml` | Chạy PostgreSQL 16 trên máy cá nhân |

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
- Rà soát dữ liệu nhập thiếu, tạo cảnh báo cho người phụ trách và tự đóng khi đã nhập đủ.
- Báo cáo học tập theo trung tâm, cơ sở, lớp, học sinh; danh sách học sinh cần chú ý.

## Chạy trên máy cá nhân

Cần cài [.NET SDK 10](https://dotnet.microsoft.com/download) và PostgreSQL 16 (hoặc Docker).

1. Chạy PostgreSQL. Nếu dùng Docker: chép `.env.example` thành `.env`, đặt `DB_PASSWORD`, rồi chạy `docker compose up -d`. Nếu cài PostgreSQL trực tiếp thì dùng tài khoản đã tạo khi cài.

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
| `gvqs1` | Vừa là giáo viên vừa là quản sinh |
| `ketoan1` | Kế toán cơ sở 1 |

Khi lấy mã nguồn mới về mà có thêm migration, chạy `dotnet tool restore` rồi `dotnet ef database update` trong `backend/TrungTam.Api`. Dữ liệu cũ được giữ nguyên.

## Kiểm thử

```
cd backend
dotnet test
```

Kiểm thử chạy trên CSDL riêng tên `trung_tam_test`, tự tạo lại mỗi lần chạy, nên tài khoản PostgreSQL cần quyền tạo CSDL.

## Đổi cấu trúc bảng

Sửa lớp trong `Entities` hoặc `AppDbContext`, sau đó tạo migration mới:

```
cd backend/TrungTam.Api
dotnet tool restore
dotnet ef migrations add TenThayDoi -o Data/Migrations
dotnet ef database update
```
