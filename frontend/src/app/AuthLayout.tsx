import { Outlet } from 'react-router-dom'

/** Chrome of the sign-in pages: a centred card. It never depends on the session, so signing in does not remount the page. */
export function AuthLayout() {
  return (
    <main className="flex min-h-dvh items-center justify-center p-4">
      <div className="w-full max-w-[25rem] rounded-xl bg-surface-card px-5 py-10">
        <p className="mb-6 text-center text-3xl font-bold tracking-tight">
          Harnas<span className="text-brand">Hub</span>
        </p>
        <Outlet />
      </div>
    </main>
  )
}
