import { fireEvent, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { nadeFixture } from '../nade.fixtures'
import { NadeMedia } from './NadeMedia'

const link = { url: 'https://store.example.com/film.mp4', expiresAtUtc: '2030-01-01T00:00:00Z' }
const withVideo = nadeFixture({
  videoId: 'v1',
  videoDurationMs: 12_000,
  youtubeUrl: 'https://youtu.be/abcdefghijk',
})

describe('NadeMedia', () => {
  it('shows only the poster until pressed, then asks for an address', async () => {
    const fetchMock = mockFetch(link)
    const user = userEvent.setup()
    const { container } = renderWithProviders(<NadeMedia nade={withVideo} />)

    expect(container.querySelector('video')).toBeNull()
    expect(container.querySelector('img')).toHaveAttribute('src', '/api/nades/nade-1/video/poster?v=v1')
    expect(fetchMock).not.toHaveBeenCalled()
    expect(screen.getByRole('link', { name: /Zobacz też na YouTube/ })).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Odtwórz film: Mid smoke' }))

    await waitFor(() => expect(container.querySelector('video')).toHaveAttribute('src', link.url))
  })

  it('asks for a new address once when the film fails, then reports it', async () => {
    const fetchMock = mockFetch(link)
    const user = userEvent.setup()
    const { container } = renderWithProviders(<NadeMedia nade={withVideo} />)
    await user.click(screen.getByRole('button', { name: /Odtwórz film/ }))
    const video = await waitFor(() => container.querySelector('video') as HTMLVideoElement)

    fireEvent.error(video)
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2))
    fireEvent.error(video)

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie udało się odtworzyć filmu.')
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('keeps the YouTube embed for an entry without its own video', () => {
    renderWithProviders(<NadeMedia nade={nadeFixture({ youtubeUrl: 'https://youtu.be/abcdefghijk' })} />)

    expect(screen.getByRole('button', { name: 'Mid smoke' })).toBeInTheDocument()
  })
})
