import React from 'react';
import type { Campus } from '../../types';
import type { ApiChiTietHocPhiDto, ApiPhieuHocPhiDto } from '../../types/api';
import { formatCurrencyVND, formatDateVN } from '../../utils/format';
import { NHAN_HINH_THUC } from '../../utils/nhanHocPhi';

function ghiGiam(c: ApiChiTietHocPhiDto, matKhuyenHoc: boolean): string {
  if (c.loaiGiam === 'MienHocPhi') return 'Miễn';
  if (c.loaiGiam === 'KhuyenHoc') return matKhuyenHoc ? '0%' : `${c.phanTramGiam}%`;
  return '';
}

interface NoiDungPhieuProps {
  phieu: ApiPhieuHocPhiDto;
  coSo: Campus | null;
}

/** Nội dung một phiếu học phí, dùng để xem và để in (UC10) */
export const NoiDungPhieu: React.FC<NoiDungPhieuProps> = ({ phieu, coSo }) => {
  const coGiam = phieu.chiTiet.some((c) => c.loaiGiam);
  const coKhuyenHoc = phieu.chiTiet.some((c) => c.loaiGiam === 'KhuyenHoc');
  const coTienGiay = phieu.chiTiet.some((c) => c.tienGiayKiemTra > 0);
  const soCotTruoc = 3 + (coGiam ? 1 : 0) + (coTienGiay ? 1 : 0);

  return (
    <div className="phieu-hoc-phi">
      <div>
        <strong>{coSo?.name}</strong>
        {coSo?.addressLabel && <div>{coSo.addressLabel}</div>}
      </div>
      <h3>
        {phieu.loai === 'HangThang' ? 'PHIẾU HỌC PHÍ' : 'PHIẾU HỌC PHÍ HỌC ĐUỔI'} THÁNG{' '}
        {phieu.thang}/{phieu.nam}
      </h3>
      <div style={{ textAlign: 'center', marginBottom: 8 }}>Số phiếu: {phieu.soPhieu}</div>
      <div>
        Học sinh: <strong>{phieu.hoTen}</strong> ({phieu.maHs}), khối {phieu.khoi}
      </div>
      <div>
        Hạn nộp: <strong>{formatDateVN(phieu.hanNop)}</strong>
      </div>

      <div style={{ overflowX: 'auto' }}>
        <table>
          <thead>
            <tr>
              <th>Môn, lớp</th>
              <th className="so">Số buổi</th>
              <th className="so">Đơn giá</th>
              {coGiam && <th className="so">Giảm</th>}
              {coTienGiay && <th className="so">Giấy kiểm tra</th>}
              <th className="so">Thành tiền</th>
            </tr>
          </thead>
          <tbody>
            {phieu.chiTiet.map((c) => (
              <tr key={`${c.lopHocId}-${c.donGia}`}>
                <td>
                  {c.tenMon}, lớp {c.tenLop}
                </td>
                <td className="so">{c.soBuoi}</td>
                <td className="so">{formatCurrencyVND(c.donGia)}</td>
                {coGiam && <td className="so">{ghiGiam(c, phieu.matKhuyenHoc)}</td>}
                {coTienGiay && <td className="so">{formatCurrencyVND(c.tienGiayKiemTra)}</td>}
                <td className="so">{formatCurrencyVND(c.thanhTien)}</td>
              </tr>
            ))}
            {phieu.dieuChinh !== 0 && (
              <tr>
                <td colSpan={soCotTruoc}>Điều chỉnh: {phieu.lyDoDieuChinh}</td>
                <td className="so">{formatCurrencyVND(phieu.dieuChinh)}</td>
              </tr>
            )}
            <tr>
              <td colSpan={soCotTruoc}>
                <strong>Tổng cộng</strong>
              </td>
              <td className="so">
                <strong>{formatCurrencyVND(phieu.tongTien)}</strong>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      {phieu.thanhToan.map((t) => (
        <div key={t.id}>
          Đã nộp {formatCurrencyVND(t.soTien)} ngày {formatDateVN(t.ngayNop)} (
          {NHAN_HINH_THUC[t.hinhThuc].toLowerCase()}), người thu: {t.nguoiThu}
          {t.ghiChu ? `. ${t.ghiChu}` : ''}
        </div>
      ))}
      {phieu.daNop > 0 && (
        <div>
          Còn phải nộp: <strong>{formatCurrencyVND(phieu.conNo)}</strong>
        </div>
      )}
      {phieu.noThangTruoc > 0 && (
        <div>
          Nợ các tháng trước: <strong>{formatCurrencyVND(phieu.noThangTruoc)}</strong> (chưa tính
          vào phiếu này)
        </div>
      )}
      {coKhuyenHoc && (
        <div>
          {phieu.matKhuyenHoc
            ? 'Phiếu quá hạn chưa nộp đủ nên tháng này không được giảm khuyến học.'
            : 'Nộp sau hạn thì tháng này không được giảm khuyến học.'}
        </div>
      )}
    </div>
  );
};
