import { describe, expect, it } from 'vitest'
import { vacationColor } from './labels'

describe('vacationColor', () => {
  it('never paints the text in the solid colour of its own background', () => {
    const classes = vacationColor.split(' ')

    expect(classes).toContain('text-status-vacation')
    expect(classes).not.toContain('bg-status-vacation')
  })
})
