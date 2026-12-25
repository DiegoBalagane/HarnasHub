import { act, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it } from 'vitest'
import { ListLimitNotice } from './ListLimitNotice'
import { useListLimitStore } from './useListLimitStore'

describe('ListLimitNotice', () => {
  beforeEach(() => useListLimitStore.getState().dismiss())

  it('shows the reported limit until dismissed', () => {
    render(
      <MemoryRouter>
        <ListLimitNotice />
      </MemoryRouter>,
    )
    expect(screen.queryByRole('status')).toBeNull()

    act(() => useListLimitStore.getState().report(500))
    expect(screen.getByRole('status').textContent).toContain('500')

    act(() => screen.getByRole('button', { name: 'Zamknij' }).click())
    expect(screen.queryByRole('status')).toBeNull()
  })
})
