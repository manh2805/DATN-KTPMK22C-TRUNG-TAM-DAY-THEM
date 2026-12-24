"""Gọi Web API nghiệp vụ. Mọi câu hỏi đều gọi bằng token của người hỏi nên quyền xem do API quyết định."""
import httpx

from . import cau_hinh
from .loi import LoiTroLy

# Kiểm thử thay biến này để không cần chạy API thật.
transport: httpx.AsyncBaseTransport | None = None


class KhongDuocXem(Exception):
    """API trả 403 hoặc 404: người hỏi không được xem, hoặc dữ liệu không có."""


class ApiNghiepVu:
    def __init__(self, token: str | None = None):
        tieu_de = {"Authorization": f"Bearer {token}"} if token else {"X-Khoa-Dich-Vu": cau_hinh.KHOA_DICH_VU}
        self.client = httpx.AsyncClient(base_url=cau_hinh.DIA_CHI_API, headers=tieu_de, timeout=10, transport=transport)

    async def __aenter__(self):
        return self

    async def __aexit__(self, *_):
        await self.client.aclose()

    async def lay(self, duong_dan: str, **tham_so):
        return await self._goi("GET", duong_dan, params={k: v for k, v in tham_so.items() if v is not None})

    async def gui(self, duong_dan: str, du_lieu: dict):
        return await self._goi("POST", duong_dan, json=du_lieu)

    async def _goi(self, cach: str, duong_dan: str, **kw):
        try:
            phan_hoi = await self.client.request(cach, duong_dan, **kw)
        except httpx.HTTPError as e:
            raise LoiTroLy("Không lấy được dữ liệu, bạn thử lại sau.", 503) from e
        if phan_hoi.status_code == 401:
            raise LoiTroLy("Phiên đăng nhập đã hết hạn, bạn đăng nhập lại.", 401)
        if phan_hoi.status_code in (403, 404):
            raise KhongDuocXem()
        if phan_hoi.is_error:
            raise LoiTroLy("Không lấy được dữ liệu, bạn thử lại sau.", 503)
        return phan_hoi.json() if phan_hoi.content else None
