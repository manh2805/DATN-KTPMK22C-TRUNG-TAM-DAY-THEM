import pytest

from app.an_danh import AnDanh, bo_dau
from app.loi import TraLoiNgay
from tests.conftest import HOC_SINH

AN_DANH = AnDanh([{"maHs": m, "hoTen": t, "lop": l} for m, t, l in HOC_SINH[1]])


def test_bo_dau_giu_nguyen_do_dai():
    chu = "Đặng Thị Ngọc Ánh, lớp 9A1 đứng thứ mấy?"
    assert bo_dau(chu) == "dang thi ngoc anh, lop 9a1 dung thu may?"
    assert len(bo_dau(chu)) == len(chu)


@pytest.mark.parametrize("cau, mong_doi", [
    ("Em Vũ Quang Hà tháng này thế nào?", "Em HS00001 tháng này thế nào?"),
    ("vũ quang hạ nghỉ mấy buổi", "HS00002 nghỉ mấy buổi"),
    ("Trần Thanh Chi lớp 9A1 môn Toán", "HS00003 lớp 9A1 môn Toán"),
    ("tran thanh chi lop 9a2 diem the nao", "HS00004 lop 9a2 diem the nao"),
    ("Lê Đức Anh Tú và Lê Đức Anh", "HS00006 và HS00005"),
    ("Vũ Quang Hà (HS00001) học sao rồi", "(HS00001) học sao rồi"),
    ("em Chi lớp 9A2 thế nào", "em HS00004 lớp 9A2 thế nào"),
    ("bạn Đức Anh học ổn không", "bạn HS00005 học ổn không"),
    ("Lớp 9A1 môn Tiếng Anh có mấy em Toán yếu?", "Lớp 9A1 môn Tiếng Anh có mấy em Toán yếu?"),
    ("Có bao nhiêu học sinh Cơ sở 1 nghỉ?", "Có bao nhiêu học sinh Cơ sở 1 nghỉ?"),
    ("em Tú Toán mấy điểm", "em HS00006 Toán mấy điểm"),
    ("em thanh chi lớp 9A1 thế nào", "em HS00003 lớp 9A1 thế nào"),
    ("Lớp 9A1 có em điểm dưới 5 không, em đi học đủ không?", "Lớp 9A1 có em điểm dưới 5 không, em đi học đủ không?"),
    ("Thời tiết Hà Nội và môn Vật Lý, Lý Hóa thế nào?", "Thời tiết Hà Nội và môn Vật Lý, Lý Hóa thế nào?"),
    ("Phụ huynh 0912 345 678 hỏi về em Quang Hà", "Phụ huynh [số điện thoại] hỏi về em HS00001"),
])
def test_doi_ten_thanh_ma(cau, mong_doi):
    assert AN_DANH.che_cau_hoi(cau) == mong_doi


@pytest.mark.parametrize("cau, trong_cau", [
    ("Trần Thanh Chi học thế nào?", "Có 2 học sinh tên Trần Thanh Chi"),
    ("em Phạm Thu Nga học thế nào?", "Không tìm thấy học sinh tên Phạm Thu Nga"),
    ("Phạm Thu Nga học thế nào?", "Không tìm thấy học sinh tên Phạm Thu Nga"),
    ("Cho Phạm Thu Nga nghỉ có được không?", "Không tìm thấy học sinh tên Phạm Thu Nga"),
    ("NGUYỄN VĂN BÌNH học thế nào", "Không tìm thấy học sinh tên NGUYỄN VĂN BÌNH"),
    ("em Chi Lan nghỉ mấy buổi", "Không tìm thấy học sinh tên Chi Lan"),
    ("em Bình nghỉ mấy buổi", "Không tìm thấy học sinh tên Bình"),
    ("HS99999 nghỉ mấy buổi", "Không tìm thấy học sinh có mã HS99999"),
])
def test_khong_ro_la_ai_thi_hoi_lai(cau, trong_cau):
    with pytest.raises(TraLoiNgay, match=trong_cau):
        AN_DANH.che_cau_hoi(cau)


def test_doi_ma_ve_ten():
    assert AN_DANH.mo("Em HS00001 nghỉ 4 buổi.") == "Em Vũ Quang Hà (HS00001) nghỉ 4 buổi."


def test_du_lieu_gui_di_con_sot_ten_thi_bi_xoa():
    assert AN_DANH.che_du_lieu("Vũ Quang Hà, 0912345678, điểm 4.5") == "[học sinh], [số điện thoại], điểm 4.5"
