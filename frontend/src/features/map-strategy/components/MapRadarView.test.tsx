import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { MapPosition, MapTextAnnotation } from '../../../services/mapStrategyApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { stubRoutes } from '../../../test/stubRoutes'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { MapRadarView } from './MapRadarView'

function position(id: string, userId: string, nick: string, x: number, y: number): MapPosition {
  return {
    id,
    userId,
    x,
    y,
    displayName: nick,
    inGameNickname: nick,
    teamRole: null,
    pinColor: null,
    pinMark: null,
    label: null,
    note: null,
  }
}

const data: Record<string, MapPosition[]> = {
  T: [position('t1', 'u1', 'Alfa', 0.2, 0.2)],
  CT: [position('c1', 'u2', 'Bravo', 0.7, 0.7)],
}
const annotations: Record<string, MapTextAnnotation[]> = {
  T: [{ id: 'n1', text: 'Smoke tu', color: '#ffffff', fontSizePx: 16, x: 0.4, y: 0.4 }],
  CT: [],
}

function stubFetch() {
  const fetchMock = vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
    const url = String(input)
    if (init?.method && init.method !== 'GET') return new Response(JSON.stringify({}), { status: 200 })
    if (url.includes('/api/roster')) {
      return new Response(
        JSON.stringify([
          { id: 'u1', displayName: 'Alfa', inGameNickname: 'Alfa', rosterSlot: 'Main' },
          { id: 'u2', displayName: 'Bravo', inGameNickname: 'Bravo', rosterSlot: 'Main' },
        ]),
        { status: 200 },
      )
    }
    const side = url.includes('/CT') ? 'CT' : 'T'
    const body = url.includes('text-annotations') ? annotations[side] : data[side]
    return new Response(JSON.stringify(body), { status: 200 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function writes(fetchMock: ReturnType<typeof stubFetch>) {
  return fetchMock.mock.calls
    .filter(([, init]) => init?.method === 'POST')
    .map(([, init]) => JSON.parse(String(init?.body)) as Record<string, unknown>)
}

describe('MapRadarView (shared radar)', () => {
  beforeEach(() => {
    localStorage.clear()
    useAuthStore.setState({ role: 'Manager', isCoach: false })
    Element.prototype.setPointerCapture = vi.fn()
    Element.prototype.getBoundingClientRect = () =>
      ({
        left: 0,
        top: 0,
        width: 1000,
        height: 500,
        right: 1000,
        bottom: 500,
        x: 0,
        y: 0,
        toJSON: () => ({}),
      }) as DOMRect
  })
  afterEach(() => useAuthStore.setState({ role: null, isCoach: false, userId: null }))

  it("shows only the chosen side's pins while text callouts stay visible for both sides", async () => {
    stubFetch()
    const ct = renderWithProviders(<MapRadarView mapName="Mirage" side="CT" />)

    expect(await screen.findByTestId('side-badge-c1')).toHaveTextContent('CT')
    expect(screen.queryByTestId('side-badge-t1')).not.toBeInTheDocument()
    expect(screen.getByText('Smoke tu')).toBeInTheDocument()
    expect(within(screen.getByLabelText('Legenda')).getByText('Bravo')).toBeInTheDocument()

    ct.unmount()

    renderWithProviders(<MapRadarView mapName="Mirage" side="T" />)

    expect(await screen.findByTestId('side-badge-t1')).toHaveTextContent('T')
    expect(screen.queryByTestId('side-badge-c1')).not.toBeInTheDocument()
    expect(screen.getByText('Smoke tu')).toBeInTheDocument()
    expect(within(screen.getByLabelText('Legenda')).getByText('Alfa')).toBeInTheDocument()
  })

  it('saves a new placement on the side it shows', async () => {
    const fetchMock = stubFetch()
    const ct = renderWithProviders(<MapRadarView mapName="Mirage" side="CT" />)
    await screen.findByTestId('side-badge-c1')

    // Alfa is already on T, but not on CT, so she is selectable while placing on CT.
    await screen.findByRole('option', { name: 'Alfa' })
    await userEvent.selectOptions(screen.getByRole('combobox'), 'u1')
    await userEvent.click(screen.getByRole('button', { name: 'Dodaj pozycję' }))
    await waitFor(() => expect(writes(fetchMock).some((body) => body.userId === 'u1')).toBe(true))
    expect(writes(fetchMock).find((body) => body.userId === 'u1')).toMatchObject({ side: 'CT' })

    ct.unmount()

    renderWithProviders(<MapRadarView mapName="Mirage" side="T" />)
    await screen.findByTestId('side-badge-t1')
    await screen.findByRole('option', { name: 'Bravo' })
    await userEvent.selectOptions(screen.getByRole('combobox'), 'u2')
    await userEvent.click(screen.getByRole('button', { name: 'Dodaj pozycję' }))
    await waitFor(() => expect(writes(fetchMock).some((body) => body.userId === 'u2')).toBe(true))
    expect(writes(fetchMock).find((body) => body.userId === 'u2')).toMatchObject({ side: 'T' })
  })

  it('saves a drag on the T side when the T pins are shown', async () => {
    const fetchMock = stubFetch()
    renderWithProviders(<MapRadarView mapName="Mirage" side="T" />)
    const tPin = (await screen.findByTestId('side-badge-t1')).parentElement as HTMLElement
    const handle = within(tPin).getByTitle(/Alfa/)

    fireEvent.pointerDown(handle, { pointerId: 1, clientX: 200, clientY: 100 })
    fireEvent.pointerMove(handle, { pointerId: 1, clientX: 500, clientY: 250 })
    fireEvent.pointerUp(handle, { pointerId: 1 })

    await waitFor(() => expect(writes(fetchMock).length).toBe(1))
    expect(writes(fetchMock)[0]).toMatchObject({ side: 'T', userId: 'u1', x: 0.5, y: 0.5 })
  })

  it('lets the coach name a spot and describe what to do there', async () => {
    const fetchMock = stubFetch()
    renderWithProviders(<MapRadarView mapName="Mirage" side="CT" />)
    const pin = (await screen.findByTestId('side-badge-c1')).parentElement as HTMLElement
    const handle = within(pin).getByTitle(/Bravo/)

    fireEvent.pointerDown(handle, { pointerId: 1, clientX: 700, clientY: 350 })
    fireEvent.pointerUp(handle, { pointerId: 1 })
    await userEvent.type(screen.getByRole('textbox', { name: 'Nazwa miejsca' }), 'Kotwica B')
    await userEvent.type(screen.getByRole('textbox', { name: 'Co robić' }), 'Trzymaj B.')
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz' }))

    await waitFor(() => expect(writes(fetchMock)).toHaveLength(1))
    expect(writes(fetchMock)[0]).toMatchObject({ label: 'Kotwica B', note: 'Trzymaj B.' })
  })

  it('marks my own pin and lists my spot first', async () => {
    useAuthStore.setState({ role: 'Player', userId: 'u2' })
    stubRoutes({
      'text-annotations': [],
      '/Mirage/CT': [
        { ...position('c2', 'u1', 'Alfa', 0.2, 0.2), note: 'Okno' },
        { ...position('c1', 'u2', 'Bravo', 0.7, 0.7), label: 'Kotwica B' },
      ],
    })
    renderWithProviders(<MapRadarView mapName="Mirage" side="CT" />)

    expect(await screen.findByText('TY')).toBeInTheDocument()
    const rows = within(screen.getByRole('list', { name: 'Opisy pozycji' })).getAllByRole('listitem')
    expect(rows[0]).toHaveTextContent('Bravo')
    expect(rows[0]).toHaveTextContent('Kotwica B')
    expect(rows[1]).toHaveTextContent('Okno')
  })
})
