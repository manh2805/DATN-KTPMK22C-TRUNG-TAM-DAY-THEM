"""Đổi họ tên học sinh thành mã trước khi gửi cho mô hình, và đổi ngược lại khi nhận câu trả lời.

Mô hình là dịch vụ bên ngoài nên không được nhận họ tên, số điện thoại, địa chỉ.
"""
import re
import unicodedata
from collections import defaultdict

from .loi import TraLoiNgay

SO_DIEN_THOAI = re.compile(r"(?<!\d)(?:\+?84|0)(?:[\s.\-]?\d){8,10}(?!\d)")
MA_HS = re.compile(r"HS\d{5,}", re.IGNORECASE)
TEN_LOP = re.compile(r"\b\d{1,2}[A-Za-z]{1,2}\d{0,2}\b")

HO = {"nguyen", "tran", "le", "pham", "hoang", "huynh", "phan", "vu", "vo", "dang", "bui", "do", "ho", "ngo", "duong", "ly",
      "dinh", "trinh", "mai", "dao", "ha", "luong", "luu", "cao", "ta", "doan", "to", "quach", "thai", "chu", "nghiem", "lam"}

GOI_HOC_SINH = {"em", "bạn", "cháu", "bé", "con", "trò", "sinh"}

# Từ viết hoa hay gặp nhưng không phải tên người.
KHONG_PHAI_TEN = {"toan", "van", "ngu", "tieng", "anh", "hoa", "ly", "vat", "sinh", "co", "khoi", "lop", "mon", "thang", "kscl", "hs", "noi"}


def bo_dau(chu: str) -> str:
    """Bỏ dấu và đổi sang chữ thường. Chữ dạng NFC thì kết quả dài đúng bằng ban đầu, nên vị trí không bị lệch."""
    ket_qua = []
    for c in chu:
        goc = unicodedata.normalize("NFD", c)[0]
        ket_qua.append({"đ": "d", "Đ": "d"}.get(goc, goc).lower()[:1])
    return "".join(ket_qua)


class AnDanh:
    def __init__(self, danh_ba: list[dict]):
        """danh_ba là danh sách {maHs, hoTen, lop} của các em mà người hỏi được xem."""
        self.hoc_sinh = {x["maHs"].upper(): x for x in danh_ba}
        self.theo_ten = defaultdict(list)
        for x in danh_ba:
            self.theo_ten[bo_dau(self._gon(x["hoTen"]))].append(x)
        # Tên dài xét trước để "Trần Thị Mai Anh" không bị nhận nhầm thành "Trần Thị Mai".
        cac_ten = sorted(self.theo_ten, key=len, reverse=True)
        self.mau_ten = re.compile(r"(?<!\w)(" + "|".join(map(re.escape, cac_ten)) + r")(?!\w)") if cac_ten else None

    @staticmethod
    def _gon(chu: str) -> str:
        return " ".join(unicodedata.normalize("NFC", chu).split())

    # ----- Chiều đi: họ tên thành mã -----

    def che_cau_hoi(self, cau_hoi: str) -> str:
        """Thay họ tên trong câu hỏi bằng mã. Không rõ là em nào thì hỏi lại, không gửi tên cho mô hình."""
        cau = SO_DIEN_THOAI.sub("[số điện thoại]", self._gon(cau_hoi))
        lop = {bo_dau(x) for x in TEN_LOP.findall(cau)}

        # Người dùng đã ghi cả họ tên lẫn mã thì chỉ giữ mã.
        for ma in set(MA_HS.findall(cau)):
            hs = self.hoc_sinh.get(ma.upper())
            if hs is None:
                raise TraLoiNgay(f"Không tìm thấy học sinh có mã {ma.upper()} trong dữ liệu bạn được xem.")
            ten = bo_dau(self._gon(hs["hoTen"]))
            cau = self._thay(cau, re.compile(rf"(?<!\w){re.escape(ten)}(?!\w)\s*(?=\(?{ma})", re.IGNORECASE), lambda _: "")

        if self.mau_ten:
            cau = self._thay(cau, self.mau_ten, lambda ten: self._chon(ten, self.theo_ten[bo_dau(ten)], lop))
        cau = self._che_ten_goi(cau, lop)
        self._kiem_tra_ten_la(cau)
        return cau

    @staticmethod
    def _thay(cau: str, mau: re.Pattern, doi) -> str:
        """Tìm trên câu đã bỏ dấu, thay trên câu gốc."""
        khong_dau = bo_dau(cau)
        for m in reversed(list(mau.finditer(khong_dau))):
            cau = cau[:m.start()] + doi(cau[m.start():m.end()]) + cau[m.end():]
        return cau

    def _che_ten_goi(self, cau: str, lop: set[str]) -> str:
        """Xử lý cách gọi tắt như "em Chi", "bạn Thanh Chi"."""
        cac_tu = list(re.finditer(r"\w+", cau))
        for i in reversed(range(len(cac_tu) - 1)):
            if cac_tu[i].group().lower() not in GOI_HOC_SINH:
                continue
            dau = cac_tu[i + 1].start()
            cum = self._cum_viet_hoa(cau[dau:])
            if cum:
                # "em Chi Toán" thì bỏ chữ Toán ở cuối, vì đó là tên môn.
                while len(cum) > 1 and bo_dau(cum[-1]) in KHONG_PHAI_TEN and not self._tim_ten_goi(" ".join(cum)):
                    cum.pop()
                cac_ten = [" ".join(cum)]
            else:
                # Gõ chữ thường thì thử 3 từ đứng sau, rồi 2 từ, rồi 1 từ.
                cac_ten = [cau[dau:x.end()] for x in reversed(cac_tu[i + 1:i + 4])]
            for ten in cac_ten:
                if ung_vien := self._tim_ten_goi(ten):
                    cau = cau[:dau] + self._chon(ten, ung_vien, lop) + cau[dau + len(ten):]
                    break
            else:
                if cum and bo_dau(cum[0]) not in KHONG_PHAI_TEN:
                    raise TraLoiNgay(f"Không tìm thấy học sinh tên {cac_ten[0]} trong dữ liệu bạn được xem.")
        return cau

    @staticmethod
    def _viet_hoa(tu: str) -> bool:
        return tu.isalpha() and tu[0].isupper()

    def _cum_viet_hoa(self, cau: str) -> list[str]:
        """Các từ viết hoa liền nhau ở đầu câu, gặp dấu câu thì dừng. Ví dụ "Phạm Thu Nga, lớp 9A1" lấy 3 từ."""
        cum = []
        for tu in cau.split():
            chu = tu.strip(".,;:?!()\"")
            if not self._viet_hoa(chu):
                break
            cum.append(chu)
            if not tu.endswith(chu):
                break
        return cum

    def _tim_ten_goi(self, ten: str) -> list[dict]:
        """Tìm em có phần cuối họ tên trùng với cách gọi. Có em đúng cả dấu thì chỉ lấy các em đó."""
        cuoi = " " + bo_dau(ten)
        ket_qua = [x for khong_dau, nhom in self.theo_ten.items() if (" " + khong_dau).endswith(cuoi) for x in nhom]
        dung_dau = [x for x in ket_qua if (" " + self._gon(x["hoTen"]).lower()).endswith(" " + ten.lower())]
        # Gõ chữ thường không dấu, hoặc chữ như "Toán", thì dễ nhầm với từ khác nên phải đúng cả dấu mới nhận.
        phai_dung_dau = not self._viet_hoa(ten.split()[0]) or bo_dau(ten) in KHONG_PHAI_TEN
        return dung_dau if dung_dau or phai_dung_dau else ket_qua

    def _chon(self, ten: str, ung_vien: list[dict], lop: set[str]) -> str:
        dung_dau = [x for x in ung_vien if self._gon(x["hoTen"]).lower().endswith(ten.lower())]
        ung_vien = dung_dau or ung_vien
        if lop:
            ung_vien = [x for x in ung_vien if any(bo_dau(l.split()[0]) in lop for l in x["lop"])] or ung_vien
        if len(ung_vien) > 1:
            vi_du = "; ".join(f"{x['hoTen']} ({x['maHs']}, {', '.join(x['lop']) or 'chưa có lớp'})" for x in ung_vien[:5])
            raise TraLoiNgay(f"Có {len(ung_vien)} học sinh tên {ten}: {vi_du}{'; ...' if len(ung_vien) > 5 else ''}. "
                             "Bạn hỏi lại và ghi kèm mã học sinh nhé.")
        return ung_vien[0]["maHs"]

    def _kiem_tra_ten_la(self, cau: str) -> None:
        """Còn cụm từ viết hoa bắt đầu bằng một họ mà không có trong danh sách thì dừng lại, không gửi đi."""
        for m in re.finditer(r"\w+", cau):
            if bo_dau(m.group()) in HO:
                cum = self._cum_viet_hoa(cau[m.start():])
                if len(cum) > 1 and not {bo_dau(x) for x in cum[1:]} <= KHONG_PHAI_TEN:
                    raise TraLoiNgay(f"Không tìm thấy học sinh tên {' '.join(cum)} trong dữ liệu bạn được xem.")

    def che_du_lieu(self, chu: str) -> str:
        """Lớp chặn cuối cho dữ liệu sắp gửi đi: còn sót họ tên hay số điện thoại thì bỏ."""
        chu = SO_DIEN_THOAI.sub("[số điện thoại]", unicodedata.normalize("NFC", chu))
        return self._thay(chu, self.mau_ten, lambda _: "[học sinh]") if self.mau_ten else chu

    # ----- Chiều về: mã thành họ tên -----

    def mo(self, cau_tra_loi: str) -> str:
        def doi(m: re.Match) -> str:
            hs = self.hoc_sinh.get(m.group(0).upper())
            return f"{hs['hoTen']} ({hs['maHs']})" if hs else m.group(0)

        return MA_HS.sub(doi, cau_tra_loi)


def cac_ma(chu: str) -> set[str]:
    return {x.upper() for x in MA_HS.findall(chu)}
