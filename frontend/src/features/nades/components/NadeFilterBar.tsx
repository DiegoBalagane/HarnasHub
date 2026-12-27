import { memo, useEffect, useRef, useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Input } from '../../../components/ui/Input'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import type { GrenadeType } from '../../../services/nadesApi'
import { mapSideLabels } from '../../map-strategy/labels'
import type { NadeFilters, SideFilter } from '../filterNades'
import { grenadeTypeColors, grenadeTypeLabels, grenadeTypes } from '../labels'

const sideOptions = [
  { id: 'all', label: 'Wszystkie' },
  { id: 'CT', label: mapSideLabels.CT },
  { id: 'T', label: mapSideLabels.T },
  { id: 'none', label: 'Bez strony' },
] as const

interface NadeFilterBarProps {
  filters: NadeFilters
  isFiltered: boolean
  /** Entries left after filtering; undefined while loading. */
  resultCount?: number
  onSide: (side: SideFilter | null) => void
  onToggleType: (type: GrenadeType) => void
  onQuery: (query: string) => void
  onClear: () => void
}

/** Side, type and text filters shared by the grenade list and radar. */
export const NadeFilterBar = memo(function NadeFilterBar({
  filters,
  isFiltered,
  resultCount,
  onSide,
  onToggleType,
  onQuery,
  onClear,
}: NadeFilterBarProps) {
  // The URL updates in a transition, so a controlled field would move the caret to the end while typing.
  // The field owns its text and follows the URL only when the change came from elsewhere.
  const searchRef = useRef<HTMLInputElement>(null)
  const [isOpen, setIsOpen] = useState(false)
  const activeCount = (filters.side ? 1 : 0) + filters.types.length + (filters.query ? 1 : 0)
  useEffect(() => {
    const input = searchRef.current
    if (input && input !== document.activeElement) input.value = filters.query
  }, [filters.query])

  return (
    <div className="flex w-full flex-col gap-2">
      <Button
        variant="secondary"
        className="self-start sm:hidden"
        aria-expanded={isOpen}
        onClick={() => setIsOpen((current) => !current)}
      >
        {activeCount > 0 ? `Filtry (${activeCount})` : 'Filtry'}
      </Button>

      <div className={`flex-col gap-2 sm:flex ${isOpen ? 'flex' : 'hidden'}`}>
        <SegmentedControl
          label="Strona"
          options={sideOptions}
          value={filters.side ?? 'all'}
          onChange={(side) => onSide(side === 'all' ? null : side)}
          // basis-auto lets the long labels wrap on a phone instead of squeezing together.
          className="flex-wrap self-start [&>button]:basis-auto"
        />

        <div className="flex flex-wrap gap-2" role="group" aria-label="Typy granatów">
          {grenadeTypes.map((type) => {
            const pressed = filters.types.includes(type)
            return (
              <button
                key={type}
                type="button"
                aria-pressed={pressed}
                onClick={() => onToggleType(type)}
                className={`flex min-h-11 items-center gap-2 rounded-lg border px-3 text-sm ${
                  pressed
                    ? 'border-primary-300 bg-surface-raised font-medium text-text'
                    : 'border-surface-border text-text-muted'
                }`}
              >
                <span className={`h-2 w-2 rounded-full ${grenadeTypeColors[type]}`} />
                {grenadeTypeLabels[type]}
              </button>
            )
          })}
        </div>

        <Input
          ref={searchRef}
          type="search"
          aria-label="Szukaj granatu"
          placeholder="Szukaj w nazwie i opisie"
          defaultValue={filters.query}
          onChange={(event) => onQuery(event.target.value)}
          className="sm:max-w-sm"
        />
      </div>

      <div className="flex min-h-11 items-center gap-3">
        <p role="status" className="text-sm text-text-muted">
          {resultCount === undefined ? '' : `Wyniki: ${resultCount}`}
        </p>
        {isFiltered && (
          <Button variant="ghost" onClick={onClear}>
            Wyczyść filtry
          </Button>
        )}
      </div>
    </div>
  )
})
