import { useMutation } from '@tanstack/react-query'
import { Button } from '../../../components/ui/Button'
import { adminApi, type DiscordChannel } from '../../../services/adminApi'
import { ApiError } from '../../../services/apiClient'

/** "Wyślij test" for one configured channel, with the outcome next to the button. */
export function DiscordTestButton({ channel, title }: { channel: DiscordChannel; title: string }) {
  const test = useMutation({ mutationFn: () => adminApi.sendDiscordTest(channel) })

  return (
    <div className="flex flex-wrap items-center gap-2">
      <Button
        variant="secondary"
        size="sm"
        aria-label={`Wyślij test: ${title}`}
        isLoading={test.isPending}
        onClick={() => test.mutate()}
      >
        Wyślij test
      </Button>
      {test.isSuccess && (
        <span role="status" className="text-xs text-success-400">
          Wysłano. Sprawdź kanał.
        </span>
      )}
      {test.isError && (
        <span role="alert" className="text-xs text-danger-400">
          {test.error instanceof ApiError ? test.error.message : 'Nie udało się wysłać testu.'}
        </span>
      )}
    </div>
  )
}
