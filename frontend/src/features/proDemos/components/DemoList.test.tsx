import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it } from 'vitest'
import { PRO_DEMO_PAGE_SIZE } from '../../../constants'
import type { TrainingDemo } from '../../../services/modelApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { DemoList } from './DemoList'

const demo = (index: number, fileName: string | null = `match-${index}.dem`): TrainingDemo => ({
  id: `d${index}`,
  mapName: 'Mirage',
  rawMapName: 'de_mirage',
  roundsCount: 22,
  playedAtUtc: '2026-05-01T12:00:00Z',
  source: 'HLTV',
  createdAtUtc: '2026-05-02T12:00:00Z',
  hasBenchmarks: true,
  fileName,
})

const many = Array.from({ length: PRO_DEMO_PAGE_SIZE + 1 }, (_, index) => demo(index))

/** Lets a test drop the last demo while the list stays mounted. */
function Shrinking() {
  const [demos, setDemos] = useState(many)
  return (
    <>
      <button onClick={() => setDemos(many.slice(0, -1))}>shrink</button>
      <DemoList demos={demos} />
    </>
  )
}

describe('DemoList', () => {
  it('shows one page at a time', async () => {
    renderWithProviders(<DemoList demos={many} />)

    expect(screen.getAllByRole('listitem')).toHaveLength(PRO_DEMO_PAGE_SIZE)
    expect(screen.getByRole('button', { name: 'Poprzednia' })).toBeDisabled()

    await userEvent.click(screen.getByRole('button', { name: 'Następna' }))

    expect(screen.getAllByRole('listitem')).toHaveLength(1)
    expect(screen.getByText(`match-${PRO_DEMO_PAGE_SIZE}.dem`)).toBeInTheDocument()
    expect(screen.getByText('Strona 2 z 2')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Następna' })).toBeDisabled()
  })

  it('goes back to the last page when its only demo disappears', async () => {
    renderWithProviders(<Shrinking />)
    await userEvent.click(screen.getByRole('button', { name: 'Następna' }))

    await userEvent.click(screen.getByRole('button', { name: 'shrink' }))

    expect(screen.getAllByRole('listitem')).toHaveLength(PRO_DEMO_PAGE_SIZE)
    expect(screen.queryByRole('navigation')).not.toBeInTheDocument()
  })

  it('keeps an older demo without a file name as it was', () => {
    renderWithProviders(<DemoList demos={[demo(1, null)]} />)

    expect(screen.getByRole('listitem')).not.toHaveTextContent('.dem')
    expect(screen.getByRole('listitem')).toHaveTextContent('Mirage')
  })
})
