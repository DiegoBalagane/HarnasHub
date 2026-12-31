/** Demo files name weapons by their internal ids; these are the names players know. */
const weaponLabels: Record<string, string> = {
  ak47: 'AK-47',
  aug: 'AUG',
  awp: 'AWP',
  bizon: 'PP-Bizon',
  cz75a: 'CZ75',
  deagle: 'Desert Eagle',
  decoy: 'wabik',
  elite: 'Dual Berettas',
  famas: 'FAMAS',
  fiveseven: 'Five-SeveN',
  flashbang: 'flash',
  g3sg1: 'G3SG1',
  galilar: 'Galil',
  glock: 'Glock',
  hegrenade: 'granat HE',
  hkp2000: 'P2000',
  incgrenade: 'incendiary',
  inferno: 'ogień',
  m249: 'M249',
  m4a1: 'M4A4',
  m4a1_silencer: 'M4A1-S',
  mac10: 'MAC-10',
  mag7: 'MAG-7',
  molotov: 'molotov',
  mp5sd: 'MP5-SD',
  mp7: 'MP7',
  mp9: 'MP9',
  negev: 'Negev',
  nova: 'Nova',
  p250: 'P250',
  p90: 'P90',
  planted_c4: 'bomba',
  revolver: 'R8',
  sawedoff: 'Sawed-Off',
  scar20: 'SCAR-20',
  sg556: 'SG 553',
  smokegrenade: 'smoke',
  ssg08: 'Scout',
  taser: 'Zeus',
  tec9: 'Tec-9',
  ump45: 'UMP-45',
  usp_silencer: 'USP-S',
  world: 'upadek',
  xm1014: 'XM1014',
}

/** Readable name of a demo weapon id; an unknown id is shown as it is. */
export function weaponLabel(weapon: string): string {
  const id = weapon.replace(/^weapon_/, '')
  if (id.startsWith('knife') || id === 'bayonet') return 'nóż'
  return weaponLabels[id] ?? id
}
