"""Cấu hình đọc từ biến môi trường, xem mẫu trong .env.example."""
import os

# Địa chỉ Web API nghiệp vụ. Dịch vụ này không nối thẳng tới CSDL, mọi dữ liệu đều đọc qua API.
DIA_CHI_API = os.getenv("DIA_CHI_API", "http://localhost:5059").rstrip("/")

# Khóa chung để gọi /api/noi-bo và để dịch vụ tác vụ định kỳ gọi /nhan-xet.
KHOA_DICH_VU = os.getenv("KHOA_DICH_VU", "")

# Nhà cung cấp mô hình, dùng được mọi nơi có API dạng Chat Completions.
AI_DIA_CHI = os.getenv("AI_DIA_CHI", "").rstrip("/")
AI_MO_HINH = os.getenv("AI_MO_HINH", "")
AI_KHOA = os.getenv("AI_KHOA", "")

# Trả lời phải dưới 15 giây, quá thì báo thử lại sau.
THOI_GIAN_TOI_DA = float(os.getenv("THOI_GIAN_TOI_DA", "15"))

# Địa chỉ giao diện web được phép gọi, cách nhau bằng dấu phẩy.
DIA_CHI_WEB = [x.strip() for x in os.getenv("DIA_CHI_WEB", "http://localhost:5173").split(",") if x.strip()]
