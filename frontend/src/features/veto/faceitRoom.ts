/** True for a link to a FACEIT match room, which the opponent can be connected from. */
export function isFaceitRoomUrl(url: string | null | undefined): url is string {
  return /^https:\/\/(www\.)?faceit\.com\/.*\/room\//i.test(url ?? '')
}
