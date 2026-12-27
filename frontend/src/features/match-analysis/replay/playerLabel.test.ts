import { describe, expect, it } from 'vitest'
import { playerLabel } from './playerLabel'

describe('playerLabel', () => {
  it('keeps short names and cuts long ones without splitting emoji', () => {
    expect(playerLabel('Ann')).toBe('Ann')
    expect(playerLabel('Krzysztof', 5)).toBe('Krzy…')
    expect(playerLabel('Krzysztof_Dlugi_Nick')).toBe('Krzysztof…')
    expect(playerLabel('😀'.repeat(12))).toBe(`${'😀'.repeat(9)}…`)
  })
})
