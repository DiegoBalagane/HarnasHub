import { screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { insights, report } from '../opponentDemo.fixtures'
import { ReportTabs } from './ReportTabs'

/** An opponent without a FACEIT link but with demos; every request is answered by its path. */
function mockApi() {
  const answers: [string, unknown][] = [
    ['/report/demo-insights', insights()],
    ['/report?', report()],
  ]
  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: string | URL | Request) => {
      const match = answers.find(([path]) => String(input).includes(path))
      return new Response(JSON.stringify(match?.[1] ?? { maps: [], matches: [] }), { status: 200 })
    }),
  )
}

describe('ReportTabs', () => {
  afterEach(() => {
    useAuthStore.setState({ role: null })
    vi.unstubAllGlobals()
  })

  it('gives an opponent without FACEIT the demo findings first and the link form last', async () => {
    useAuthStore.setState({ role: 'Manager' })
    mockApi()

    renderWithProviders(<ReportTabs name="Rival" tab="summary" format="Bo1" onFormatChange={() => {}} />)

    const heading = await screen.findByRole('heading', { name: 'Najważniejsze' })
    expect(screen.getByText('Atakują A (a)')).toBeInTheDocument()
    expect(screen.queryByText(/Dane z FACEIT/)).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Kalendarzu' })).toHaveAttribute('href', '/calendar')
    const linkInput = screen.getByRole('textbox')
    expect(heading.compareDocumentPosition(linkInput) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  })
})
