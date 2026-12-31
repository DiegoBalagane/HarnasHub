/** False on an iPhone or Mac too old to play the recordings (before iOS 18.4). */
export function canPlayOgg(): boolean {
  return document.createElement('audio').canPlayType('audio/ogg; codecs=opus') !== ''
}
