import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { STORAGE_KEYS } from '../constants'
import { claimUnsaved } from '../services/unsavedWork'
import { PwaUpdatePrompt } from './PwaUpdatePrompt'

let needRefresh = false
vi.mock('virtual:pwa-register/react', () => ({
  useRegisterSW: () => ({ needRefresh: [needRefresh, vi.fn()] }),
}))

const reload = vi.fn()
let served = '/assets/index-new.js'
let online = true

function renderPrompt() {
  return render(
    <QueryClientProvider client={new QueryClient()}>
      <MemoryRouter>
        <PwaUpdatePrompt />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}

const updateWindow = () => screen.queryByRole('alertdialog', { name: 'Dostępna nowa wersja' })

describe('PwaUpdatePrompt', () => {
  beforeEach(() => {
    needRefresh = false
    served = '/assets/index-new.js'
    online = true
    reload.mockReset()
    const script = document.createElement('script')
    script.type = 'module'
    script.setAttribute('src', '/assets/index-old.js')
    document.head.append(script)
    vi.stubGlobal('location', { ...window.location, reload })
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => {
        if (!online) throw new TypeError('offline')
        return new Response(`<script type="module" crossorigin src="${served}"></script>`)
      }),
    )
  })

  afterEach(() => {
    document.head.querySelectorAll('script').forEach((script) => script.remove())
    vi.unstubAllGlobals()
  })

  it('blocks the app when the server ships another build, and Escape does not dismiss it', async () => {
    renderPrompt()

    await waitFor(() => expect(updateWindow()).toBeInTheDocument())
    fireEvent.keyDown(document, { key: 'Escape' })
    expect(screen.getByRole('button', { name: 'Odśwież' })).toHaveFocus()
    expect(fireEvent.keyDown(document, { key: 'Tab' })).toBe(false)
    expect(updateWindow()).toBeInTheDocument()
    expect(screen.getAllByRole('button')).toHaveLength(1)
    expect(reload).not.toHaveBeenCalled()
  })

  it.each([
    ['the build is current', () => (served = '/assets/index-old.js')],
    ['the server cannot be reached', () => (online = false)],
  ])('stays quiet when %s, even with a new worker waiting', async (_name, arrange) => {
    arrange()
    needRefresh = true
    renderPrompt()

    await waitFor(() => expect(fetch).toHaveBeenCalled())
    expect(updateWindow()).not.toBeInTheDocument()
  })

  it('shows a bar instead while a form has unsaved changes, and the window as soon as they are gone', async () => {
    const release = claimUnsaved()
    renderPrompt()

    expect(await screen.findByText('Nowa wersja czeka. Zapisz zmiany, potem odśwież.')).toBeInTheDocument()
    expect(updateWindow()).not.toBeInTheDocument()

    act(() => release())
    expect(updateWindow()).toBeInTheDocument()
  })

  it('reloads into the new build on click', async () => {
    renderPrompt()

    fireEvent.click(await screen.findByRole('button', { name: 'Odśwież' }))

    expect(screen.getByRole('button', { name: 'Odświeżam…' })).toBeInTheDocument()
    await waitFor(() => expect(reload).toHaveBeenCalled())
  })

  it('reports a new build that cannot be fetched instead of reloading', async () => {
    renderPrompt()
    const button = await screen.findByRole('button', { name: 'Odśwież' })
    online = false

    fireEvent.click(button)

    expect(await screen.findByRole('alert')).toHaveTextContent('Sprawdź połączenie')
    expect(reload).not.toHaveBeenCalled()
  })

  it('says so when the last reload brought the old build again', async () => {
    sessionStorage.setItem(STORAGE_KEYS.updateAttempt, '1')
    renderPrompt()

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się wczytać nowej wersji')
  })
})
