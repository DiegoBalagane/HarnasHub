import type { NadeEntry } from '../../services/nadesApi'

/** A complete nade entry for tests, with the given fields replaced. */
export function nadeFixture(overrides: Partial<NadeEntry> = {}): NadeEntry {
  return {
    id: 'nade-1',
    mapName: 'Mirage',
    type: 'Smoke',
    title: 'Mid smoke',
    description: null,
    youtubeUrl: null,
    landingX: null,
    landingY: null,
    createdByUserId: 'author',
    side: null,
    videoId: null,
    videoDurationMs: null,
    ...overrides,
  }
}
