import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../test/renderWithProviders'
import { stubRoutes, writes } from '../../test/stubRoutes'
import { calendarFeedUrl } from './calendarFeedUrl'
import { CalendarFeedSettings } from './components/CalendarFeedSettings'
import { RepeatFields } from './components/RepeatFields'
import { noRepeat, repeatPayload } from './repeat'

describe('repeatPayload', () => {
  it('sends nothing without days and names the chosen ones', () => {
    expect(repeatPayload(noRepeat)).toEqual({})
    expect(repeatPayload({ days: [1, 0], weeks: 4 })).toEqual({
      repeatOn: ['Monday', 'Sunday'],
      repeatWeeks: 4,
    })
  })
})

describe('RepeatFields', () => {
  function Harness() {
    const [value, setValue] = useState(noRepeat)
    return (
      <>
        <RepeatFields value={value} onChange={setValue} startDay={3} />
        <output>{JSON.stringify(value)}</output>
      </>
    )
  }

  it('starts with the day of the event and toggles further days', async () => {
    renderWithProviders(<Harness />)

    await userEvent.click(screen.getByRole('checkbox', { name: 'Powtarzaj co tydzień' }))
    await userEvent.click(screen.getByRole('button', { name: 'Pt' }))

    expect(screen.getByRole('status')).toHaveTextContent('"days":[3,5]')
    expect(screen.getByRole('button', { name: 'Śr' })).toHaveAttribute('aria-pressed', 'true')
  })
})

describe('CalendarFeedSettings', () => {
  it('builds the link with the account and the token', () => {
    expect(calendarFeedUrl('https://hub.test', { userId: 'u1', token: 'abc' })).toMatch(
      /^https:\/\/hub\.test\/.*\?user=u1&token=abc$/,
    )
  })

  it('shows the link on request and replaces it', async () => {
    const fetchMock = stubRoutes({ 'feed-token': { userId: 'u1', token: 'old' } })
    renderWithProviders(<CalendarFeedSettings />)

    await userEvent.click(screen.getByRole('button', { name: 'Pokaż mój link' }))
    const input = await screen.findByRole<HTMLInputElement>('textbox', { name: 'Link do kalendarza' })
    expect(input.value).toContain('token=old')
    expect(screen.getByRole('link', { name: 'Otwórz w kalendarzu' })).toHaveAttribute(
      'href',
      expect.stringMatching(/^webcal:/),
    )

    await userEvent.click(screen.getByRole('button', { name: 'Unieważnij i utwórz nowy' }))

    await waitFor(() => expect(writes(fetchMock)).toHaveLength(1))
    expect(writes(fetchMock)[0]).toMatchObject({ method: 'POST', url: expect.stringContaining('feed-token') })
  })
})

describe('CalendarFeedSettings copying', () => {
  it('says so when the browser refuses the clipboard', async () => {
    stubRoutes({ 'feed-token': { userId: 'u1', token: 'old' } })
    const user = userEvent.setup()
    vi.spyOn(navigator.clipboard, 'writeText').mockRejectedValue(new Error('denied'))
    renderWithProviders(<CalendarFeedSettings />)

    await user.click(screen.getByRole('button', { name: 'Pokaż mój link' }))
    await user.click(await screen.findByRole('button', { name: 'Kopiuj link' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się skopiować')
  })
})
