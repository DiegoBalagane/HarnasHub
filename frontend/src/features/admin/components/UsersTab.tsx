import { useMemo, useState } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Badge } from '../../../components/ui/Badge'
import { Card, ListRow } from '../../../components/ui/Card'
import { Input } from '../../../components/ui/Input'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'
import { Sheet } from '../../../components/ui/Sheet'
import type { TeamMember } from '../../../services/rosterApi'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useDeleteMember, useRoster } from '../../roster/hooks/useRoster'
import { accessLevelLabels, isCoachLabel, rosterSlotLabels } from '../../roster/labels'
import { PendingAccounts } from './PendingAccounts'
import { UserDetails } from './UserDetails'

const nameOf = (member: TeamMember) => member.inGameNickname ?? member.displayName

/** "Użytkownicy" tab: pending accounts on top, then a searchable list; a person's settings open in a side sheet. */
export function UsersTab() {
  const { data: roster, isLoading, isError } = useRoster()
  const userId = useAuthStore((state) => state.userId)
  const deleteMember = useDeleteMember()
  const [search, setSearch] = useState('')
  const [openId, setOpenId] = useState<string | null>(null)
  const [deleting, setDeleting] = useState<TeamMember | null>(null)

  const filtered = useMemo(() => {
    const needle = search.trim().toLowerCase()
    return (roster ?? []).filter(
      (member) =>
        needle === '' ||
        member.displayName.toLowerCase().includes(needle) ||
        (member.inGameNickname ?? '').toLowerCase().includes(needle),
    )
  }, [roster, search])
  const opened = roster?.find((member) => member.id === openId)

  if (isLoading) {
    return <SectionLoading label="Ładowanie użytkowników…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać listy użytkowników." />
  }

  return (
    <div className="flex max-w-3xl flex-col gap-4">
      <PendingAccounts />

      <Input
        type="search"
        value={search}
        onChange={(event) => setSearch(event.target.value)}
        placeholder="Szukaj po nicku lub nazwie z Discorda"
        aria-label="Szukaj użytkownika"
      />

      <Card>
        <ul className="flex flex-col">
          {filtered.map((member) => (
            <li key={member.id}>
              <ListRow
                title={nameOf(member)}
                description={[
                  accessLevelLabels[member.role],
                  member.rosterSlot ? rosterSlotLabels[member.rosterSlot] : 'poza składem',
                  member.isCoach ? isCoachLabel : null,
                ]
                  .filter(Boolean)
                  .join(' · ')}
                leading={
                  member.avatarUrl ? (
                    <img src={member.avatarUrl} alt="" className="h-8 w-8 shrink-0 rounded-full" />
                  ) : undefined
                }
                trailing={member.steamId64 ? undefined : <Badge tone="warning">bez Steam</Badge>}
                onClick={() => setOpenId(member.id)}
              />
            </li>
          ))}
        </ul>
        {filtered.length === 0 && <p className="text-sm text-text-subtle">Brak wyników.</p>}
      </Card>

      {opened && (
        <Sheet title={nameOf(opened)} onClose={() => setOpenId(null)}>
          {deleteMember.isError && <p className="text-sm text-danger-400">{deleteMember.error.message}</p>}
          <UserDetails key={opened.id} member={opened} isSelf={opened.id === userId} onDelete={setDeleting} />
        </Sheet>
      )}

      {deleting && (
        <ConfirmDialog
          title="Usunąć konto?"
          message={
            <>
              Na pewno usunąć <span className="font-medium">{nameOf(deleting)}</span>? Wyniki, granaty i
              taktyki które dodał zostają — konto i jego dane osobiste znikają bezpowrotnie.
            </>
          }
          confirmLabel="Tak, usuń"
          isConfirming={deleteMember.isPending}
          onConfirm={() =>
            deleteMember.mutate(deleting.id, {
              onSuccess: () => {
                setDeleting(null)
                setOpenId(null)
              },
            })
          }
          onCancel={() => setDeleting(null)}
        />
      )}
    </div>
  )
}
