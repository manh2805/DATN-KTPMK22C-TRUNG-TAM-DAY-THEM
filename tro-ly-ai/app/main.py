"""Dịch vụ trợ lý AI: hỏi đáp về tình hình học tập và viết nhận xét tháng."""
import hmac
import logging

from fastapi import Depends, FastAPI, Header, Request
from fastapi.exceptions import RequestValidationError
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
from pydantic import BaseModel, Field

from . import cau_hinh, hoi_dap, nhan_xet
from .loi import LoiTroLy

logging.basicConfig(level=logging.INFO)
# Thư viện httpx ghi cả đường dẫn đã gọi, tắt cho gọn.
logging.getLogger("httpx").setLevel(logging.WARNING)

app = FastAPI(title="Dịch vụ trợ lý AI")
app.add_middleware(CORSMiddleware, allow_origins=cau_hinh.DIA_CHI_WEB, allow_methods=["GET", "POST"],
                   allow_headers=["Authorization", "Content-Type"])


@app.exception_handler(LoiTroLy)
async def bao_loi(_: Request, loi: LoiTroLy):
    return JSONResponse({"title": loi.thong_bao, "status": loi.ma}, status_code=loi.ma)


@app.exception_handler(RequestValidationError)
async def bao_loi_nhap(_: Request, __: RequestValidationError):
    return JSONResponse({"title": "Câu hỏi phải có từ 1 đến 1000 ký tự và dữ liệu gửi lên phải đúng dạng.", "status": 400}, status_code=400)


def lay_token(authorization: str = Header(default="")) -> str:
    if not authorization.lower().startswith("bearer "):
        raise LoiTroLy("Bạn chưa đăng nhập.", 401)
    return authorization[7:].strip()


def kiem_tra_khoa(x_khoa_dich_vu: str = Header(default="")) -> None:
    khoa = cau_hinh.KHOA_DICH_VU
    if len(khoa) < 32 or not hmac.compare_digest(khoa.encode(), x_khoa_dich_vu.encode()):
        raise LoiTroLy("Sai khóa dịch vụ.", 401)


class CauHoi(BaseModel):
    cauHoi: str = Field(min_length=1, max_length=1000, pattern=r"\S")


class YeuCauNhanXet(BaseModel):
    lopHocId: int = Field(gt=0)
    thang: int = Field(ge=1, le=12)
    nam: int = Field(ge=2000, le=2100)


@app.get("/suc-khoe")
async def suc_khoe():
    """Cho biết dịch vụ đang chạy và đã cấu hình mô hình chưa, không lộ khóa."""
    return {"trangThai": "Đang chạy", "daCauHinhMoHinh": bool(cau_hinh.AI_DIA_CHI and cau_hinh.AI_MO_HINH)}


@app.post("/hoi-dap")
async def hoi(cau_hoi: CauHoi, token: str = Depends(lay_token)):
    """Quản lý hỏi, gửi kèm token đăng nhập của Web API."""
    return await hoi_dap.tra_loi(token, cau_hoi.cauHoi.strip())


@app.post("/nhan-xet", dependencies=[Depends(kiem_tra_khoa)])
async def viet_nhan_xet(yeu_cau: YeuCauNhanXet):
    """Dịch vụ tác vụ định kỳ gọi để viết nhận xét tháng cho một lớp."""
    return await nhan_xet.viet_nhan_xet(yeu_cau.lopHocId, yeu_cau.thang, yeu_cau.nam)
