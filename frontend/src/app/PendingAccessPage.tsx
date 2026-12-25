/** Screen shown to a signed-in Guest whose access level hasn't been granted by a Manager yet. */
export function PendingAccessPage() {
  return (
    <div className="flex flex-col items-center gap-6">
      <h1 className="text-center text-2xl font-bold">Poczekaj na przydzielenie roli</h1>
      <p className="max-w-sm text-center text-sm text-text-muted">
        Twoje konto zostało utworzone, ale manager drużyny musi jeszcze nadać Ci rolę — dopiero wtedy
        zobaczysz dane drużyny.
      </p>
    </div>
  )
}
