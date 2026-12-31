import { PageHeader } from '../../components/ui/PageHeader'
import { SessionSettings } from '../../features/auth/components/SessionSettings'
import { CalendarFeedSettings } from '../../features/calendar/components/CalendarFeedSettings'
import { NicknameSettings } from '../../features/roster/components/NicknameSettings'
import { PinColorSettings } from '../../features/roster/components/PinColorSettings'
import { PinMarkSettings } from '../../features/roster/components/PinMarkSettings'
import { SteamConnectionSettings } from '../../features/roster/components/SteamConnectionSettings'
import { MyRecordingsSettings } from '../../features/voice/components/MyRecordingsSettings'

export function SettingsPage() {
  return (
    <>
      <PageHeader title="Ustawienia" />
      <div className="flex w-full max-w-160 flex-col gap-4">
        <NicknameSettings />
        <PinColorSettings />
        <PinMarkSettings />
        <SteamConnectionSettings />
        <CalendarFeedSettings />
        <MyRecordingsSettings />
        <SessionSettings />
      </div>
    </>
  )
}
