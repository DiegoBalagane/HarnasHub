import { useEffect, useMemo, useRef, useState } from 'react'
import type { MapName } from '../../../services/nadesApi'
import type { AnalyzeDemoResult, FaceitMatchPrefill } from '../../../services/resultsApi'
import {
  buildAnalysisPatch,
  matchLeagueForCompetition,
  opponentFaction,
  opponentNameOf,
  type TouchedField,
} from '../faceitPrefill'
import { emptyResultDraft, type ResultDraft } from '../resultDraft'
import { useLeagues } from './useLeagues'

/** State of the "add result" form: the fields, the demo analysis and what it may prefill. Fields the coach edited by hand
 * are never overwritten by an analysis that finishes later. */
export function useResultDraft(analysisResult: AnalyzeDemoResult | undefined) {
  const [draft, setDraft] = useState<ResultDraft>(emptyResultDraft)
  const [notes, setNotes] = useState('')
  const [analysis, setAnalysis] = useState<AnalyzeDemoResult | null>(null)
  const [selectedTeam, setSelectedTeam] = useState<'A' | 'B' | ''>('')
  const [linkOpponent, setLinkOpponent] = useState(false)
  // A truncated demo is only saved after the coach says so.
  const [acceptIncomplete, setAcceptIncomplete] = useState(false)
  // The opponent name last filled in from FACEIT — replaced on a new team pick only while the coach hasn't edited it.
  const prefilledOpponentRef = useRef('')
  const touchedRef = useRef<Set<TouchedField>>(new Set())
  const [isDateGuessed, setIsDateGuessed] = useState(false)
  const appliedResultRef = useRef<AnalyzeDemoResult | null>(null)
  const { data: leagues } = useLeagues()

  const faction = useMemo(
    () => (analysis?.faceitMatch ? opponentFaction(analysis.faceitMatch, selectedTeam) : null),
    [analysis, selectedTeam],
  )

  function change(patch: Partial<ResultDraft>, field: TouchedField) {
    touchedRef.current.add(field)
    if (field === 'playedAt') setIsDateGuessed(false)
    setDraft((current) => ({ ...current, ...patch }))
  }

  /** A date guessed from the demo file; the FACEIT match time and the coach's own entry both win over it. */
  function suggestPlayedAt(playedAt: string) {
    if (touchedRef.current.has('playedAt')) return
    setIsDateGuessed(true)
    setDraft((current) => ({ ...current, playedAt }))
  }

  function applyFaceitOpponent(prefill: FaceitMatchPrefill, team: 'A' | 'B' | '') {
    const theirs = opponentFaction(prefill, team)
    if (!theirs) return
    const name = opponentNameOf(theirs)
    const previous = prefilledOpponentRef.current
    setDraft((current) =>
      current.opponent === '' || current.opponent === previous ? { ...current, opponent: name } : current,
    )
    prefilledOpponentRef.current = name
    setLinkOpponent(theirs.linkedOpponentName === null && !prefill.isMatchmaking)
  }

  function applyAnalysis(result: AnalyzeDemoResult) {
    setAnalysis(result)
    const patch = buildAnalysisPatch(result, touchedRef.current)
    if (patch.playedAt) setIsDateGuessed(false)
    if (patch.selectedTeam) setSelectedTeam(patch.selectedTeam)
    // An ESEA match lands in the team's league for that season when exactly one league matches ("S59" → "Season 59").
    const league = !touchedRef.current.has('category')
      ? matchLeagueForCompetition(leagues ?? [], result.faceitMatch?.competitionName)
      : null
    setDraft((current) => {
      const next: ResultDraft = { ...current }
      if (patch.mapName) next.mapName = patch.mapName as MapName
      if (patch.ourScore !== undefined) next.ourScore = patch.ourScore
      if (patch.opponentScore !== undefined) next.opponentScore = patch.opponentScore
      if (patch.playedAt) next.playedAt = patch.playedAt
      if (patch.category && patch.category !== current.category) {
        next.category = patch.category
        next.tournamentId = ''
        next.leagueId = ''
      }
      if (next.category === 'League' && league) next.leagueId = league.id
      return next
    })
    if (result.faceitMatch) applyFaceitOpponent(result.faceitMatch, result.suggestedTeam ?? '')
  }

  // The result arrives through the slotted job — also when the form was closed meanwhile and is reopened later.
  useEffect(() => {
    if (!analysisResult || appliedResultRef.current === analysisResult) return
    appliedResultRef.current = analysisResult
    applyAnalysis(analysisResult)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [analysisResult])

  function pickTeam(team: 'A' | 'B') {
    if (!analysis) return
    touchedRef.current.delete('score')
    setSelectedTeam(team)
    const preview = team === 'A' ? analysis.teamA : analysis.teamB
    setDraft((current) => ({
      ...current,
      ourScore: String(preview.ourScore),
      opponentScore: String(preview.opponentScore),
    }))
    if (analysis.faceitMatch) applyFaceitOpponent(analysis.faceitMatch, team)
  }

  /** A match the coach pointed at by link fills the same fields a recognised file name would; the team pick stays. */
  function applyFaceitMatch(match: FaceitMatchPrefill) {
    if (!analysis) return
    const ourDemoTeam =
      match.ourFactionIndex === null ? null : (match.factions[match.ourFactionIndex]?.demoTeam ?? null)
    applyAnalysis({
      ...analysis,
      faceitMatch: match,
      faceitNote: null,
      suggestedTeam: selectedTeam || ourDemoTeam || analysis.suggestedTeam,
    })
  }

  function clearAnalysis() {
    setAnalysis(null)
    setSelectedTeam('')
    setAcceptIncomplete(false)
  }

  function reset() {
    setDraft(emptyResultDraft)
    setNotes('')
    clearAnalysis()
    setLinkOpponent(false)
    setIsDateGuessed(false)
    prefilledOpponentRef.current = ''
    touchedRef.current.clear()
  }

  const isDirty =
    analysis !== null ||
    notes !== '' ||
    [draft.opponent, draft.ourScore, draft.opponentScore, draft.mapName, draft.playedAt].some(
      (value) => value !== '',
    )

  return {
    isDateGuessed,
    draft,
    change,
    notes,
    setNotes,
    analysis,
    selectedTeam,
    faction,
    pickTeam,
    applyFaceitMatch,
    linkOpponent,
    setLinkOpponent,
    acceptIncomplete,
    setAcceptIncomplete,
    clearAnalysis,
    suggestPlayedAt,
    reset,
    isDirty,
  }
}
