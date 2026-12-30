import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { STEAM_BANNER_SNOOZE_MS, STORAGE_KEYS } from '../../../constants'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { useAuthStore } from '../../auth/stores/useAuthStore'
import { SteamConnectBanner } from './SteamConnectBanner'

const key = STORAGE_KEYS.steamBannerSnoozedUntil('u1')
const connect = { name: 'Połącz ze Steam' }

describe('SteamConnectBanner', () => {
  beforeEach(() => {
    localStorage.clear()
    useAuthStore.setState({ userId: 'u1', isAuthenticated: true })
  })

  it('stays away when an account is connected', async () => {
    const fetchMock = mockFetch([{ id: 'u1', steamId64: '76561198000000001' }])
    renderWithProviders(<SteamConnectBanner />)

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    expect(screen.queryByRole('button', connect)).not.toBeInTheDocument()
  })

  it('does not ask a coach who does not play', async () => {
    const fetchMock = mockFetch([{ id: 'u1', steamId64: null, isCoach: true, rosterSlot: 'Bench' }])
    renderWithProviders(<SteamConnectBanner />)

    await waitFor(() => expect(fetchMock).toHaveBeenCalled())
    expect(screen.queryByRole('button', connect)).not.toBeInTheDocument()
  })

  it('hides for a week after "Później"', async () => {
    mockFetch([{ id: 'u1', steamId64: null }])
    renderWithProviders(<SteamConnectBanner />)

    await userEvent.click(await screen.findByRole('button', { name: 'Później' }))

    expect(screen.queryByRole('button', connect)).not.toBeInTheDocument()
    const until = Number(localStorage.getItem(key))
    expect(until).toBeGreaterThan(Date.now() + STEAM_BANNER_SNOOZE_MS - 60_000)
    expect(until).toBeLessThanOrEqual(Date.now() + STEAM_BANNER_SNOOZE_MS)
  })

  it('comes back once the week has passed', async () => {
    localStorage.setItem(key, String(Date.now() - 1))
    mockFetch([{ id: 'u1', steamId64: null }])

    renderWithProviders(<SteamConnectBanner />)

    expect(await screen.findByRole('button', connect)).toBeInTheDocument()
  })

  it('unlocks the button when the browser restores the page after going back', async () => {
    const assign = vi.fn()
    vi.stubGlobal('location', { ...window.location, assign })
    const fetchMock = vi.fn(
      async (input: string | URL | Request) =>
        new Response(
          JSON.stringify(
            String(input).includes('/steam/link/start')
              ? { authorizationUrl: 'https://steamcommunity.com/openid/login?x' }
              : [{ id: 'u1', steamId64: null }],
          ),
        ),
    )
    vi.stubGlobal('fetch', fetchMock)
    renderWithProviders(<SteamConnectBanner />)

    await userEvent.click(await screen.findByRole('button', connect))
    await waitFor(() => expect(assign).toHaveBeenCalledWith('https://steamcommunity.com/openid/login?x'))
    expect(screen.getByRole('button', { name: 'Przekierowuję do Steam…' })).toBeDisabled()
    window.dispatchEvent(Object.assign(new Event('pageshow'), { persisted: true }))

    expect(await screen.findByRole('button', connect)).toBeEnabled()
  })
})
