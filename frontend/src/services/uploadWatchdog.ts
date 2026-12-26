import { UPLOAD_TIMEOUTS } from '../constants'

/** Shown when an upload stops moving. */
export const STALLED_UPLOAD_MESSAGE =
  'Wysyłanie stanęło: od dłuższego czasu nie przechodzą żadne dane. Sprawdź internet i spróbuj ponownie.'

/** Shown when the server has what it needs but does not answer. */
export const NO_RESPONSE_MESSAGE = 'Serwer nie odpowiada. Spróbuj ponownie za chwilę.'

/** Gives up on an upload that no longer moves or gets no answer; a slow one that keeps moving may take any time. */
export function watchUpload(xhr: XMLHttpRequest, reject: (error: Error) => void) {
  let timer: ReturnType<typeof setTimeout> | undefined

  const arm = (ms: number, message: string) => {
    clearTimeout(timer)
    timer = setTimeout(() => {
      // Rejected first, so the abort below cannot pass for a cancel by the user.
      reject(new Error(message))
      xhr.abort()
    }, ms)
  }
  const moving = () => arm(UPLOAD_TIMEOUTS.stallMs, STALLED_UPLOAD_MESSAGE)
  moving()

  return {
    /** Some bytes went out. */
    moving,
    /** The whole body went out; only the answer is left. */
    sent: () => arm(UPLOAD_TIMEOUTS.responseMs, NO_RESPONSE_MESSAGE),
    stop: () => clearTimeout(timer),
  }
}
