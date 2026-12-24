import React, { Suspense, lazy } from 'react';
import { Button, Result, Spin } from 'antd';
import { BrowserRouter, Navigate, Route, Routes, useNavigate } from 'react-router';
import { AppLayout } from './components/AppLayout';
import { NAV_ITEMS, getDefaultPathForRoles, type NavItemConfig } from './config/navigation';
import { AuthProvider } from './context/AuthContext';
import { useAuth } from './context/useAuth';

// Tải trang theo từng tuyến đường bằng React.lazy để giảm dung lượng gói JavaScript ban đầu
const LoginPage = lazy(() => import('./pages/LoginPage').then((m) => ({ default: m.LoginPage })));
const DoiMatKhauPage = lazy(() =>
  import('./pages/DoiMatKhauPage').then((m) => ({ default: m.DoiMatKhauPage })),
);
const TaiKhoanPage = lazy(() =>
  import('./pages/TaiKhoanPage').then((m) => ({ default: m.TaiKhoanPage })),
);
const HoSoHocSinhPage = lazy(() =>
  import('./pages/HoSoHocSinhPage').then((m) => ({ default: m.HoSoHocSinhPage })),
);
const PhanLopPage = lazy(() =>
  import('./pages/PhanLopPage').then((m) => ({ default: m.PhanLopPage })),
);
const LopHocPage = lazy(() =>
  import('./pages/LopHocPage').then((m) => ({ default: m.LopHocPage })),
);
const DiemDanhKetQuaPage = lazy(() =>
  import('./pages/DiemDanhKetQuaPage').then((m) => ({ default: m.DiemDanhKetQuaPage })),
);
const DiemKhaoSatPage = lazy(() =>
  import('./pages/DiemKhaoSatPage').then((m) => ({ default: m.DiemKhaoSatPage })),
);
const SoHocTapThangPage = lazy(() =>
  import('./pages/SoHocTapThangPage').then((m) => ({ default: m.SoHocTapThangPage })),
);
const PhieuHocPhiPage = lazy(() =>
  import('./pages/PhieuHocPhiPage').then((m) => ({ default: m.PhieuHocPhiPage })),
);
const ThuHocPhiPage = lazy(() =>
  import('./pages/ThuHocPhiPage').then((m) => ({ default: m.ThuHocPhiPage })),
);
const ChamCongPage = lazy(() =>
  import('./pages/ChamCongPage').then((m) => ({ default: m.ChamCongPage })),
);
const BangLuongPage = lazy(() =>
  import('./pages/BangLuongPage').then((m) => ({ default: m.BangLuongPage })),
);
const CongCuaToiPage = lazy(() =>
  import('./pages/CongCuaToiPage').then((m) => ({ default: m.CongCuaToiPage })),
);
const RaSoatDuLieuPage = lazy(() =>
  import('./pages/RaSoatDuLieuPage').then((m) => ({ default: m.RaSoatDuLieuPage })),
);
const BaoCaoHocTapPage = lazy(() =>
  import('./pages/BaoCaoHocTapPage').then((m) => ({ default: m.BaoCaoHocTapPage })),
);
const TroLyAiPage = lazy(() =>
  import('./pages/TroLyAiPage').then((m) => ({ default: m.TroLyAiPage })),
);
const UnauthorizedPage = lazy(() =>
  import('./pages/UnauthorizedPage').then((m) => ({ default: m.UnauthorizedPage })),
);

const PageLoadingFallback: React.FC = () => (
  <div style={{ padding: 48, textAlign: 'center' }}>
    <Spin size="large" />
  </div>
);

/** Trang ứng với từng mục trên menu */
const PAGES: Record<string, React.ComponentType> = {
  'tai-khoan': TaiKhoanPage,
  'ho-so-hoc-sinh': HoSoHocSinhPage,
  'phan-lop': PhanLopPage,
  'lop-hoc': LopHocPage,
  'diem-danh-ket-qua': DiemDanhKetQuaPage,
  'diem-khao-sat': DiemKhaoSatPage,
  'so-hoc-tap-thang': SoHocTapThangPage,
  'phieu-hoc-phi': PhieuHocPhiPage,
  'thu-hoc-phi': ThuHocPhiPage,
  'cham-cong': ChamCongPage,
  'bang-luong': BangLuongPage,
  'cong-cua-toi': CongCuaToiPage,
  'ra-soat-du-lieu': RaSoatDuLieuPage,
  'bao-cao-hoc-tap': BaoCaoHocTapPage,
  'tro-ly-ai': TroLyAiPage,
};

/** Bảo vệ tuyến đường theo hợp các vai trò ở cơ sở đang chọn */
const RoleProtectedRoute: React.FC<{ item: NavItemConfig }> = ({ item }) => {
  const { session } = useAuth();
  if (!session) {
    return <Navigate to="/dang-nhap" replace />;
  }
  if (session.mustChangePassword) {
    return <Navigate to="/doi-mat-khau" replace />;
  }

  const hasAccess = item.allowedRoles.some((r) => session.roles.includes(r));
  if (!hasAccess) {
    return <UnauthorizedPage />;
  }

  const Page = PAGES[item.key];
  return <Page />;
};

const RoleDefaultRedirect: React.FC = () => {
  const { session } = useAuth();
  if (!session) {
    return <Navigate to="/dang-nhap" replace />;
  }
  if (session.mustChangePassword) {
    return <Navigate to="/doi-mat-khau" replace />;
  }
  return <Navigate to={getDefaultPathForRoles(session.roles)} replace />;
};

const NotFoundPage: React.FC = () => {
  const navigate = useNavigate();
  const { session } = useAuth();
  const fallback = session ? getDefaultPathForRoles(session.roles) : '/dang-nhap';

  return (
    <Result
      status="404"
      title="Không tìm thấy trang"
      subTitle="Đường dẫn bạn truy cập không tồn tại trong hệ thống."
      extra={
        <Button type="primary" onClick={() => navigate(fallback)}>
          Về trang chính
        </Button>
      }
    />
  );
};

const AppRoutes: React.FC = () => {
  const { session, initializing, startupError, retryStartup } = useAuth();

  if (initializing) {
    return <PageLoadingFallback />;
  }

  if (startupError) {
    return (
      <Result
        status="warning"
        title={startupError}
        subTitle="Bạn vẫn đang đăng nhập. Kiểm tra kết nối rồi bấm Thử lại."
        extra={
          <Button type="primary" onClick={retryStartup}>
            Thử lại
          </Button>
        }
      />
    );
  }

  return (
    <Suspense fallback={<PageLoadingFallback />}>
      <Routes>
        <Route path="/dang-nhap" element={<LoginPage />} />
        <Route
          path="/doi-mat-khau"
          element={session ? <DoiMatKhauPage /> : <Navigate to="/dang-nhap" replace />}
        />
        <Route
          element={
            !session ? (
              <Navigate to="/dang-nhap" replace />
            ) : session.mustChangePassword ? (
              <Navigate to="/doi-mat-khau" replace />
            ) : (
              <AppLayout />
            )
          }
        >
          <Route index element={<RoleDefaultRedirect />} />
          {NAV_ITEMS.map((item) => (
            <Route key={item.key} path={item.path} element={<RoleProtectedRoute item={item} />} />
          ))}
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </Suspense>
  );
};

export function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <AppRoutes />
      </BrowserRouter>
    </AuthProvider>
  );
}

export default App;
