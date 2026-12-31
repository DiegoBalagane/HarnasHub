import { Badge } from '../../../components/ui/Badge'
import { Card } from '../../../components/ui/Card'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import type { AdminStatus } from '../../../services/adminApi'
import { useAdminStatus } from '../hooks/useAdminStatus'
import { DiscordChannelsCard } from './DiscordChannelsCard'
import { TechnicalDetails } from './TechnicalDetails'
import { VoiceRecordingCard } from './VoiceRecordingCard'

interface IntegrationCard {
  key: Exclude<keyof AdminStatus, 'discordChannels' | 'storageOwnership' | 'voiceRecording'>
  title: string
  enables: string
  setup: string
}

/** Static description of each integration; `setup` names the env var / user-secrets key from docs/DEPLOYMENT.md. */
const cards: IntegrationCard[] = [
  {
    key: 'faceitApiKeyConfigured',
    title: 'FACEIT Data API',
    enables: 'Raport rywala pobiera dane z FACEIT (profile, historia, statystyki map).',
    setup: 'Ustaw Faceit__ApiKey (user-secrets: Faceit:ApiKey).',
  },
  {
    key: 'faceitDownloadsTokenConfigured',
    title: 'FACEIT Downloads token',
    enables: 'Przycisk „Pobierz automatycznie” demek rywala w raporcie (wymaga też klucza Data API i S3).',
    setup: 'Ustaw Faceit__DownloadsApiToken (user-secrets: Faceit:DownloadsApiToken).',
  },
  {
    key: 's3Configured',
    title: 'Storage S3',
    enables: 'Wgrywanie dużych plików: demek i teł tablic taktycznych.',
    setup: 'Ustaw S3__Endpoint, S3__AccessKey, S3__SecretKey i S3__BucketName.',
  },
  {
    key: 'steamOpenIdConfigured',
    title: 'Połącz ze Steam',
    enables: 'Zawodnicy łączą konto Steam w ustawieniach, bez wpisywania numerów.',
    setup: 'Ustaw SteamOpenId__ReturnUrl na https://<adres-aplikacji>/api/steam/link/callback.',
  },
  {
    key: 'frontendBaseUrlConfigured',
    title: 'Adres aplikacji (Frontend:BaseUrl)',
    enables: 'Linki do aplikacji w wiadomościach, m.in. link do raportu w odprawie.',
    setup: 'Ustaw Frontend__BaseUrl na publiczny adres aplikacji (user-secrets: Frontend:BaseUrl).',
  },
]

/** "Integracje" tab: read-only cards showing which optional integrations are switched on (flags only, never secrets). */
export function IntegrationsTab() {
  const { data: status, isLoading, isError } = useAdminStatus()

  if (isLoading) {
    return <SectionLoading label="Ładowanie statusu…" />
  }

  if (isError || !status) {
    return <SectionError message="Nie udało się pobrać statusu integracji." />
  }

  return (
    <ul className="grid gap-3 md:grid-cols-2">
      {cards.map((card) => {
        const configured = status[card.key]
        return (
          <li key={card.key}>
            <Card className="flex h-full flex-col gap-1">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <h2 className="text-sm font-medium text-text">{card.title}</h2>
                <Badge tone={configured ? 'success' : 'danger'}>
                  {configured ? 'Włączone' : 'Nieskonfigurowane'}
                </Badge>
              </div>
              <p className="text-xs text-text-muted">{card.enables}</p>
              {!configured && (
                <>
                  <p className="text-xs text-text">Poproś osobę od serwera.</p>
                  <TechnicalDetails>{card.setup}</TechnicalDetails>
                </>
              )}
            </Card>
          </li>
        )
      })}
      <DiscordChannelsCard channels={status.discordChannels} />
      {status.voiceRecording && <VoiceRecordingCard voice={status.voiceRecording} />}
    </ul>
  )
}
