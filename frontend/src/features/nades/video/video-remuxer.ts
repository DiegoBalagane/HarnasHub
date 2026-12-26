import {
  ALL_FORMATS,
  BlobSource,
  BufferTarget,
  EncodedPacketSink,
  EncodedVideoPacketSource,
  Input,
  Mp4OutputFormat,
  Output,
} from 'mediabunny'
import { formatVideoTime } from '../../../components/video/frames'
import { makeElementPoster } from './video-poster'
import { MAX_VIDEO_BYTES, remuxProblem, VideoError, type ClipRange, type PreparedVideo } from './videoRules'

interface RemuxOptions {
  range: ClipRange
  onProgress: (fraction: number) => void
  signal: AbortSignal
}

/**
 * Cuts an H.264 recording without re-encoding and leaves the sound and every tag behind. A cut can only start on a key
 * frame, so the film may begin a little before the chosen moment.
 */
export async function remuxVideo(
  file: File,
  { range, onProgress, signal }: RemuxOptions,
): Promise<PreparedVideo> {
  const input = new Input({ source: new BlobSource(file), formats: ALL_FORMATS })
  try {
    const track = await input.getPrimaryVideoTrack().catch(() => null)
    if (!track) throw new VideoError('unreadable')

    const sink = new EncodedPacketSink(track)
    const first =
      (await sink.getKeyPacket(range.start, { verifyKeyPackets: true })) ?? (await sink.getFirstPacket())
    const decoderConfig = await track.getDecoderConfig()
    if (!first || !decoderConfig) throw new VideoError('unreadable')

    const end = Math.min(range.end, await input.computeDuration())
    const problem = remuxProblem({
      codec: await track.getCodec(),
      width: decoderConfig.codedWidth ?? (await track.getCodedWidth()),
      height: decoderConfig.codedHeight ?? (await track.getCodedHeight()),
      seconds: end - first.timestamp,
    })
    if (problem) throw new VideoError(problem)

    const target = new BufferTarget()
    const output = new Output({ format: new Mp4OutputFormat({ fastStart: 'in-memory' }), target })
    const source = new EncodedVideoPacketSource('avc')
    output.addVideoTrack(source, { rotation: await track.getRotation() })
    await output.start()

    let bytes = 0
    for await (const packet of sink.packets(first)) {
      if (signal.aborted) throw new DOMException('Compression cancelled', 'AbortError')
      // Packets come in decoding order: everything after the first one past the end may depend on it.
      if (packet.timestamp >= end) break
      // Pictures shown before the key frame belong to the part cut away.
      if (packet.timestamp < first.timestamp) continue
      bytes += packet.byteLength
      // Stops early instead of building a film the server would refuse.
      if (bytes > MAX_VIDEO_BYTES) throw new VideoError('no-encoder')
      await source.add(packet.clone({ timestamp: packet.timestamp - first.timestamp }), { decoderConfig })
      onProgress(Math.min(1, (packet.timestamp - first.timestamp) / (end - first.timestamp)))
    }
    await output.finalize()

    if (!target.buffer) throw new VideoError('unreadable')
    const video = new Blob([target.buffer], { type: 'video/mp4' })
    if (video.size > MAX_VIDEO_BYTES) throw new VideoError('no-encoder')

    const early = range.start - first.timestamp
    return {
      video,
      poster: await makeElementPoster(video),
      sourceBytes: file.size,
      note:
        early >= 1
          ? `Bez ponownej kompresji film zaczyna się od ${formatVideoTime(first.timestamp)}.`
          : undefined,
    }
  } finally {
    input.dispose()
  }
}
