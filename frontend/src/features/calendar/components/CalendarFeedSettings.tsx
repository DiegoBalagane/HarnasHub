import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { Input } from '../../../components/ui/Input'
import { API_SETTINGS } from '../../../constants'
import { calendarApi } from '../../../services/calendarApi'
import { calendarFeedUrl } from '../calendarFeedUrl'

/** Settings card: the private link that shows the team calendar in the phone's calendar app. */
export function CalendarFeedSettings() {
  const [url, setUrl] = useState<string | null>(null)
  const [isCopied, setIsCopied] = useState(false)
  const [hasCopyFailed, setHasCopyFailed] = useState(false)
  const load = useMutation({
    mutationFn: calendarApi.getFeedToken,
    onSuccess: (feed) => setUrl(calendarFeedUrl(API_SETTINGS.baseUrl || window.location.origin, feed)),
  })

  const revoke = useMutation({
    mutationFn: calendarApi.revokeFeedToken,
    onSuccess: (feed) => {
      setUrl(calendarFeedUrl(API_SETTINGS.baseUrl || window.location.origin, feed))
      setIsCopied(false)
    },
  })

  async function copy(link: string) {
    try {
      await navigator.clipboard.writeText(link)
      setIsCopied(true)
      setHasCopyFailed(false)
    } catch {
      setHasCopyFailed(true)
    }
  }

  return (
    <Card className="flex flex-col gap-2">
      <h2 className="font-semibold">Kalendarz w telefonie</h2>
      <p className="text-sm text-text-muted">
        Subskrybuj terminy drużyny w swoim kalendarzu. Każdy, kto ma ten link, zobaczy tytuły i godziny
        wydarzeń. Jeśli link wycieknie, zastąp go nowym — stary przestanie działać.
      </p>
      {url === null ? (
        <Button
          variant="secondary"
          className="self-start"
          isLoading={load.isPending}
          onClick={() => load.mutate()}
        >
          Pokaż mój link
        </Button>
      ) : (
        <>
          <Input
            readOnly
            aria-label="Link do kalendarza"
            value={url}
            onFocus={(event) => event.target.select()}
          />
          <div className="flex flex-wrap items-center gap-2">
            <Button variant="secondary" onClick={() => copy(url)}>
              {isCopied ? 'Skopiowano' : 'Kopiuj link'}
            </Button>
            <a
              href={url.replace(/^https?:/, 'webcal:')}
              className="inline-flex min-h-11 items-center text-sm underline"
            >
              Otwórz w kalendarzu
            </a>
            <Button variant="ghost" isLoading={revoke.isPending} onClick={() => revoke.mutate()}>
              Unieważnij i utwórz nowy
            </Button>
          </div>
        </>
      )}
      {hasCopyFailed && (
        <p role="alert" className="text-sm text-danger-400">
          Nie udało się skopiować. Zaznacz link i skopiuj go ręcznie.
        </p>
      )}
      {revoke.isError && (
        <p role="alert" className="text-sm text-danger-400">
          Nie udało się zmienić linku.
        </p>
      )}
      {load.isError && (
        <p role="alert" className="text-sm text-danger-400">
          Nie udało się pobrać linku.
        </p>
      )}
    </Card>
  )
}
