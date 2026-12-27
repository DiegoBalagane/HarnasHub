import { Button } from '../../../components/ui/Button'
import type { NadeSkillLevel } from '../../../services/nadeSkillsApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { useNadeSkills, useSetNadeSkill } from '../hooks/useNadeSkills'

const levels: { level: NadeSkillLevel; label: string }[] = [
  { level: 'Known', label: 'Umiem' },
  { level: 'Practising', label: 'Ćwiczę' },
]

/** "Umiem / Ćwiczę" of one grenade; Coach/Manager also see who else said so. */
export function NadeSkillBar({ nadeId }: { nadeId: string }) {
  const userId = useAuthStore((state) => state.userId)
  const canSeeTeam = useIsCoachOrManager()
  const { data: skills } = useNadeSkills()
  const setSkill = useSetNadeSkill(nadeId)

  if (!skills) return null

  const ofNade = skills.filter((skill) => skill.nadeEntryId === nadeId)
  const mine = ofNade.find((skill) => skill.userId === userId)?.level ?? null

  return (
    <div className="mt-3 flex flex-col gap-1">
      <div className="flex gap-2">
        {levels.map(({ level, label }) => (
          <Button
            key={level}
            size="sm"
            variant={mine === level ? 'primary' : 'secondary'}
            aria-pressed={mine === level}
            disabled={setSkill.isPending}
            onClick={() => setSkill.mutate(mine === level ? null : level)}
          >
            {label}
          </Button>
        ))}
      </div>
      {canSeeTeam &&
        levels.map(({ level, label }) => {
          const names = ofNade.filter((skill) => skill.level === level).map((skill) => skill.name)
          return (
            names.length > 0 && (
              <p key={level} className="text-xs text-text-muted">
                {label}: {names.join(', ')}
              </p>
            )
          )
        })}
      {setSkill.isError && <p className="text-xs text-danger-400">Nie udało się zapisać.</p>}
    </div>
  )
}
