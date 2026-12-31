import { screen, waitFor } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '../../test/renderWithProviders'
import { stubRoutes } from '../../test/stubRoutes'
import { MapTasksCard } from './MapTasksCard'

const plan = (...maps: string[]) => ({
  tactics: maps.map((mapName, index) => ({ id: `t${index}`, mapName })),
  boards: [],
})

const step = (action: string, mapName: string) => ({ action, mapName })

const render = () => renderWithProviders(<MapTasksCard eventId="e1" opponent="Rywale" />)

const mapLinks = async () =>
  (await screen.findAllByRole('link')).map((link) => [link.textContent, link.getAttribute('href')])

describe('MapTasksCard', () => {
  it('leads to my tasks on the picked maps, without the banned ones', async () => {
    stubRoutes({
      '/api/veto/events': [step('Ban', 'Nuke'), step('Pick', 'Mirage'), step('Decider', 'Inferno')],
      '/api/game-plans': plan('Ancient'),
    })
    render()

    expect(await mapLinks()).toEqual([
      ['Mirage', '/playbook?tab=overview&map=Mirage'],
      ['Inferno', '/playbook?tab=overview&map=Inferno'],
    ])
  })

  it('takes the maps of the planned tactics when there is no veto, each once', async () => {
    stubRoutes({ '/api/veto/events': [step('Ban', 'Nuke')], '/api/game-plans': plan('Ancient', 'Ancient') })
    render()

    expect(await mapLinks()).toEqual([['Ancient', '/playbook?tab=overview&map=Ancient']])
  })

  it('shows nothing when neither says which maps are played', async () => {
    const fetchMock = stubRoutes({ '/api/veto/events': [], '/api/game-plans': plan() })
    const { container } = render()

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2))
    expect(container).toBeEmptyDOMElement()
  })
})
