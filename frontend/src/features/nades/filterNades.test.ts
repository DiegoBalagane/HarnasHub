import { describe, expect, it } from 'vitest'
import { filterNades, normalizeText } from './filterNades'
import { nadeFixture } from './nade.fixtures'

const nades = [
  nadeFixture({ id: 'a', title: 'Ławka z połówki', type: 'Smoke', side: 'T' }),
  nadeFixture({ id: 'b', title: 'Window', type: 'Flash', side: 'CT', description: 'Rzut z biegu' }),
  nadeFixture({ id: 'c', title: 'Stary wpis', type: 'Molotov', side: null }),
]

const ids = (filters: Parameters<typeof filterNades>[1]) => filterNades(nades, filters).map((nade) => nade.id)

describe('filterNades', () => {
  it('returns everything without filters', () => {
    expect(ids({ side: null, types: [], query: '' })).toEqual(['a', 'b', 'c'])
  })

  it('finds entries without a side', () => {
    expect(ids({ side: 'none', types: [], query: '' })).toEqual(['c'])
    expect(ids({ side: 'CT', types: [], query: '' })).toEqual(['b'])
  })

  it('treats chosen types as alternatives and other filters as all required', () => {
    expect(ids({ side: null, types: ['Smoke', 'Flash'], query: '' })).toEqual(['a', 'b'])
    expect(ids({ side: 'T', types: ['Flash'], query: '' })).toEqual([])
  })

  it('searches title and description ignoring case and Polish characters', () => {
    expect(ids({ side: null, types: [], query: 'LAWKA z polowki' })).toEqual(['a'])
    expect(ids({ side: null, types: [], query: ' biegu ' })).toEqual(['b'])
    expect(normalizeText('Żółć ąę')).toBe('zolc ae')
  })
})
