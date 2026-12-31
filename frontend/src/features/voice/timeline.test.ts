import { describe, expect, it } from 'vitest'
import { formatPosition, isAudible, mergeSpans, nextSpeechStart, toSpans } from './timeline'

describe('voice timeline', () => {
  it('joins everybody’s speech into one list', () => {
    expect(mergeSpans(toSpans([5000, 7000, 1000, 2000, 6000, 9000]))).toEqual([
      [1000, 2000],
      [5000, 9000],
    ])
  })

  it('jumps to the next utterance, not the one just reached', () => {
    const speech = mergeSpans(toSpans([1000, 2000, 5000, 9000]))

    expect(nextSpeechStart(speech, 0)).toBe(1000)
    expect(nextSpeechStart(speech, 1000)).toBe(5000)
    expect(nextSpeechStart(speech, 6000)).toBeNull()
  })

  it('writes the position with hours only when there are any', () => {
    expect(formatPosition(245)).toBe('4:05')
    expect(formatPosition(3727)).toBe('1:02:07')
  })

  it('lets a solo silence everybody else', () => {
    expect(isAudible('a', new Set(['a']), new Set())).toBe(false)
    expect(isAudible('a', new Set(['a']), new Set(['a']))).toBe(true)
    expect(isAudible('b', new Set(), new Set(['a']))).toBe(false)
  })
})
