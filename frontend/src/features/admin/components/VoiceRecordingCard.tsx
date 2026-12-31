import { Badge } from '../../../components/ui/Badge'
import { Card } from '../../../components/ui/Card'
import type { LastVoiceRecording, VoiceRecordingStatus } from '../../../services/adminApi'
import { TechnicalDetails } from './TechnicalDetails'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium', timeStyle: 'short' })
const percentFormatter = new Intl.NumberFormat('pl-PL', { style: 'percent', maximumFractionDigits: 1 })
const setup =
  'Ustaw VoiceRecording__BotToken, DiscordOAuth__RequiredGuildId i S3__* na serwerze. Opis krok po kroku: docs/DEPLOYMENT.md.'

/** Judges a recording in one sentence. */
function assess(recording: LastVoiceRecording): string {
  switch (recording.status) {
    case 'Recording':
      return 'Trwa nagrywanie.'
    case 'Finalizing':
      return 'Składam nagranie…'
    case 'Failed':
      return 'Nie udało się zapisać całego nagrania.'
    case 'Ready':
      if (recording.hasQualityIssues) return 'Są braki w dźwięku.'
      return recording.people === 0 ? 'Bot nikogo nie usłyszał.' : 'Dźwięk w porządku.'
  }
}

/** When the newest recording was made and how it went. */
function LastRecording({ recording }: { recording: LastVoiceRecording }) {
  const lost = recording.packets > 0 ? recording.lostPackets / recording.packets : 0

  return (
    <div className="flex flex-col gap-1 rounded-lg bg-surface-raised p-3 text-xs">
      <h3 className="text-sm text-text">
        Ostatnie nagranie: {dateFormatter.format(new Date(recording.startedAtUtc))}
      </h3>
      <p className="text-text">{assess(recording)}</p>
      {recording.endReason === 'Error' && (
        <p className="text-text">Nagranie przerwało się przez błąd, nie przez /stopharnas.</p>
      )}
      {recording.endReason === 'Kicked' && (
        <p className="text-text">Ktoś usunął lub przeniósł bota z kanału.</p>
      )}
      <p className="text-text-muted">
        Nagrane osoby: {recording.people}. Zgubiony dźwięk: {percentFormatter.format(lost)}.
      </p>
    </div>
  )
}

/** "Nagrywanie rozmów" card: whether the Discord bot can record, why not, and how the last recording went. */
export function VoiceRecordingCard({ voice }: { voice: VoiceRecordingStatus }) {
  const isReady = voice.isConfigured && voice.isConnected && !voice.problem

  return (
    <li className="md:col-span-2">
      <Card className="flex flex-col gap-2">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="text-sm font-medium text-text">Nagrywanie rozmów na Discordzie</h2>
          <Badge tone={isReady ? 'success' : voice.isConfigured ? 'warning' : 'danger'}>
            {isReady ? 'Włączone' : voice.isConfigured ? 'Nie działa' : 'Nieskonfigurowane'}
          </Badge>
        </div>
        <p className="text-xs text-text-muted">
          Bot nagrywa kanał głosowy po wpisaniu /startharnas i kończy po /stopharnas.
        </p>
        {voice.isConfigured && voice.problem && <p className="text-xs text-text">{voice.problem}</p>}
        {voice.lastRecording && <LastRecording recording={voice.lastRecording} />}
        {!voice.isConfigured && (
          <>
            <p className="text-xs text-text">Poproś osobę od serwera.</p>
            <TechnicalDetails>
              {voice.problem} {setup}
            </TechnicalDetails>
          </>
        )}
      </Card>
    </li>
  )
}
