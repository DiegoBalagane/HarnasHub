import { act, fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { VideoPlayer } from './VideoPlayer'

// jsdom has no media engine: play and pause only flip a flag and fire their events.
beforeEach(() => {
  vi.spyOn(HTMLMediaElement.prototype, 'play').mockImplementation(function (this: HTMLMediaElement) {
    Object.defineProperty(this, 'paused', { value: false, configurable: true })
    fireEvent.play(this)
    return Promise.resolve()
  })
  vi.spyOn(HTMLMediaElement.prototype, 'pause').mockImplementation(function (this: HTMLMediaElement) {
    Object.defineProperty(this, 'paused', { value: true, configurable: true })
    fireEvent.pause(this)
  })
})

function load(video: HTMLVideoElement, duration = 10) {
  Object.defineProperty(video, 'duration', { value: duration, configurable: true })
  fireEvent.loadedMetadata(video)
}

function renderPlayer() {
  const view = render(<VideoPlayer src="a.mp4" title="Mid smoke" />)
  const video = view.container.querySelector('video') as HTMLVideoElement
  act(() => load(video))
  return { ...view, video, player: screen.getByRole('group', { name: 'Odtwarzacz: Mid smoke' }) }
}

describe('VideoPlayer', () => {
  it('controls playback from the keyboard', () => {
    const { video, player } = renderPlayer()

    fireEvent.keyDown(player, { key: 'k' })
    expect(video.play).toHaveBeenCalled()
    fireEvent.keyDown(player, { key: 'ArrowRight' })
    expect(video.currentTime).toBeCloseTo(1)
    fireEvent.keyDown(player, { key: '.' })
    expect(video.pause).toHaveBeenCalled()
    expect(video.currentTime).toBeCloseTo(31.5 / 30)
    fireEvent.keyDown(player, { key: ',' })
    expect(video.currentTime).toBeCloseTo(30.5 / 30)
    expect(video.loop).toBe(true)
    fireEvent.keyDown(player, { key: 'l' })
    expect(video.loop).toBe(false)
  })

  it('leaves the arrows to the slider', () => {
    const { video } = renderPlayer()

    fireEvent.keyDown(screen.getByRole('slider'), { key: 'ArrowRight' })

    expect(video.currentTime).toBe(0)
  })

  it('sets the speed and seeks with the slider', async () => {
    const user = userEvent.setup()
    const { video } = renderPlayer()

    await user.click(screen.getByRole('button', { name: '0.25x' }))
    fireEvent.change(screen.getByRole('slider'), { target: { value: '4' } })

    expect(video.playbackRate).toBe(0.25)
    expect(video.currentTime).toBe(4)
    expect(screen.getByText('0:04 / 0:10')).toBeInTheDocument()
  })

  it('returns to the same moment after the address changes', () => {
    const { video, rerender } = renderPlayer()
    fireEvent.change(screen.getByRole('slider'), { target: { value: '6' } })

    rerender(<VideoPlayer src="b.mp4" title="Mid smoke" />)
    video.currentTime = 0
    act(() => load(video))

    expect(video.currentTime).toBe(6)
  })

  it('draws a crosshair marker only where asked and lets it be switched off', async () => {
    const user = userEvent.setup()
    const { rerender } = renderPlayer()
    expect(screen.queryByTestId('crosshair-marker')).not.toBeInTheDocument()

    rerender(<VideoPlayer src="a.mp4" title="Mid smoke" hasCrosshair />)
    expect(screen.getByTestId('crosshair-marker')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Celownik' }))
    expect(screen.queryByTestId('crosshair-marker')).not.toBeInTheDocument()
  })

  it('fills the page itself where there is no element full screen, and leaves it again', async () => {
    const user = userEvent.setup()
    const outside = vi.fn()
    document.addEventListener('keydown', outside)
    const { player } = renderPlayer()

    await user.click(screen.getByRole('button', { name: 'Pełny ekran' }))
    expect(player).toHaveAttribute('data-expanded')
    expect(document.body.style.overflow).toBe('hidden')

    // Escape closes only the full screen, not the dialog the player sits in.
    fireEvent.keyDown(player, { key: 'Escape' })
    expect(player).not.toHaveAttribute('data-expanded')
    expect(outside).not.toHaveBeenCalled()
    expect(document.body.style.overflow).toBe('')

    await user.click(screen.getByRole('button', { name: 'Pełny ekran' }))
    await user.click(screen.getByRole('button', { name: 'Zamknij pełny ekran' }))
    expect(player).not.toHaveAttribute('data-expanded')
    document.removeEventListener('keydown', outside)
  })

  it('plays one film at a time', () => {
    const { container } = render(
      <>
        <VideoPlayer src="a.mp4" title="A" />
        <VideoPlayer src="b.mp4" title="B" />
      </>,
    )
    const [first, second] = [...container.querySelectorAll('video')]

    act(() => void first.play())
    act(() => void second.play())

    expect(first.paused).toBe(true)
    expect(second.paused).toBe(false)
  })
})
