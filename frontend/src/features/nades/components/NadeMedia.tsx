import { Icon } from '../../../components/ui/Icon'
import { YoutubeEmbed } from '../../../components/YoutubeEmbed'
import type { NadeEntry } from '../../../services/nadesApi'
import { NadeVideo } from './NadeVideo'

/** What can be watched for a grenade: its own video, with YouTube as a link beside it, or the YouTube clip. */
export function NadeMedia({ nade, className = '' }: { nade: NadeEntry; className?: string }) {
  const { videoId, youtubeUrl, title } = nade

  if (!videoId) {
    return youtubeUrl ? <YoutubeEmbed url={youtubeUrl} title={title} className={className} /> : null
  }

  return (
    <div className={`flex flex-col gap-2 ${className}`}>
      {/* A replaced video gets a fresh player. */}
      <NadeVideo key={videoId} nade={{ ...nade, videoId }} />
      {youtubeUrl && (
        <a
          href={youtubeUrl}
          target="_blank"
          rel="noopener noreferrer"
          className="text-sm text-primary-400 hover:underline"
        >
          Zobacz też na YouTube <Icon name="external" className="inline h-4 w-4 align-text-bottom" />
        </a>
      )}
    </div>
  )
}
