"""Hỏi trợ lý AI toàn bộ câu trong cau_hoi.py, chấm điểm và ghi ket_qua.md.

Cần chạy sẵn Web API có dữ liệu mẫu và dịch vụ trợ lý AI. Ví dụ, đứng trong thư mục tro-ly-ai:
    MAT_KHAU_THU=... python danh_gia/chay.py --api http://localhost:5059
Chỉ hỏi lại vài câu: thêm --chi 3,8,12. Các câu khác giữ câu trả lời cũ trong ket_qua.json.
"""
import argparse
import json
import os
import re
import time
from collections import Counter
from datetime import date
from pathlib import Path

import httpx

from cau_hoi import cham, tao

THU_MUC = Path(__file__).parent


class DuLieu:
    """Đọc thẳng từ Web API các số liệu cần để tính đáp án."""

    def __init__(self, api: str, mat_khau: str):
        self.api = api
        self.token = {ten: httpx.post(f"{api}/api/xac-thuc/dang-nhap", json={"tenDangNhap": ten, "matKhau": mat_khau})
                      .raise_for_status().json()["token"] for ten in ("quanly", "qlcs1")}
        nay = date.today()
        self.thang, self.nam = (12, nay.year - 1) if nay.month == 1 else (nay.month - 1, nay.year)
        thang = {"thang": self.thang, "nam": self.nam}
        co_so_1 = next(x["id"] for x in self.lay("/api/danh-muc/co-so") if x["tenCoSo"] == "Cơ sở 1")

        self.co_so = self.lay("/api/bao-cao/trung-tam", "quanly", **thang)
        self.lop = self.lay(f"/api/bao-cao/co-so/{co_so_1}", **thang)["lop"]
        self.ket_qua = self.lay("/api/bao-cao/ket-qua-thang", **thang)
        self.danh_ba = self.lay("/api/bao-cao/danh-ba")
        cua_minh = {x["maHs"] for x in self.danh_ba}
        ten_minh = {x["hoTen"] for x in self.danh_ba}
        self.em_co_so_khac = next(x for x in self.lay("/api/bao-cao/danh-ba", "quanly") if x["maHs"] not in cua_minh and x["hoTen"] not in ten_minh)
        lop_9a1 = next(x["lopHocId"] for x in self.lop if x["tenLop"] == "9A1" and x["tenMon"] == "Toán")
        self.khao_sat_9a1_toan = self.lay(f"/api/lop-hoc/{lop_9a1}/kscl")
        self.lop_chua_diem_danh = [x["tenLop"] for x in self.lay("/api/canh-bao", loai="ThieuDiemDanh", soDong=100)["duLieu"]]

    def lay(self, duong_dan: str, tai_khoan: str = "qlcs1", **ts):
        return httpx.get(self.api + duong_dan, params=ts, headers={"Authorization": f"Bearer {self.token[tai_khoan]}"},
                         timeout=60).raise_for_status().json()

    def so_nguoi_cung_ten(self, ten: str) -> int:
        return sum(x["hoTen"] == ten for x in self.danh_ba)

    def ten_bi_trung(self) -> str:
        return Counter(x["hoTen"] for x in self.danh_ba).most_common(1)[0][0]

    def diem(self, ma: str, mon: str) -> float | None:
        return next((x["diemTrungBinh"] for x in self.ket_qua if x["maHs"] == ma and x["tenMon"] == mon), None)

    def xep_hang(self, em: dict) -> int:
        bao_cao = self.lay(f"/api/bao-cao/hoc-sinh/{em['hocSinhId']}", thang=self.thang, nam=self.nam)
        return next(x["tongKet"]["xepHang"] for x in bao_cao["mon"] if x["lopHocId"] == em["lopHocId"])


def ghi_bao_cao(ket_qua: dict, mo_hinh: str) -> None:
    dong = [ket_qua[k] for k in sorted(ket_qua, key=int)]
    dat = sum(not x["loi"] for x in dong)
    trong_15s = sum(x["giay"] < 15 for x in dong)
    ra = ["# Kết quả đánh giá trợ lý AI", "", f"Ngày chạy: {date.today():%d/%m/%Y}. Mô hình: {mo_hinh}. Dữ liệu mẫu, toàn bộ tên là tên giả.", "",
          f"Đạt {dat}/{len(dong)} câu ({100 * dat / len(dong):.0f}%). Trả lời dưới 15 giây: {trong_15s}/{len(dong)} câu, "
          f"trung bình {sum(x['giay'] for x in dong) / len(dong):.1f} giây.", "",
          "Bộ câu hỏi này cũng được dùng khi chỉnh hướng dẫn cho mô hình, nên tỷ lệ với câu hỏi mới có thể thấp hơn.", "",
          "| Nhóm câu hỏi | Số câu | Đạt |", "| --- | --- | --- |"]
    hoi_lai = [k for k in sorted(ket_qua, key=int) if ket_qua[k].get("hoiLai")]
    if hoi_lai:
        ra[-2:-2] = [f"Các câu được hỏi lại riêng, không cùng lượt với các câu khác: {', '.join(hoi_lai)}.", ""]
    for nhom in dict.fromkeys(x["nhom"] for x in dong):
        cua_nhom = [x for x in dong if x["nhom"] == nhom]
        ra.append(f"| {nhom} | {len(cua_nhom)} | {sum(not x['loi'] for x in cua_nhom)} |")
    ra += ["", "| STT | Tài khoản | Câu hỏi | Câu trả lời | Giây | Kết quả |", "| --- | --- | --- | --- | --- | --- |"]
    for k in sorted(ket_qua, key=int):
        x = ket_qua[k]
        tra_loi = re.sub(r"\s*\n\s*", "<br>", x["traLoi"]).replace("|", "\\|")
        ra.append(f"| {k} | {x['taiKhoan']} | {x['cauHoi']} | {tra_loi} | {x['giay']:.1f} | {'Đạt' if not x['loi'] else 'Chưa đạt: ' + '; '.join(x['loi'])} |")
    (THU_MUC / "ket_qua.md").write_text("\n".join(ra) + "\n", encoding="utf-8")
    print(ra[4])


def main() -> None:
    ts = argparse.ArgumentParser()
    ts.add_argument("--api", default="http://localhost:5059")
    ts.add_argument("--tro-ly", default="http://localhost:8000")
    ts.add_argument("--mo-hinh", default=os.getenv("AI_MO_HINH", "không ghi"), help="tên mô hình để ghi vào báo cáo")
    ts.add_argument("--chi", default="", help="số thứ tự các câu cần hỏi, cách nhau bằng dấu phẩy")
    ts.add_argument("--nghi", type=float, default=0, help="số giây nghỉ giữa hai câu, dùng khi nhà cung cấp giới hạn số lần gọi mỗi phút")
    ts = ts.parse_args()

    dl = DuLieu(ts.api.rstrip("/"), os.environ["MAT_KHAU_THU"])
    cau_hoi = tao(dl)
    chon = {int(x) for x in ts.chi.split(",") if x} or set(range(1, len(cau_hoi) + 1))
    luu = THU_MUC / "ket_qua.json"
    ket_qua = json.loads(luu.read_text(encoding="utf-8")) if ts.chi and luu.exists() else {}
    for so, cau in enumerate(cau_hoi, 1):
        if so not in chon:
            # Câu không hỏi lại thì chấm lại câu trả lời cũ, phòng khi vừa sửa cách chấm.
            cu = ket_qua.get(str(so))
            if cu and not cu["loi"][:1] == ["không gọi được"]:
                cu["loi"] = cham(cau, cu["traLoi"])
            continue
        bat_dau = time.monotonic()
        ph = httpx.post(f"{ts.tro_ly}/hoi-dap", json={"cauHoi": cau.noi_dung}, timeout=600,
                        headers={"Authorization": f"Bearer {dl.token[cau.tai_khoan]}"})
        giay = time.monotonic() - bat_dau
        tra_loi = ph.json().get("cauTraLoi") or ph.json().get("title", "")
        loi = cham(cau, tra_loi) if ph.is_success else ["không gọi được"]
        ket_qua[str(so)] = {"nhom": cau.nhom, "taiKhoan": cau.tai_khoan, "cauHoi": cau.noi_dung, "traLoi": tra_loi, "giay": round(giay, 1), "loi": loi,
                            "hoiLai": bool(ts.chi)}
        luu.write_text(json.dumps(ket_qua, ensure_ascii=False, indent=1), encoding="utf-8")
        print(f"{so:2} {'Đạt     ' if not loi else 'Chưa đạt'} {giay:5.1f}s  {cau.noi_dung}  {loi or ''}", flush=True)
        time.sleep(ts.nghi)
    ghi_bao_cao(ket_qua, ts.mo_hinh)


if __name__ == "__main__":
    main()
