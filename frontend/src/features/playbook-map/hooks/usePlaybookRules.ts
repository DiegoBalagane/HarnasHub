import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { MapName } from '../../../services/nadesApi'
import { playbookRulesApi, type SetPlaybookRulePayload } from '../../../services/playbookRulesApi'

/** The general team rules together with those of one map. */
export function usePlaybookRules(mapName: MapName) {
  return useQuery({
    queryKey: ['playbook-rules', mapName],
    queryFn: () => playbookRulesApi.getRules(mapName),
  })
}

/** Writes or removes one rule (Coach/Manager). */
export function useSetPlaybookRule() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: SetPlaybookRulePayload) => playbookRulesApi.setRule(payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['playbook-rules'] }),
  })
}
