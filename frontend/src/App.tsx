import { BrowserRouter } from 'react-router-dom'
import { ConfirmHost } from './components/ConfirmHost'
import { ToastViewport } from './components/ui/ToastViewport'
import { AppRouter } from './app/AppRouter'
import { PwaUpdatePrompt } from './app/PwaUpdatePrompt'
import { QueryProvider } from './app/QueryProvider'
import { RealtimeSync } from './app/RealtimeSync'
import { SessionRefresh } from './app/SessionRefresh'

export function App() {
  return (
    <QueryProvider>
      <SessionRefresh />
      <RealtimeSync />
      <BrowserRouter>
        {/* Inside the router so a waiting update can be applied on the next navigation. */}
        <PwaUpdatePrompt />
        <AppRouter />
        <ConfirmHost />
        <ToastViewport />
      </BrowserRouter>
    </QueryProvider>
  )
}
