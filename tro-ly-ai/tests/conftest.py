"""Web API giả và mô hình giả, để kiểm thử không cần CSDL, mạng và khóa AI."""
import json

import httpx
import pytest
from fastapi.testclient import TestClient

from app import api_nghiep_vu, cau_hinh, mo_hinh
from app.main import app

KHOA = "khoa-dich-vu-chi-dung-khi-kiem-thu-01"

HOC_SINH = {
    1: [("HS00001", "Vũ Quang Hà", ["9A1 Toán", "9A1 Tiếng Anh"]), ("HS00002", "Vũ Quang Hạ", ["9A2 Toán"]),
        ("HS00003", "Trần Thanh Chi", ["9A1 Toán"]), ("HS00004", "Trần Thanh Chi", ["9A2 Toán"]),
        ("HS00005", "Lê Đức Anh", ["9A1 Toán"]), ("HS00006", "Lê Đức Anh Tú", ["9A1 Toán"])],
    2: [("HS00007", "Phạm Thu Nga", ["9A1 Toán"])],
}
TAI_KHOAN = {
    "quanly": [{"maVaiTro": "QLTT", "coSoId": None}],
    "qlcs1": [{"maVaiTro": "QLCS", "coSoId": 1}],
    "giaovien": [{"maVaiTro": "GV", "coSoId": 1}],
}


def _dong(co_so, ma, ten, lop, mon, diem, nghi, ly_do):
    return {"hocSinhId": int(ma[2:]), "maHs": ma, "hoTen": ten, "coSoId": co_so, "lopHocId": 1, "tenLop": lop, "tenMon": mon,
            "diemTrungBinh": diem, "soBuoi": 8, "soBuoiNghi": nghi, "soLoi": 1, "soLoiDacBiet": 0, "lyDo": ly_do}


KET_QUA = {
    1: [_dong(1, "HS00001", "Vũ Quang Hà", "9A1", "Toán", 4.0, 4, ["Điểm trung bình 4", "Nghỉ 4 buổi"]),
        _dong(1, "HS00001", "Vũ Quang Hà", "9A1", "Tiếng Anh", 7.0, 0, []),
        _dong(1, "HS00003", "Trần Thanh Chi", "9A1", "Toán", 9.0, 0, []),
        _dong(1, "HS00004", "Trần Thanh Chi", "9A2", "Toán", None, 1, [])],
    2: [_dong(2, "HS00007", "Phạm Thu Nga", "9A1", "Toán", 6.0, 5, ["Nghỉ 5 buổi"])],
}


class GiaLap:
    """Ghi lại mọi thứ đã gửi ra ngoài để kiểm tra không lộ họ tên."""

    def __init__(self):
        self.gui_mo_hinh: list[dict] = []
        self.lich_su: list[dict] = []
        self.nhan_xet: list[dict] = []
        self.kich_ban: list = []

    def api(self, yc: httpx.Request) -> httpx.Response:
        duong_dan, ts = yc.url.path, yc.url.params
        if duong_dan.startswith("/api/noi-bo"):
            if yc.headers.get("X-Khoa-Dich-Vu") != KHOA:
                return httpx.Response(401)
            if yc.method == "POST":
                self.nhan_xet.append(json.loads(yc.content))
                return httpx.Response(204)
            hs = [{"maHs": "HS00001", "diemTrungBinh": 4.0, "diemThangTruoc": 6.0, "soBuoi": 8, "soBuoiNghi": 4, "soLoi": 1,
                   "soLoiDacBiet": 0, "lyDoCanChuY": ["Nghỉ 4 buổi"]},
                  {"maHs": "HS00003", "diemTrungBinh": 9.0, "diemThangTruoc": None, "soBuoi": 8, "soBuoiNghi": 0, "soLoi": 0,
                   "soLoiDacBiet": 0, "lyDoCanChuY": []}]
            return httpx.Response(200, json={"tenLop": "9A1", "tenMon": "Toán", "thang": 11, "nam": 2026, "soBuoi": 8, "diemChuan": 7,
                                             "diemTrungBinh": 6.05, "diemThangTruoc": 5.9, "tyLeDiHoc": 92.2,
                                             "hocSinh": hs})

        ten = yc.headers.get("Authorization", "").removeprefix("Bearer ")
        if ten not in TAI_KHOAN:
            return httpx.Response(401)
        co_so = [1, 2] if ten == "quanly" else [1]
        if duong_dan == "/api/xac-thuc/toi":
            return httpx.Response(200, json={"vaiTro": TAI_KHOAN[ten]})
        if duong_dan == "/api/danh-muc/co-so":
            return httpx.Response(200, json=[{"id": i, "tenCoSo": f"Cơ sở {i}"} for i in (1, 2)])
        if duong_dan == "/api/bao-cao/danh-ba":
            return httpx.Response(200, json=[{"hocSinhId": int(m[2:]), "maHs": m, "hoTen": t, "lop": l} for i in co_so for m, t, l in HOC_SINH[i]])
        if duong_dan == "/api/bao-cao/ket-qua-thang":
            return httpx.Response(200, json=KET_QUA[int(ts["coSoId"])] if ts["thang"] == "11" else [])
        if duong_dan == "/api/hoi-dap-ai":
            self.lich_su.append(json.loads(yc.content))
            return httpx.Response(200, json=len(self.lich_su))
        return httpx.Response(404)

    def ai(self, yc: httpx.Request) -> httpx.Response:
        self.gui_mo_hinh.append(json.loads(yc.content))
        buoc = self.kich_ban.pop(0)
        if isinstance(buoc, int):
            return httpx.Response(buoc)
        if isinstance(buoc, str):
            tin = {"role": "assistant", "content": buoc}
        else:
            tin = {"role": "assistant", "content": None, "tool_calls": [
                {"id": "1", "type": "function", "function": {"name": buoc[0], "arguments": json.dumps(buoc[1])}}]}
        return httpx.Response(200, json={"choices": [{"message": tin}]})

    @property
    def moi_thu_da_gui(self) -> str:
        return json.dumps(self.gui_mo_hinh, ensure_ascii=False)


@pytest.fixture
def gia(monkeypatch):
    g = GiaLap()
    monkeypatch.setattr(api_nghiep_vu, "transport", httpx.MockTransport(g.api))
    monkeypatch.setattr(mo_hinh, "transport", httpx.MockTransport(g.ai))
    monkeypatch.setattr(cau_hinh, "AI_DIA_CHI", "http://mo-hinh-gia/v1")
    monkeypatch.setattr(cau_hinh, "AI_MO_HINH", "gia")
    monkeypatch.setattr(cau_hinh, "KHOA_DICH_VU", KHOA)
    return g


@pytest.fixture
def client(gia):
    return TestClient(app)


@pytest.fixture
def hoi(client):
    def _hoi(cau_hoi, tai_khoan="qlcs1", ma=200):
        ph = client.post("/hoi-dap", json={"cauHoi": cau_hoi}, headers={"Authorization": f"Bearer {tai_khoan}"})
        assert ph.status_code == ma, ph.text
        return ph.json()
    return _hoi
