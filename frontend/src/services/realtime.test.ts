import { AbortError } from '@microsoft/signalr'
import { QueryClient } from '@tanstack/react-query'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { connectRealtime } from './realtime'

const start = vi.hoisted(() => vi.fn())

vi.mock('@microsoft/signalr', async (importOriginal) => {
  const actual = await importOriginal<typeof import('@microsoft/signalr')>()
  const connection = { on: vi.fn(), onreconnecting: vi.fn(), onreconnected: vi.fn(), onclose: vi.fn(), start }
  const builder = {
    withUrl: () => builder,
    withAutomaticReconnect: () => builder,
    configureLogging: () => builder,
    build: () => connection,
  }
  return {
    ...actual,
    HubConnectionBuilder: function () {
      return builder
    },
  }
})

describe('connectRealtime', () => {
  let log: ReturnType<typeof vi.spyOn>

  beforeEach(() => {
    log = vi.spyOn(console, 'error').mockImplementation(() => {})
    log.mockClear()
  })

  it('stays quiet when the connection was stopped on purpose', async () => {
    start.mockRejectedValue(new AbortError('stopped during negotiation'))

    connectRealtime(new QueryClient())
    await new Promise((resolve) => setTimeout(resolve))

    expect(log).not.toHaveBeenCalled()
  })

  it('reports a connection that failed', async () => {
    start.mockRejectedValue(new Error('refused'))

    connectRealtime(new QueryClient())
    await new Promise((resolve) => setTimeout(resolve))

    expect(log).toHaveBeenCalledOnce()
  })
})
