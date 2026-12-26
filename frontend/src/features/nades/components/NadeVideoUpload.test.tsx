import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../../../services/apiClient'
import { nadesApi } from '../../../services/nadesApi'
import { renderWithProviders } from '../../../test/renderWithProviders'
import { nadeFixture } from '../nade.fixtures'
import { compressVideo } from '../video/video-compressor'
import { VideoError } from '../video/videoRules'
import { AddNadeForm } from './AddNadeForm'
import { NadeVideoForm } from './NadeVideoForm'
import { NadeVideoUsageBar } from './NadeVideoUsageBar'

vi.mock('../video/video-compressor', () => ({ compressVideo: vi.fn() }))

const film = { video: new Blob(['film']), poster: new Blob(['poster']), sourceBytes: 5 * 1024 ** 2 }
const recording = new File(['recording'], 'rzut.mp4', { type: 'video/mp4' })

async function chooseRecording(user: ReturnType<typeof userEvent.setup>) {
  await user.upload(screen.getByLabelText('Film z rzutem'), recording)
}

async function fillEntry(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByRole('radio', { name: /\(T\)/ }))
  await user.type(screen.getByRole('textbox', { name: /Nazwa pozycji/ }), 'Smoke na okno')
}

describe('adding a grenade with a film', () => {
  beforeEach(() => {
    // jsdom has no object addresses; the preview only needs one to exist.
    URL.createObjectURL = vi.fn(() => 'blob:preview')
    URL.revokeObjectURL = vi.fn()
    vi.mocked(compressVideo).mockReset().mockResolvedValue(film)
  })

  it('sends the film again without adding a second entry', async () => {
    const user = userEvent.setup()
    const add = vi.spyOn(nadesApi, 'addNade').mockResolvedValue(nadeFixture({ id: 'new' }))
    const upload = vi
      .spyOn(nadesApi, 'uploadVideo')
      .mockRejectedValueOnce(new ApiError(400, 'Brak miejsca na filmy drużyny.'))
      .mockResolvedValue(undefined)
    const onDone = vi.fn()
    renderWithProviders(<AddNadeForm onDone={onDone} defaultMapName="Mirage" />)

    await fillEntry(user)
    await chooseRecording(user)
    await user.click(screen.getByRole('button', { name: 'Dodaj granat' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Brak miejsca na filmy drużyny.')
    expect(onDone).not.toHaveBeenCalled()
    await user.click(screen.getByRole('button', { name: 'Ponów wysyłkę filmu' }))

    await waitFor(() => expect(onDone).toHaveBeenCalled())
    expect(add).toHaveBeenCalledTimes(1)
    expect(upload).toHaveBeenCalledTimes(2)
    expect(compressVideo).toHaveBeenCalledTimes(1)
    expect(upload.mock.calls[1][0]).toBe('new')
  })

  it('adds no entry when the recording cannot be compressed', async () => {
    const user = userEvent.setup()
    vi.mocked(compressVideo).mockRejectedValue(new VideoError('unreadable'))
    const add = vi.spyOn(nadesApi, 'addNade')
    renderWithProviders(<AddNadeForm defaultMapName="Mirage" />)

    await fillEntry(user)
    await chooseRecording(user)
    await user.click(screen.getByRole('button', { name: 'Dodaj granat' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Nie da się odczytać tego nagrania.')
    expect(add).not.toHaveBeenCalled()
  })

  it('passes the fragment typed for a recording without a preview to the compressor', async () => {
    const user = userEvent.setup()
    vi.spyOn(nadesApi, 'uploadVideo').mockResolvedValue(undefined)
    const onDone = vi.fn()
    renderWithProviders(<NadeVideoForm nadeId="a" onDone={onDone} />)

    await chooseRecording(user)
    const start = screen.getByRole('spinbutton', { name: 'Początek (s)' })
    await user.tripleClick(start)
    await user.keyboard('7')
    await user.click(screen.getByRole('button', { name: 'Wyślij film' }))

    await waitFor(() => expect(onDone).toHaveBeenCalled())
    expect(vi.mocked(compressVideo).mock.calls[0][1].range).toEqual({ start: 7, end: 30 })
  })
})

describe('NadeVideoUsageBar', () => {
  it('warns when the room for films is nearly gone', async () => {
    vi.spyOn(nadesApi, 'getVideoUsage').mockResolvedValue({
      usedBytes: 1800 * 1024 ** 2,
      limitBytes: 2 * 1024 ** 3,
      count: 70,
    })
    renderWithProviders(<NadeVideoUsageBar />)

    expect(await screen.findByText(/Filmy: 1,8 GB z 2 GB/)).toHaveTextContent('Kończy się miejsce')
  })
})
