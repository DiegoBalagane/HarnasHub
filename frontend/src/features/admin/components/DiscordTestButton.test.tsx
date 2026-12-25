import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { mockFetch, renderWithProviders } from '../../../test/renderWithProviders'
import { DiscordTestButton } from './DiscordTestButton'

const send = () => userEvent.click(screen.getByRole('button', { name: 'Wyślij test: Analiza demek' }))

describe('DiscordTestButton', () => {
  it('confirms a delivered message', async () => {
    mockFetch(null, 204)
    renderWithProviders(<DiscordTestButton channel="DemoReview" title="Analiza demek" />)

    await send()

    expect(await screen.findByRole('status')).toHaveTextContent('Wysłano')
  })

  it("shows the server's reason when Discord rejects it", async () => {
    mockFetch({ detail: 'Discord nie przyjął wiadomości.' }, 500)
    renderWithProviders(<DiscordTestButton channel="DemoReview" title="Analiza demek" />)

    await send()

    expect(await screen.findByRole('alert')).toHaveTextContent('Discord nie przyjął wiadomości.')
  })
})
