"""Gọi mô hình ngôn ngữ qua API dạng Chat Completions."""
import asyncio

import httpx

from . import cau_hinh
from .loi import LoiMoHinh

transport: httpx.AsyncBaseTransport | None = None


async def goi(tin_nhan: list[dict], cong_cu: list[dict] | None = None, thoi_gian: float | None = None) -> dict:
    """Gửi hội thoại, trả về tin nhắn của mô hình. Quá tải thì thử lại một lần."""
    if not (cau_hinh.AI_DIA_CHI and cau_hinh.AI_MO_HINH):
        raise LoiMoHinh("Chưa cấu hình AI_DIA_CHI và AI_MO_HINH.")
    than = {"model": cau_hinh.AI_MO_HINH, "messages": tin_nhan, "temperature": 0}
    if cong_cu:
        than["tools"] = cong_cu
    tieu_de = {"Authorization": f"Bearer {cau_hinh.AI_KHOA}"} if cau_hinh.AI_KHOA else {}
    async with httpx.AsyncClient(headers=tieu_de, timeout=thoi_gian or cau_hinh.THOI_GIAN_TOI_DA, transport=transport) as client:
        for lan in range(2):
            try:
                phan_hoi = await client.post(f"{cau_hinh.AI_DIA_CHI}/chat/completions", json=than)
                if phan_hoi.status_code in (429, 500, 502, 503) and lan == 0:
                    await asyncio.sleep(1)
                    continue
                phan_hoi.raise_for_status()
                return phan_hoi.json()["choices"][0]["message"]
            except (httpx.HTTPError, KeyError, IndexError, TypeError, ValueError) as e:
                raise LoiMoHinh(f"{type(e).__name__}") from e
    raise LoiMoHinh("Không gọi được mô hình.")
