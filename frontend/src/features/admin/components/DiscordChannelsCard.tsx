import { memo } from 'react'
import { Badge } from '../../../components/ui/Badge'
import { Card } from '../../../components/ui/Card'
import type { DiscordChannel, DiscordChannelsStatus } from '../../../services/adminApi'
import { DiscordTestButton } from './DiscordTestButton'
import { TechnicalDetails } from './TechnicalDetails'

interface ChannelInfo {
  key: keyof DiscordChannelsStatus
  title: string
  enables: string
  envVar: string
  channel: DiscordChannel
}

/** The four Discord notification channels, what each receives and the env var configuring its webhook. */
const discordChannelInfos: ChannelInfo[] = [
  {
    key: 'announcements',
    channel: 'Announcements',
    title: 'Ogłoszenia',
    enables: 'Nowe wydarzenia (poza meczami), zadania, zwykłe przypomnienia i wyniki meczów.',
    envVar: 'Discord__Webhooks__Announcements',
  },
  {
    key: 'matchSchedule',
    channel: 'MatchSchedule',
    title: 'Terminarz meczów',
    enables: 'Mecze w terminarzu (dodanie, zmiana, usunięcie) i przypomnienia o nich.',
    envVar: 'Discord__Webhooks__MatchSchedule',
  },
  {
    key: 'demoReview',
    channel: 'DemoReview',
    title: 'Analiza demek',
    enables: 'Podsumowanie po przeanalizowaniu demki dołączonej do wyniku meczu.',
    envVar: 'Discord__Webhooks__DemoReview',
  },
  {
    key: 'opponentScouting',
    channel: 'OpponentScouting',
    title: 'Scouting rywali',
    enables: 'Odprawa przed meczem i podsumowanie tendencji po analizie demek rywala.',
    envVar: 'Discord__Webhooks__OpponentScouting',
  },
]

interface DiscordChannelsCardProps {
  channels: DiscordChannelsStatus
}

/** "Discord" card: status of each of the four channels (own webhook or the Discord__WebhookUrl fallback). */
export const DiscordChannelsCard = memo(function DiscordChannelsCard({ channels }: DiscordChannelsCardProps) {
  return (
    <li className="md:col-span-2">
      <Card className="flex flex-col gap-2">
        <h2 className="text-sm font-medium text-text">Discord</h2>
        <p className="text-xs text-text-muted">Każdy typ powiadomień trafia na własny kanał.</p>
        <ul className="grid gap-2 md:grid-cols-2">
          {discordChannelInfos.map((info) => {
            const configured = channels[info.key]
            return (
              <li key={info.key} className="flex flex-col gap-1 rounded-lg bg-surface-raised p-3">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <h3 className="text-sm text-text">{info.title}</h3>
                  <Badge tone={configured ? 'success' : 'danger'}>
                    {configured ? 'Włączone' : 'Nieskonfigurowane'}
                  </Badge>
                </div>
                <p className="text-xs text-text-muted">{info.enables}</p>
                {!configured && <p className="text-xs text-text">Poproś osobę od serwera.</p>}
                {configured && <DiscordTestButton channel={info.channel} title={info.title} />}
                <TechnicalDetails>{info.envVar} (wspólny zapas: Discord__WebhookUrl)</TechnicalDetails>
              </li>
            )
          })}
        </ul>
      </Card>
    </li>
  )
})
