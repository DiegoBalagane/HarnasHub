import { useState } from 'react'
import { Modal } from '../../../components/Modal'
import { Button } from '../../../components/ui/Button'
import { Icon } from '../../../components/ui/Icon'
import { SectionError } from '../../../components/ui/SectionStates'
import type { MapSide } from '../../../services/mapStrategyApi'
import type { MapName } from '../../../services/nadesApi'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { usePlaybookRules } from '../hooks/usePlaybookRules'
import { ruleTopics, type RuleTopic } from '../ruleLabels'
import { MapRuleForm } from './MapRuleForm'

interface MapRulesProps {
  mapName: MapName
  side: MapSide
}

/** The team's rules for one side of the map: a rule of this map replaces the general one of the same topic. Players see
 * what is filled in, the staff also the empty topics. */
export function MapRules({ mapName, side }: MapRulesProps) {
  const canManage = useIsCoachOrManager()
  const { data: rules, isError } = usePlaybookRules(mapName)
  const [editing, setEditing] = useState<RuleTopic | null>(null)

  if (isError) return <SectionError message="Nie udało się pobrać zasad." />
  if (!rules) return null

  const textOf = (topic: RuleTopic, map: MapName | null) =>
    rules.find((rule) => rule.topic === topic.id && rule.mapName === map)?.text ?? ''
  const rows = ruleTopics
    .filter((topic) => topic.side === null || topic.side === side)
    .map((topic) => ({ topic, mapText: textOf(topic, mapName), generalText: textOf(topic, null) }))
    .filter((row) => canManage || row.mapText || row.generalText)

  if (rows.length === 0) return null

  return (
    <section aria-labelledby="map-rules" className="flex w-full max-w-2xl flex-col gap-2">
      <h2 id="map-rules" className="font-semibold">
        Zasady
      </h2>
      <ul className="flex flex-col gap-2">
        {rows.map(({ topic, mapText, generalText }) => {
          const text = mapText || generalText
          return (
            <li key={topic.id} className="rounded-xl bg-surface-card px-3 py-2">
              <div className="flex items-center justify-between gap-2">
                <h3 className="text-sm font-medium">
                  {topic.label}
                  {!mapText && generalText && (
                    <span className="ml-2 text-xs font-normal text-text-subtle">wszystkie mapy</span>
                  )}
                </h3>
                {canManage && (
                  <Button
                    variant="ghost"
                    aria-label={`${text ? 'Edytuj' : 'Dodaj'} zasadę: ${topic.label}`}
                    onClick={() => setEditing(topic)}
                  >
                    {text ? <Icon name="edit" className="h-4 w-4" /> : '+ Dodaj'}
                  </Button>
                )}
              </div>
              {text && <p className="text-sm break-words whitespace-pre-wrap text-text-muted">{text}</p>}
            </li>
          )
        })}
      </ul>

      {editing && (
        <Modal title={`${editing.label} — zasada`} onClose={() => setEditing(null)}>
          <MapRuleForm
            mapName={mapName}
            topic={editing}
            mapText={textOf(editing, mapName)}
            generalText={textOf(editing, null)}
            onDone={() => setEditing(null)}
          />
        </Modal>
      )}
    </section>
  )
}
