/** True inside Discord's built-in browser, which keeps its own storage and so forgets the session. */
export function isDiscordBrowser(userAgent: string = navigator.userAgent): boolean {
  return /discord/i.test(userAgent)
}
