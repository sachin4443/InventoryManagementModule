import { BrowserRouter } from 'react-router-dom'
import { ToastContainer } from 'react-toastify'
import { AuthProvider } from './contexts/AuthContext'
import { ConfirmProvider } from './components/ui'
import AppRoutes from './routes/AppRoutes'

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <ConfirmProvider>
          <AppRoutes />
          {/* Global notification behaviour; per-type durations are set in utils/notify.ts */}
          <ToastContainer position="top-right" autoClose={3000} hideProgressBar={false} pauseOnHover closeButton closeOnClick={false} draggable newestOnTop limit={5} pauseOnFocusLoss={false} />
        </ConfirmProvider>
      </AuthProvider>
    </BrowserRouter>
  )
}
