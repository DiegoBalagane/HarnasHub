import { useState } from 'react'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'
import { useRoster } from '../../roster/hooks/useRoster'
import { useAddPlayerStat, useMatchStats } from '../hooks/useStats'
import { ExcludePlayerButton } from '../../match-analysis/components/ExcludePlayerButton'
import { DeathMapView } from './DeathMapView'
import { SectionLoading } from '../../../components/ui/SectionStates'

interface MatchStatsPanelProps {
  matchResultId: string
  /** Needed to draw the death-map radar image — omitted (or a map outside the current pool) just hides that section. */
  mapName?: string | null
}

/** Expandable panel showing per-player stats for a match, with a Coach/Manager form to add a line. */
export function MatchStatsPanel({ matchResultId, mapName }: MatchStatsPanelProps) {
  const { data: stats, isLoading } = useMatchStats(matchResultId, true)
  const { data: roster } = useRoster()
  const canAddStats = useIsCoachOrManager()
  const addStat = useAddPlayerStat(matchResultId)

  const [userId, setUserId] = useState('')
  const [kills, setKills] = useState('')
  const [deaths, setDeaths] = useState('')
  const [assists, setAssists] = useState('')
  const [adr, setAdr] = useState('')
  const [hs, setHs] = useState('')
  const [rating, setRating] = useState('')

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    addStat.mutate(
      {
        userId,
        kills: Number(kills),
        deaths: Number(deaths),
        assists: Number(assists) || 0,
        adr: Number(adr) || 0,
        headshotPercentage: Number(hs) || 0,
        rating: Number(rating) || 0,
      },
      {
        onSuccess: () => {
          setUserId('')
          setKills('')
          setDeaths('')
          setAssists('')
          setAdr('')
          setHs('')
          setRating('')
        },
      },
    )
  }

  const alreadyTracked = new Set(stats?.map((s) => s.userId))
  const availablePlayers = roster?.filter((member) => !alreadyTracked.has(member.id))

  return (
    <div className="flex flex-col gap-3 border-t border-surface-border pt-3">
      {isLoading ? (
        <SectionLoading label="Ładowanie statystyk…" compact />
      ) : stats?.length === 0 ? (
        <p className="text-xs text-text-subtle">Brak wpisanych statystyk.</p>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full whitespace-nowrap text-left text-xs [&_td]:px-1.5 [&_th]:px-1.5">
            <thead className="text-text-subtle">
              <tr>
                <th className="pb-1 pr-2 font-normal">Gracz</th>
                <th className="pb-1 font-normal" title="Zabójstwa">
                  K
                </th>
                <th className="pb-1 font-normal" title="Śmierci">
                  D
                </th>
                <th className="pb-1 font-normal" title="Asysty">
                  A
                </th>
                <th
                  className="pb-1 font-normal"
                  title="Średnie obrażenia na rundę (Average Damage per Round)"
                >
                  ADR
                </th>
                <th className="pb-1 font-normal" title="Procent zabójstw w głowę">
                  HS%
                </th>
                <th
                  className="pb-1 font-normal"
                  title="Ogólna ocena skuteczności (przybliżenie HLTV Rating) — im wyżej, tym lepiej; 1.00 to mniej więcej poziom przeciętny"
                >
                  Rating
                </th>
                <th
                  className="pb-1 pl-2 font-normal text-text-subtle"
                  title="Entry kille/deathy — ile razy ten gracz zdobył pierwsze zabójstwo rundy (wejście) vs ile razy zginął jako pierwszy"
                >
                  Entry K/D
                </th>
                <th
                  className="pb-1 font-normal text-text-subtle"
                  title="KAST% — procent rund, w których gracz zdobył Kill/Assist, przeżył (Survived) albo został stradowany (Traded) — mierzy zaangażowanie w rundę lepiej niż samo K/D"
                >
                  KAST%
                </th>
                <th
                  className="pb-1 font-normal text-text-subtle"
                  title="Rundy z 2/3/4/5 killami (multi-kille, ostatnia liczba to ace'y)"
                >
                  Multi
                </th>
                <th
                  className="pb-1 font-normal text-text-subtle"
                  title="Obrażenia zadane granatami/ogniem (Utility Damage)"
                >
                  UtilDmg
                </th>
                <th
                  className="pb-1 font-normal text-text-subtle"
                  title="Asysty za oślepienie (Flash Assist) — oślepił wroga, który zginął od kogoś z drużyny"
                >
                  FlashA
                </th>
              </tr>
            </thead>
            <tbody>
              {stats?.map((stat) => (
                <tr key={stat.id} className="text-text-muted">
                  <td className="py-0.5 pr-2">
                    <span
                      className="inline-block max-w-28 truncate align-bottom sm:max-w-56"
                      title={stat.displayName}
                    >
                      {stat.displayName}
                    </span>
                    {stat.steamId64 && (
                      <ExcludePlayerButton
                        matchResultId={matchResultId}
                        steamId64={stat.steamId64}
                        name={stat.displayName}
                      />
                    )}
                    {stat.userId === null && (
                      <span className="ml-1 text-text-subtle" title="Niepołączony z żadnym kontem w składzie">
                        •
                      </span>
                    )}
                  </td>
                  <td>{stat.kills}</td>
                  <td>{stat.deaths}</td>
                  <td>{stat.assists}</td>
                  <td>{stat.adr.toFixed(0)}</td>
                  <td>{stat.headshotPercentage.toFixed(0)}</td>
                  <td>{stat.rating.toFixed(2)}</td>
                  <td className="pl-2 text-text-subtle">
                    {stat.entryKills !== null ? `${stat.entryKills}/${stat.entryDeaths}` : '—'}
                  </td>
                  <td className="text-text-subtle">
                    {stat.kastPercentage !== null ? `${stat.kastPercentage.toFixed(0)}%` : '—'}
                  </td>
                  <td className="text-text-subtle">
                    {stat.multiKill2K !== null
                      ? `${stat.multiKill2K}/${stat.multiKill3K}/${stat.multiKill4K}/${stat.multiKill5K}`
                      : '—'}
                  </td>
                  <td className="text-text-subtle">{stat.utilityDamage ?? '—'}</td>
                  <td className="text-text-subtle">{stat.flashAssists ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {mapName && stats && stats.length > 0 && (
        <DeathMapView
          mapName={mapName}
          players={stats.map((stat) => ({
            key: stat.id,
            name: stat.displayName,
            deathPositions: stat.deathPositions,
          }))}
        />
      )}

      {canAddStats && availablePlayers && availablePlayers.length > 0 && (
        <form onSubmit={handleSubmit} className="flex flex-wrap items-end gap-2">
          <select
            required
            value={userId}
            onChange={(event) => setUserId(event.target.value)}
            className="rounded-md border border-surface-border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border"
          >
            <option value="" disabled>
              Gracz
            </option>
            {availablePlayers.map((member) => (
              <option key={member.id} value={member.id}>
                {member.displayName}
              </option>
            ))}
          </select>
          <input
            required
            type="number"
            min={0}
            placeholder="K"
            value={kills}
            onChange={(event) => setKills(event.target.value)}
            className="w-14 rounded-md border border-surface-border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border"
          />
          <input
            required
            type="number"
            min={0}
            placeholder="D"
            value={deaths}
            onChange={(event) => setDeaths(event.target.value)}
            className="w-14 rounded-md border border-surface-border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border"
          />
          <input
            type="number"
            min={0}
            placeholder="A"
            value={assists}
            onChange={(event) => setAssists(event.target.value)}
            className="w-14 rounded-md border border-surface-border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border"
          />
          <input
            type="number"
            min={0}
            step="any"
            placeholder="ADR"
            value={adr}
            onChange={(event) => setAdr(event.target.value)}
            className="w-16 rounded-md border border-surface-border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border"
          />
          <input
            type="number"
            min={0}
            max={100}
            step="any"
            placeholder="HS%"
            value={hs}
            onChange={(event) => setHs(event.target.value)}
            className="w-16 rounded-md border border-surface-border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border"
          />
          <input
            type="number"
            step="0.01"
            min={0}
            placeholder="Rating"
            value={rating}
            onChange={(event) => setRating(event.target.value)}
            className="w-16 rounded-md border border-surface-border bg-surface-card px-2 py-1 text-xs outline-none focus:border-control-border"
          />
          <button
            type="submit"
            disabled={addStat.isPending}
            className="rounded-md bg-primary-500 px-3 py-1 text-xs font-medium text-primary-950 hover:bg-primary-400 disabled:opacity-50"
          >
            Dodaj
          </button>
        </form>
      )}
    </div>
  )
}
