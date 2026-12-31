import type { MapSide } from '../../services/mapStrategyApi'
import type { PlaybookRuleTopic } from '../../services/playbookRulesApi'

interface RuleTopic {
  id: PlaybookRuleTopic
  label: string
  /** The side the topic is shown on; null for both. */
  side: MapSide | null
  /** Shown in the empty text field. */
  placeholder: string
  /** A new rule of this topic is offered for every map instead of the one on screen. */
  isUsuallyGeneral: boolean
}

/** Every rule topic, in the order they are listed. */
export const ruleTopics: readonly RuleTopic[] = [
  {
    id: 'DefaultCt',
    label: 'Domyślna obrona',
    side: 'CT',
    placeholder: 'Kto gdzie, kiedy rotujemy, kto zostaje.',
    isUsuallyGeneral: false,
  },
  {
    id: 'DefaultT',
    label: 'Domyślny atak',
    side: 'T',
    placeholder: 'Jak zaczynamy, co zajmujemy, kiedy wchodzimy.',
    isUsuallyGeneral: false,
  },
  {
    id: 'Economy',
    label: 'Kupno',
    side: null,
    placeholder: 'Kiedy force, ile zostawiamy, kto dropi.',
    isUsuallyGeneral: true,
  },
  {
    id: 'AntiEco',
    label: 'Anty-eco',
    side: null,
    placeholder: 'Jak gramy na słabo uzbrojonych, na co uważać.',
    isUsuallyGeneral: true,
  },
  {
    id: 'Retake',
    label: 'Odbijanie strefy',
    side: 'CT',
    placeholder: 'Na kogo czekamy, kto rzuca, kiedy odpuszczamy.',
    isUsuallyGeneral: false,
  },
  {
    id: 'PostPlant',
    label: 'Po podłożeniu',
    side: 'T',
    placeholder: 'Gdzie stoimy, kto trzyma granaty.',
    isUsuallyGeneral: false,
  },
  {
    id: 'Comms',
    label: 'Komunikacja',
    side: null,
    placeholder: 'Kto prowadzi, co mówimy, kiedy timeout.',
    isUsuallyGeneral: true,
  },
]

export type { RuleTopic }
