"""Các loại lỗi của dịch vụ. Mỗi lỗi có câu thông báo để hiện cho người dùng."""


class LoiTroLy(Exception):
    """Lỗi trả về cho người gọi kèm mã HTTP, cùng dạng {title, status} với Web API."""

    def __init__(self, thong_bao: str, ma: int = 400):
        super().__init__(thong_bao)
        self.thong_bao = thong_bao
        self.ma = ma


class TraLoiNgay(Exception):
    """Trả lời được luôn mà không cần gọi mô hình, ví dụ trùng tên hoặc không có quyền."""

    def __init__(self, cau_tra_loi: str):
        super().__init__(cau_tra_loi)
        self.cau_tra_loi = cau_tra_loi


class LoiMoHinh(Exception):
    """Nhà cung cấp mô hình bị lỗi hoặc trả lời sai dạng."""
