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
          <ToastContainer position="top-right" autoClose={3500} newestOnTop pauseOnFocusLoss={false} />
        </ConfirmProvider>
      </AuthProvider>
    </BrowserRouter>
  )
}
