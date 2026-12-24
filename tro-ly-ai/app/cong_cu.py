"""Các hàm đọc dữ liệu mà mô hình được chọn dùng.

Mô hình không viết SQL và không gọi thẳng API. Nó chỉ chọn tên hàm và tham số, chương trình kiểm tra rồi mới lấy dữ liệu.
Việc lọc, đếm, sắp xếp làm ở đây để con số luôn đúng. Dữ liệu trả cho mô hình chỉ gồm mã học sinh và các con số.
"""
import re
from datetime import date

from .an_danh import bo_dau, cac_ma
from .api_nghiep_vu import ApiNghiepVu, KhongDuocXem

THANG_NAM = {
    "thang": {"type": "integer", "description": "Tháng từ 1 đến 12"},
    "nam": {"type": "integer", "description": "Năm có 4 chữ số"},
}
CO_SO = {"co_so": {"type": "integer", "description": "Số thứ tự cơ sở, ví dụ 1. Bỏ trống là mọi cơ sở được xem"}}
LOP_MON = {
    "lop": {"type": "string", "description": "Tên lớp, ví dụ 9A1. Bỏ trống là mọi lớp"},
    "mon": {"type": "string", "description": "Tên môn, ví dụ Toán. Bỏ trống là mọi môn"},
}


def _khai_bao(ten: str, mo_ta: str, tham_so: dict, bat_buoc: list[str]) -> dict:
    return {"type": "function", "function": {"name": ten, "description": mo_ta,
            "parameters": {"type": "object", "properties": tham_so, "required": bat_buoc}}}


KHAI_BAO = [
    _khai_bao("tong_hop_co_so", "Số liệu tháng của cả cơ sở: số lớp, số học sinh, tỷ lệ đi học, điểm trung bình, số em yếu, "
              "các lớp chưa chốt sổ. Dùng khi hỏi chung một cơ sở hoặc so sánh các cơ sở.", {**THANG_NAM, **CO_SO}, ["thang", "nam"]),
    _khai_bao("tong_hop_lop", "Số liệu tháng của từng lớp: sĩ số, số buổi, tỷ lệ đi học, điểm trung bình, số em yếu, "
              "số lỗi đặc biệt, đã chốt sổ chưa. Dùng khi hỏi chung một lớp, so sánh các lớp hoặc hỏi lớp nào.",
              {**THANG_NAM, **CO_SO, **LOP_MON}, ["thang", "nam"]),
    _khai_bao("tim_hoc_sinh", "Danh sách học sinh trong tháng theo điều kiện, mỗi em mỗi môn một dòng: điểm trung bình, số buổi học, "
              "số buổi nghỉ, số lỗi, số lỗi đặc biệt, lý do cần chú ý. Dùng cho câu hỏi ai, bao nhiêu em, em nào nhiều nhất.",
              {**THANG_NAM, **CO_SO, **LOP_MON,
               "nghi_tu": {"type": "integer", "description": "Số buổi nghỉ ít nhất. \"Từ 2 buổi trở lên\" thì ghi 2, \"quá 2 buổi\" thì ghi 3"},
               "diem_duoi": {"type": "number", "description": "Điểm trung bình nhỏ hơn mức này"},
               "diem_tu": {"type": "number", "description": "Điểm trung bình từ mức này trở lên"},
               "loi_dac_biet_tu": {"type": "integer", "description": "Có ít nhất bấy nhiêu lỗi đặc biệt"},
               "can_chu_y": {"type": "boolean", "description": "true là chỉ lấy các em cần chú ý"},
               "sap_xep": {"type": "string", "enum": ["diem_thap", "diem_cao", "nghi_nhieu", "loi_nhieu"]},
               "so_dong": {"type": "integer", "description": "Số dòng cần lấy, mặc định 30"}}, ["thang", "nam"]),
    _khai_bao("xem_hoc_sinh", "Kết quả tháng của một học sinh ở mọi môn em học: điểm trung bình, từng buổi học, lỗi, xếp hạng, "
              "điểm khảo sát chất lượng. Dùng cả khi so sánh các môn của một em.",
              {"ma_hs": {"type": "string", "description": "Mã học sinh, ví dụ HS00012"}, **THANG_NAM}, ["ma_hs", "thang", "nam"]),
    _khai_bao("xem_khao_sat", "Kết quả khảo sát chất lượng (KSCL) theo chương của một lớp một môn: số em đạt, chưa đạt.",
              {**LOP_MON, **CO_SO}, ["lop", "mon"]),
    _khai_bao("du_lieu_con_thieu", "Những chỗ chưa nhập: buổi chưa điểm danh, chưa có điểm, chưa nhập khảo sát, sổ tháng chưa chốt.",
              {**CO_SO, **LOP_MON}, []),
]

KHONG_CO = {"thong_bao": "Không tìm thấy dữ liệu."}
KHONG_QUYEN = {"thong_bao": "Người hỏi không có quyền xem dữ liệu này."}


def so_co_so(ten: str) -> int | None:
    """Lấy số 2 từ "Cơ sở 2"."""
    m = re.search(r"\d+", ten)
    return int(m.group()) if m else None


def _so(gia_tri, kieu=int):
    """Mô hình có thể gửi số dưới dạng chữ, hoặc gửi sai. Sai thì coi như bỏ trống."""
    try:
        return None if gia_tri in (None, "") else kieu(gia_tri)
    except (TypeError, ValueError):
        return None


class CongCu:
    def __init__(self, api: ApiNghiepVu, co_so_duoc_xem: dict[int, dict]):
        """co_so_duoc_xem có khóa là số thứ tự cơ sở (1, 2, 3), giá trị là {id, ten}."""
        self.api = api
        self.co_so = co_so_duoc_xem
        self.ma_da_xem: set[str] = set()
        self.nguon: list[str] = []
        # Bảng học sinh của lần tìm cuối cùng, hiện dưới câu trả lời để người dùng đối chiếu.
        self.bang: list[dict] = []

    async def chay(self, ten: str, tham_so: dict) -> dict:
        ham = {"tong_hop_co_so": self.tong_hop_co_so, "tong_hop_lop": self.tong_hop_lop, "tim_hoc_sinh": self.tim_hoc_sinh,
               "xem_hoc_sinh": self.xem_hoc_sinh, "xem_khao_sat": self.xem_khao_sat, "du_lieu_con_thieu": self.du_lieu_con_thieu}.get(ten)
        if ham is None:
            return {"thong_bao": f"Không có hàm {ten}."}
        try:
            ket_qua = await ham(tham_so)
        except KhongDuocXem:
            return KHONG_CO
        self.ma_da_xem |= cac_ma(str(ket_qua))
        return ket_qua

    # ----- Phần dùng chung -----

    def _thang(self, ts: dict) -> tuple[int, int] | None:
        thang, nam = _so(ts.get("thang")), _so(ts.get("nam"))
        return (thang, nam) if thang and nam and 1 <= thang <= 12 and 2000 <= nam <= 2100 else None

    def _loc_co_so(self, ts: dict) -> list[dict] | None:
        """Các cơ sở cần lấy. Trả None khi hỏi cơ sở không được xem."""
        so = _so(ts.get("co_so"))
        # Mô hình có lúc điền số 0 thay vì bỏ trống.
        if not so:
            return list(self.co_so.values())
        return [self.co_so[so]] if so in self.co_so else None

    @staticmethod
    def _khop(ts: dict, ten_lop: str, ten_mon: str) -> bool:
        lop, mon = bo_dau(str(ts.get("lop") or "")).replace("lop", "").strip(), bo_dau(str(ts.get("mon") or "")).strip()
        return (not lop or lop == bo_dau(ten_lop)) and (not mon or set(mon.split()) <= set(bo_dau(ten_mon).split()))

    def _ghi_nguon(self, noi_dung: str) -> None:
        if noi_dung not in self.nguon:
            self.nguon.append(noi_dung)

    @staticmethod
    def _pham_vi(ts: dict) -> str:
        phan = [f"lớp {ts['lop']}" if ts.get("lop") else "", f"môn {ts['mon']}" if ts.get("mon") else "",
                f"cơ sở {ts['co_so']}" if ts.get("co_so") else ""]
        return " ".join(x for x in phan if x) or "các lớp được xem"

    # ----- Các hàm -----

    async def tong_hop_co_so(self, ts: dict) -> dict:
        thang, co_so = self._thang(ts), self._loc_co_so(ts)
        if co_so is None:
            return KHONG_QUYEN
        if thang is None:
            return {"thong_bao": "Thiếu tháng hoặc năm."}
        ket_qua = []
        for cs in co_so:
            bc = await self.api.lay(f"/api/bao-cao/co-so/{cs['id']}", thang=thang[0], nam=thang[1])
            if bc["soLop"]:
                ket_qua.append({"co_so": cs["ten"], "so_lop": bc["soLop"], "so_hoc_sinh": bc["soHocSinh"],
                                "ty_le_di_hoc": bc["tyLeDiHoc"], "diem_tb": bc["diemTrungBinh"], "so_em_yeu": bc["soEmYeu"],
                                "so_loi_dac_biet": bc["soLoiDacBiet"], "so_so_chua_chot": bc["soSoChuaChot"],
                                "lop_chua_chot_so": [f"{x['tenLop']} {x['tenMon']}" for x in bc["lop"] if x["trangThaiSo"] != "DaChot"]})
        if not ket_qua:
            return KHONG_CO
        self._ghi_nguon(f"Báo cáo cơ sở tháng {thang[0]}/{thang[1]}")
        return {"thang": thang[0], "nam": thang[1], "ket_qua": ket_qua}

    async def tong_hop_lop(self, ts: dict) -> dict:
        thang, co_so = self._thang(ts), self._loc_co_so(ts)
        if co_so is None:
            return KHONG_QUYEN
        if thang is None:
            return {"thong_bao": "Thiếu tháng hoặc năm."}
        ket_qua = []
        for cs in co_so:
            bc = await self.api.lay(f"/api/bao-cao/co-so/{cs['id']}", thang=thang[0], nam=thang[1])
            ket_qua += [{"co_so": cs["ten"], "lop": x["tenLop"], "mon": x["tenMon"], "si_so": x["soHocSinh"], "so_buoi": x["soBuoi"],
                         "ty_le_di_hoc": x["tyLeDiHoc"], "diem_tb": x["diemTrungBinh"], "so_em_yeu": x["soEmYeu"],
                         "so_loi_dac_biet": x["soLoiDacBiet"], "da_chot_so": x["trangThaiSo"] == "DaChot"}
                        for x in bc["lop"] if self._khop(ts, x["tenLop"], x["tenMon"])]
        if not ket_qua:
            return KHONG_CO
        self._ghi_nguon(f"Báo cáo lớp tháng {thang[0]}/{thang[1]}, {self._pham_vi(ts)}")
        return {"thang": thang[0], "nam": thang[1], "ket_qua": ket_qua}

    async def tim_hoc_sinh(self, ts: dict) -> dict:
        thang, co_so = self._thang(ts), self._loc_co_so(ts)
        if co_so is None:
            return KHONG_QUYEN
        if thang is None:
            return {"thong_bao": "Thiếu tháng hoặc năm."}
        dong = []
        for cs in co_so:
            for x in await self.api.lay("/api/bao-cao/ket-qua-thang", coSoId=cs["id"], thang=thang[0], nam=thang[1]):
                if self._khop(ts, x["tenLop"], x["tenMon"]):
                    dong.append({"ma_hs": x["maHs"], "co_so": cs["ten"], "lop": x["tenLop"], "mon": x["tenMon"],
                                 "diem_tb": x["diemTrungBinh"], "so_buoi": x["soBuoi"], "so_buoi_nghi": x["soBuoiNghi"],
                                 "so_loi": x["soLoi"], "so_loi_dac_biet": x["soLoiDacBiet"], "ly_do_can_chu_y": x["lyDo"]})
        if not dong:
            return KHONG_CO
        self._ghi_nguon(f"Kết quả học tập tháng {thang[0]}/{thang[1]}, {self._pham_vi(ts)}")

        nghi_tu, loi_tu = _so(ts.get("nghi_tu")), _so(ts.get("loi_dac_biet_tu"))
        diem_duoi, diem_tu = _so(ts.get("diem_duoi"), float), _so(ts.get("diem_tu"), float)
        dong = [x for x in dong
                if (nghi_tu is None or x["so_buoi_nghi"] >= nghi_tu)
                and (loi_tu is None or x["so_loi_dac_biet"] >= loi_tu)
                and (diem_duoi is None or (x["diem_tb"] is not None and x["diem_tb"] < diem_duoi))
                and (diem_tu is None or (x["diem_tb"] is not None and x["diem_tb"] >= diem_tu))
                and (ts.get("can_chu_y") is not True or x["ly_do_can_chu_y"])]
        cach_xep = {"diem_cao": lambda x: -(x["diem_tb"] if x["diem_tb"] is not None else -1), "nghi_nhieu": lambda x: -x["so_buoi_nghi"],
                    "loi_nhieu": lambda x: -x["so_loi"], "diem_thap": lambda x: x["diem_tb"] if x["diem_tb"] is not None else 99}
        if ts.get("sap_xep") in cach_xep:
            dong.sort(key=cach_xep[ts["sap_xep"]])
        so_dong = min(max(_so(ts.get("so_dong")) or 30, 1), 60)
        self.bang = dong[:so_dong]
        return {"thang": thang[0], "nam": thang[1], "tong_so_dong": len(dong), "so_hoc_sinh_khac_nhau": len({x["ma_hs"] for x in dong}),
                "danh_sach": dong[:so_dong]}

    async def xem_hoc_sinh(self, ts: dict) -> dict:
        thang, ma = self._thang(ts), str(ts.get("ma_hs") or "").upper()
        if thang is None:
            return {"thong_bao": "Thiếu tháng hoặc năm."}
        danh_ba = {x["maHs"]: x["hocSinhId"] for x in await self.api.lay("/api/bao-cao/danh-ba")}
        if ma not in danh_ba:
            return KHONG_CO
        bc = await self.api.lay(f"/api/bao-cao/hoc-sinh/{danh_ba[ma]}", thang=thang[0], nam=thang[1])
        if not bc["mon"]:
            return KHONG_CO
        self._ghi_nguon(f"Kết quả tháng {thang[0]}/{thang[1]} của {ma}")
        cac_mon = []
        for m in bc["mon"]:
            tk = m["tongKet"] or {}
            # Chỉ lấy các cột cần thiết. Lý do nghỉ và ghi chú là chữ tự do, có thể có thông tin riêng nên không gửi đi.
            cac_mon.append({
                "lop": m["tenLop"], "mon": m["tenMon"], "diem_tb": tk.get("diemTrungBinh"), "xep_hang": tk.get("xepHang"),
                "so_buoi": len(m["buoi"]), "so_buoi_nghi": sum(b["trangThai"] == "Nghi" for b in m["buoi"]),
                "so_loi": tk.get("soLoi"), "so_loi_dac_biet": tk.get("soLoiDacBiet"), "muc_tiep_thu": tk.get("mucTiepThu"),
                "buoi": [{"ngay": b["ngay"], "diem_danh": {"CoMat": "có mặt", "Nghi": "nghỉ", "HocBu": "học bù"}.get(b["trangThai"], b["trangThai"]),
                          "diem": b["diem"], "loi": b["loi"]} for b in m["buoi"]],
                "khao_sat": [{"chuong": k["tenChuong"], "lan": k["lanThi"], "ngay": k["ngayThi"], "diem": k["diem"], "dat": k["dat"]}
                             for k in m["kscl"]]})
        return {"ma_hs": ma, "khoi": bc["khoi"], "thang": thang[0], "nam": thang[1], "mon": cac_mon}

    async def xem_khao_sat(self, ts: dict) -> dict:
        co_so = self._loc_co_so(ts)
        if co_so is None:
            return KHONG_QUYEN
        ket_qua = []
        for cs in co_so:
            lop = await self.api.lay("/api/lop-hoc", coSoId=cs["id"], tuKhoa=ts.get("lop"), soDong=100)
            for x in lop["duLieu"]:
                if self._khop(ts, x["tenLop"], x["tenMon"]):
                    kscl = await self.api.lay(f"/api/lop-hoc/{x['id']}/kscl")
                    ket_qua.append({"co_so": cs["ten"], "lop": x["tenLop"], "mon": x["tenMon"], "chuong": [
                        {"thu_tu": c["thuTu"], "ten": c["tenChuong"], "so_lan_thi": len(c["lanThi"]), "so_em_dat": c["soDat"],
                         "so_em_chua_dat": c["soChuaDat"]} for c in kscl if c["lanThi"]]})
        if not any(x["chuong"] for x in ket_qua):
            return KHONG_CO
        self._ghi_nguon(f"Khảo sát chất lượng {self._pham_vi(ts)}")
        return {"ket_qua": ket_qua}

    async def du_lieu_con_thieu(self, ts: dict) -> dict:
        co_so = self._loc_co_so(ts)
        if co_so is None:
            return KHONG_QUYEN
        lop_mon = bo_dau(str(ts.get("lop") or ""))
        noi_dung = []
        for cs in co_so:
            bang = await self.api.lay("/api/canh-bao", coSoId=cs["id"], soDong=100)
            # Cảnh báo gắn với học sinh có họ tên trong nội dung nên bỏ ra, chỉ lấy cảnh báo của lớp.
            noi_dung += [f"{cs['ten']}: {x['noiDung']}" for x in bang["duLieu"]
                         if x["hocSinhId"] is None and (not lop_mon or lop_mon == bo_dau(x["tenLop"] or ""))]
        self._ghi_nguon("Cảnh báo dữ liệu còn thiếu")
        return {"so_cho_thieu": len(noi_dung), "danh_sach": noi_dung[:60]} if noi_dung else {"thong_bao": "Dữ liệu đã nhập đủ."}


def thang_truoc(ngay: date) -> tuple[int, int]:
    return (12, ngay.year - 1) if ngay.month == 1 else (ngay.month - 1, ngay.year)
