import type { AccessLevel, TeamMember } from '../../../services/rosterApi'
import { Button } from '../../../components/ui/Button'
import { confirmAction } from '../../../components/confirmAction'
import { useRoster, useUpdateRole } from '../../roster/hooks/useRoster'
import { accessLevelLabels } from '../../roster/labels'

/** "Oczekujące konta": Guests awaiting access; Player is granted in one click, Manager after a confirmation. */
export function PendingAccounts() {
  const { data: roster } = useRoster()
  const pending = (roster ?? []).filter((member) => member.role === 'Guest')

  if (pending.length === 0) {
    return null
  }

  return (
    <section className="flex flex-col gap-2 rounded-xl border border-primary-500/40 bg-primary-500/5 p-4">
      <h2 className="text-sm font-medium text-text">Oczekujące konta ({pending.length})</h2>
      <ul className="flex flex-col gap-2">
        {pending.map((member) => (
          <PendingAccountRow key={member.id} member={member} />
        ))}
      </ul>
    </section>
  )
}

const grantableLevels: AccessLevel[] = ['Player', 'Manager']

function PendingAccountRow({ member }: { member: TeamMember }) {
  const updateRole = useUpdateRole()

  async function grant(level: AccessLevel) {
    // A Manager can change everyone's access, so a slip of the finger must not hand that out.
    const confirmed =
      level !== 'Manager' ||
      (await confirmAction({
        title: 'Nadać rolę Manager?',
        message: `${member.displayName} dostanie pełny dostęp, także do ról i ustawień drużyny.`,
        confirmLabel: 'Nadaj',
      }))
    if (confirmed) updateRole.mutate({ userId: member.id, role: level })
  }

  return (
    <li className="flex flex-wrap items-center gap-3">
      {member.avatarUrl && <img src={member.avatarUrl} alt="" className="h-6 w-6 rounded-full" />}
      <span className="min-w-0 basis-full text-sm break-words sm:basis-0 sm:grow">{member.displayName}</span>
      {grantableLevels.map((level) => (
        <Button
          key={level}
          variant={level === 'Player' ? 'primary' : 'secondary'}
          disabled={updateRole.isPending}
          onClick={() => void grant(level)}
        >
          Nadaj: {accessLevelLabels[level]}
        </Button>
      ))}
      {updateRole.isError && (
        <span className="w-full text-xs text-danger-400">{updateRole.error.message}</span>
      )}
    </li>
  )
}
