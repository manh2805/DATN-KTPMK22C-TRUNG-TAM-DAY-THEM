from tests.conftest import HOC_SINH, KHOA

THANG = {"thang": 11, "nam": 2026}


def khong_lo_ten(gia):
    for nhom in HOC_SINH.values():
        for _, ten, _ in nhom:
            assert ten not in gia.moi_thu_da_gui


def test_tra_loi_co_so_lieu_va_khong_gui_ho_ten(hoi, gia):
    gia.kich_ban = [("tim_hoc_sinh", {**THANG, "lop": "9A1", "mon": "toan", "nghi_tu": 4}), "Có 1 em:\n- HS00001 nghỉ 4 buổi."]
    kq = hoi("Tháng 11 lớp 9A1 môn Toán có ai nghỉ quá 3 buổi?")
    assert kq["cauTraLoi"] == "Có 1 em:\n- Vũ Quang Hà (HS00001) nghỉ 4 buổi."
    assert kq["nguon"] == ["Kết quả học tập tháng 11/2026, lớp 9A1 môn toan"]
    assert kq["bang"] == [{"maHs": "HS00001", "hoTen": "Vũ Quang Hà", "coSo": "Cơ sở 1", "lop": "9A1", "mon": "Toán",
                           "diemTrungBinh": 4.0, "soBuoiNghi": 4, "soLoiDacBiet": 0}]
    # Số liệu gửi cho mô hình đã lọc đúng một em, chỉ có mã.
    so_lieu = gia.gui_mo_hinh[1]["messages"][-1]["content"]
    assert '"tong_so_dong": 1' in so_lieu and "HS00001" in so_lieu and "HS00003" not in so_lieu
    khong_lo_ten(gia)
    assert gia.lich_su == [{"cauHoi": "Tháng 11 lớp 9A1 môn Toán có ai nghỉ quá 3 buổi?", "cauTraLoi": kq["cauTraLoi"]}]


def test_ten_trong_cau_hoi_duoc_doi_thanh_ma(hoi, gia):
    gia.kich_ban = [("tim_hoc_sinh", THANG), "HS00001 điểm 4."]
    hoi("Em Vũ Quang Hà điểm Toán bao nhiêu?")
    assert gia.gui_mo_hinh[0]["messages"][1]["content"] == "Em HS00001 điểm Toán bao nhiêu?"
    khong_lo_ten(gia)


def test_co_so_khong_duoc_xem(hoi, gia):
    assert "không có quyền" in hoi("Cơ sở 2 tháng này thế nào?")["cauTraLoi"]
    assert "Không tìm thấy học sinh" in hoi("Em Phạm Thu Nga nghỉ mấy buổi?")["cauTraLoi"]
    assert gia.gui_mo_hinh == []  # Trả lời luôn, không gửi gì ra ngoài.
    # Mô hình tự chọn cơ sở 2 thì cũng không lấy được dữ liệu.
    gia.kich_ban = [("tim_hoc_sinh", {**THANG, "co_so": 2}), "Không có quyền xem."]
    hoi("So sánh các cơ sở")
    assert "không có quyền" in gia.gui_mo_hinh[1]["messages"][-1]["content"]


def test_quan_ly_trung_tam_xem_ca_hai_co_so(hoi, gia):
    gia.kich_ban = [("tim_hoc_sinh", {**THANG, "sap_xep": "nghi_nhieu", "so_dong": "1", "co_so": 0}), "HS00007 nghỉ nhiều nhất, 5 buổi."]
    assert "Phạm Thu Nga (HS00007)" in hoi("Ai nghỉ nhiều nhất tháng 11?", "quanly")["cauTraLoi"]


def test_khong_goi_ham_thi_khong_nhan_cau_tra_loi(hoi, gia):
    gia.kich_ban = ["Thủ đô nước Pháp là Paris."]
    assert "chỉ trả lời được câu hỏi về tình hình học tập" in hoi("Thủ đô nước Pháp là gì?")["cauTraLoi"]


def test_mo_hinh_bia_ma_hoc_sinh_thi_khong_nhan(hoi, gia):
    gia.kich_ban = [("tim_hoc_sinh", {**THANG, "lop": "9A1"}), "HS00005 nghỉ 9 buổi."]
    kq = hoi("Ai nghỉ nhiều nhất lớp 9A1?")
    assert "chưa trả lời chắc chắn" in kq["cauTraLoi"] and kq["bang"] == []


def test_khong_co_du_lieu(hoi, gia):
    gia.kich_ban = [("tim_hoc_sinh", {"thang": 5, "nam": 2026}), "Không tìm thấy dữ liệu tháng 5/2026."]
    kq = hoi("Tháng 5 ai điểm cao nhất?")
    assert "Không tìm thấy dữ liệu" in gia.gui_mo_hinh[1]["messages"][-1]["content"]
    assert kq["nguon"] == []


def test_mo_hinh_goi_ham_mai_khong_dung(hoi, gia):
    gia.kich_ban = [("ham_la", {})] * 4
    assert "chưa trả lời chắc chắn" in hoi("Lớp nào học tốt?")["cauTraLoi"]


def test_mo_hinh_loi_thi_bao_thu_lai_va_van_luu_cau_hoi(hoi, gia, monkeypatch):
    monkeypatch.setattr("asyncio.sleep", lambda _: _xong())
    gia.kich_ban = [503, 503]
    assert "thử lại sau" in hoi("Lớp nào nghỉ nhiều?", ma=503)["title"]
    assert gia.lich_su == [{"cauHoi": "Lớp nào nghỉ nhiều?", "cauTraLoi": None}]


async def _xong():
    return None


def test_dang_nhap_va_vai_tro(hoi, client):
    assert client.post("/hoi-dap", json={"cauHoi": "a"}).status_code == 401
    hoi("Lớp nào nghỉ nhiều?", "token-sai", 401)
    hoi("Lớp nào nghỉ nhiều?", "giaovien", 403)
    hoi("   ", ma=400)


def test_nhan_xet_thang(client, gia):
    than = {"lopHocId": 1, "thang": 11, "nam": 2026}
    assert client.post("/nhan-xet", json=than).status_code == 401
    # Lần đầu mô hình quên một em nên bị gọi lại.
    gia.kich_ban = ['{"nhan_xet_chung": "Ổn", "hoc_sinh": []}',
                    '```json\n{"nhan_xet_chung": "Lớp có HS00001 nghỉ nhiều.", "hoc_sinh": [{"ma_hs": "HS00001", "nhan_xet": "Cần đi học đều."}, {"ma_hs": "HS00003", "nhan_xet": "Tốt."}]}\n```']
    ph = client.post("/nhan-xet", json=than, headers={"X-Khoa-Dich-Vu": KHOA})
    assert ph.json() == {"lopHocId": 1, "soHocSinhCanChuY": 1}
    assert '"diem_trung_binh": 6.05' in gia.gui_mo_hinh[0]["messages"][-1]["content"]
    assert gia.nhan_xet[0]["noiDung"] == "Lớp có một em nghỉ nhiều."
    assert gia.nhan_xet[0]["hocSinh"] == [{"maHs": "HS00001", "noiDung": "Cần đi học đều.", "canChuY": True}]
