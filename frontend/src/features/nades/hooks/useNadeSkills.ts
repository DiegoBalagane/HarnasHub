import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { nadeSkillsApi, type NadeSkillLevel } from '../../../services/nadeSkillsApi'

// Under the 'nades' key, so the realtime "nades" topic refreshes it.
const skillsKey = ['nades', 'skills']

/** Every member's declared grenade levels. */
export function useNadeSkills() {
  return useQuery({ queryKey: skillsKey, queryFn: nadeSkillsApi.getSkills })
}

/** Declares the signed-in member's level with one grenade. */
export function useSetNadeSkill(nadeId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (level: NadeSkillLevel | null) => nadeSkillsApi.setSkill(nadeId, level),
    onSettled: () => queryClient.invalidateQueries({ queryKey: skillsKey }),
  })
}
