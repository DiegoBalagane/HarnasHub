import { describe, expect, it } from 'vitest'
import type { VetoPlan } from '../../services/opponentReportApi'
import { finding, report } from './opponentDemo.fixtures'
import { buildPlanNotes, PLAN_NOTES_MARKER, reportToNotes } from './planNotes'

const vetoPlans = [
  { format: 'Bo1', steps: [{ order: 1, actor: 'Us', action: 'Ban', mapName: 'Nuke', reason: 'słaba' }] },
] as unknown as VetoPlan[]

describe('planNotes', () => {
  it('writes at most five demo findings and no veto without FACEIT data', () => {
    const findings = ['a', 'b', 'c', 'd', 'e', 'f'].map((key) => finding(key))

    const notes = reportToNotes(report({ vetoPlans }), 'Bo1', findings)

    expect(notes).toContain('Z demek:')
    expect(notes).toContain('Mirage: Atakują A (e) (18 z 24 rund T · 2 demki · pewność średnia)')
    expect(notes).not.toContain('(f)')
    expect(notes).not.toContain('Rekomendowane veto')
    expect(notes).not.toContain('TL;DR')
  })

  it('adds the recommended veto when FACEIT has data and replaces the previous section', () => {
    const notes = buildPlanNotes(
      `Moje notatki\n\n${PLAN_NOTES_MARKER}\nstare`,
      report({ vetoPlans, theirTeamGames: 4 }),
      'Bo1',
    )

    expect(notes.startsWith(`Moje notatki\n\n${PLAN_NOTES_MARKER}`)).toBe(true)
    expect(notes).toContain('Rekomendowane veto (BO1):')
    expect(notes).not.toContain('stare')
  })
})
