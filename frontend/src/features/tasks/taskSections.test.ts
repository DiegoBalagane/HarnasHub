import { describe, expect, it } from 'vitest'
import type { TeamTask } from '../../services/tasksApi'
import { dueLabel, groupTasks } from './taskSections'

const today = '2026-10-07'

function task(id: string, status: TeamTask['status'], due: string | null): TeamTask {
  return {
    id,
    title: id,
    description: null,
    status,
    dueAtUtc: due === null ? null : `${due}T00:00:00Z`,
    createdAtUtc: '2026-10-01T00:00:00Z',
    trainingMaterialId: null,
    trainingMaterialTitle: null,
    trainingMaterialUrl: null,
  }
}

describe('task sections', () => {
  it('splits tasks into late, open, waiting and done, soonest first', () => {
    const sections = groupTasks(
      [
        task('undated', 'Todo', null),
        task('done', 'Done', '2026-10-01'),
        task('late', 'NeedsRework', '2026-10-06'),
        task('today', 'Todo', today),
        task('waiting', 'PendingReview', '2026-10-01'),
      ],
      today,
    )

    expect(sections.map((s) => [s.id, s.tasks.map((t) => t.id)])).toEqual([
      ['overdue', ['late']],
      ['todo', ['today', 'undated']],
      ['review', ['waiting']],
      ['done', ['done']],
    ])
  })

  it('names today and tomorrow', () => {
    expect(dueLabel(`${today}T00:00:00Z`, today)).toBe('dziś')
    expect(dueLabel('2026-10-08T00:00:00Z', today)).toBe('jutro')
  })
})
