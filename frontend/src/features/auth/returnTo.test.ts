import { describe, expect, it } from 'vitest'
import { expiredLoginPath, rememberReturnTo, safeReturnTo, takeReturnTo } from './returnTo'

describe('returnTo', () => {
  it('accepts only a path inside the app', () => {
    expect(safeReturnTo('/results/1?tab=rounds')).toBe('/results/1?tab=rounds')
    for (const path of [
      null,
      '',
      'https://evil.example',
      '//evil.example',
      '/\\evil.example',
      '/a\nb',
      '/login',
      '/auth/callback',
    ]) {
      expect(safeReturnTo(path)).toBeNull()
    }
  })

  it('is used once and forgotten on an unsafe value', () => {
    rememberReturnTo('/tasks')
    expect(takeReturnTo()).toBe('/tasks')
    expect(takeReturnTo()).toBeNull()

    rememberReturnTo('/tasks')
    rememberReturnTo('//evil.example')
    expect(takeReturnTo()).toBeNull()
  })

  it('puts the page on the expired-session login address', () => {
    expect(expiredLoginPath('/tasks')).toBe('/login?reason=expired&returnTo=%2Ftasks')
    expect(expiredLoginPath('//evil.example')).toBe('/login?reason=expired')
  })
})
