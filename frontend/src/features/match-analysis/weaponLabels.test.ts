import { describe, expect, it } from 'vitest'
import { weaponLabel } from './weaponLabels'

describe('weaponLabel', () => {
  it('names the weapons the way players do', () => {
    expect(weaponLabel('m4a1_silencer')).toBe('M4A1-S')
    expect(weaponLabel('weapon_galilar')).toBe('Galil')
    expect(weaponLabel('knife_karambit')).toBe('nóż')
  })

  it('keeps an unknown id', () => {
    expect(weaponLabel('new_gun')).toBe('new_gun')
  })
})
