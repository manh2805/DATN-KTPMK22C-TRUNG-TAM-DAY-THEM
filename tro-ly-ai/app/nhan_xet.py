"""Phần báo cáo định kỳ của UC13: viết nhận xét tháng cho một lớp."""
import json
import logging
import re

from . import mo_hinh
from .an_danh import MA_HS
from .api_nghiep_vu import ApiNghiepVu, KhongDuocXem
from .loi import LoiMoHinh, LoiTroLy

log = logging.getLogger("tro_ly_ai")

HUONG_DAN = """Bạn viết nhận xét học tập tháng cho một lớp của trung tâm dạy thêm, để quản lý và giáo viên đọc.
Chỉ dựa vào số liệu được cho, không đoán nguyên nhân, không thêm thông tin khác. Viết tiếng Việt, câu ngắn, giọng nhẹ nhàng.
Trả về đúng một đối tượng JSON, không kèm chữ nào khác:
{"nhan_xet_chung": "2 đến 4 câu về cả lớp, có con số, không nhắc mã học sinh",
 "hoc_sinh": [{"ma_hs": "HS00012", "nhan_xet": "1 đến 2 câu gồm tình hình và việc nên làm, không nhắc mã học sinh"}]}
Danh sách hoc_sinh phải có đủ các em trong can_chu_y và chỉ các em đó."""

# Gọi mô hình cho nhận xét không có người chờ nên cho phép lâu hơn hỏi đáp.
THOI_GIAN = 90


async def viet_nhan_xet(lop_hoc_id: int, thang: int, nam: int) -> dict:
    async with ApiNghiepVu() as api:
        try:
            so_lieu = await api.lay(f"/api/noi-bo/lop/{lop_hoc_id}/so-lieu", thang=thang, nam=nam)
        except KhongDuocXem as e:
            raise LoiTroLy("Không tìm thấy lớp.", 404) from e
        if not so_lieu["hocSinh"]:
            raise LoiTroLy("Tháng này lớp chưa có dữ liệu.")

        can_chu_y = [x["maHs"] for x in so_lieu["hocSinh"] if x["lyDoCanChuY"]]
        tin_nhan = [{"role": "system", "content": HUONG_DAN},
                    {"role": "user", "content": json.dumps(_rut_gon(so_lieu), ensure_ascii=False)}]
        ket_qua = await _goi_den_khi_dung(tin_nhan, set(can_chu_y))

        # Em nào cần chú ý do quy định trong Web API quyết định, mô hình chỉ viết lời.
        await api.gui("/api/noi-bo/nhan-xet", {
            "lopHocId": lop_hoc_id, "thang": thang, "nam": nam, "noiDung": ket_qua["nhan_xet_chung"][:4000],
            "hocSinh": [{"maHs": ma, "noiDung": ket_qua["hoc_sinh"][ma][:2000], "canChuY": True} for ma in can_chu_y]})
        return {"lopHocId": lop_hoc_id, "soHocSinhCanChuY": len(can_chu_y)}


def _rut_gon(so_lieu: dict) -> dict:
    """Tính sẵn các con số chung của lớp, mô hình chỉ việc viết thành lời."""
    hoc_sinh = so_lieu["hocSinh"]
    diem = [x["diemTrungBinh"] for x in hoc_sinh if x["diemTrungBinh"] is not None]
    truoc = [x["diemThangTruoc"] for x in hoc_sinh if x["diemThangTruoc"] is not None]
    tong_buoi = sum(x["soBuoi"] for x in hoc_sinh)
    return {
        "lop": so_lieu["tenLop"], "mon": so_lieu["tenMon"], "thang": f"{so_lieu['thang']}/{so_lieu['nam']}",
        "so_hoc_sinh": len(hoc_sinh), "so_buoi_hoc": so_lieu["soBuoi"], "diem_chuan_cua_lop": so_lieu["diemChuan"],
        "diem_trung_binh": round(sum(diem) / len(diem), 2) if diem else None,
        "diem_trung_binh_thang_truoc": round(sum(truoc) / len(truoc), 2) if truoc else None,
        "ty_le_di_hoc": round(100 * (1 - sum(x["soBuoiNghi"] for x in hoc_sinh) / tong_buoi), 1) if tong_buoi else None,
        "so_em_dat_diem_chuan": sum(d >= so_lieu["diemChuan"] for d in diem),
        "can_chu_y": [x for x in hoc_sinh if x["lyDoCanChuY"]]}


async def _goi_den_khi_dung(tin_nhan: list[dict], can_co: set[str]) -> dict:
    """Mô hình trả sai dạng hoặc thiếu em thì gọi lại một lần, vẫn sai thì báo lỗi để tác vụ định kỳ chạy lại sau."""
    for _ in range(2):
        try:
            chu = (await mo_hinh.goi(tin_nhan, thoi_gian=THOI_GIAN)).get("content") or ""
            m = re.search(r"\{.*\}", chu, re.DOTALL)
            du_lieu = json.loads(m.group()) if m else {}
            hoc_sinh = {str(x["ma_hs"]).upper(): str(x["nhan_xet"]).strip() for x in du_lieu.get("hoc_sinh", [])}
            if str(du_lieu.get("nhan_xet_chung") or "").strip() and all(hoc_sinh.get(ma) for ma in can_co):
                return {"nhan_xet_chung": MA_HS.sub("một em", str(du_lieu["nhan_xet_chung"]).strip()),
                        "hoc_sinh": {ma: MA_HS.sub("em", chu) for ma, chu in hoc_sinh.items()}}
            log.warning("Nhận xét thiếu nội dung, gọi lại")
        except LoiMoHinh as e:
            log.warning("Mô hình lỗi: %s", e)
            raise LoiTroLy("Trợ lý AI đang bận, thử lại sau.", 503) from e
        except (ValueError, KeyError, TypeError, AttributeError):
            log.warning("Nhận xét sai dạng JSON, gọi lại")
    raise LoiTroLy("Mô hình trả lời sai dạng.", 502)
