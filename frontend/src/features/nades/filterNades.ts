import type { GrenadeType, NadeEntry } from '../../services/nadesApi'
import type { MapSide } from '../../services/mapStrategyApi'

/** Side filter value; `none` finds entries with no side recorded. */
export type SideFilter = MapSide | 'none'

/** Active library filters; an empty set of types means every type. */
export interface NadeFilters {
  side: SideFilter | null
  types: readonly GrenadeType[]
  query: string
}

/** Lower-cased text without Polish diacritics, so "lawka" finds "Ławka". */
export function normalizeText(text: string) {
  // "ł" has no canonical decomposition, so NFD alone leaves it in place.
  return text
    .toLowerCase()
    .replaceAll('ł', 'l')
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
}

/** Entries matching every active filter; chosen types are alternatives of each other. */
export function filterNades(nades: NadeEntry[], { side, types, query }: NadeFilters) {
  const needle = normalizeText(query.trim())

  return nades.filter(
    (nade) =>
      (side === null || (side === 'none' ? nade.side === null : nade.side === side)) &&
      (types.length === 0 || types.includes(nade.type)) &&
      (needle === '' || normalizeText(`${nade.title} ${nade.description ?? ''}`).includes(needle)),
  )
}
