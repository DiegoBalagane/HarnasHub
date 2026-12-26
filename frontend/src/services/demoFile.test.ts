import { describe, expect, it } from 'vitest'
import { demoFileProblem, splitDemoFiles } from './demoFile'

describe('demo file checks', () => {
  it('accepts a demo whatever the case of its extension', () => {
    expect(demoFileProblem(new File(['x'], 'mecz.DEM'))).toBeNull()
  })

  it('rejects other types and empty files with a reason each', () => {
    const { demos, rejected } = splitDemoFiles([
      new File(['x'], 'a.dem'),
      new File(['x'], 'b.zip'),
      new File([], 'c.dem'),
    ])

    expect(demos.map((file) => file.name)).toEqual(['a.dem'])
    expect(rejected).toEqual([
      'b.zip: to nie jest plik .dem (archiwum trzeba najpierw rozpakować)',
      'c.dem: plik jest pusty',
    ])
  })
})
