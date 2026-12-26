/** Warning listing the picked files that were not uploaded, with the reason for each; nothing when there are none. */
export function RejectedFiles({ rejected }: { rejected: string[] }) {
  if (rejected.length === 0) return null
  return (
    <ul role="alert" className="flex flex-col gap-1 text-sm text-warning-300">
      {rejected.map((line) => (
        <li key={line} className="break-words">
          Pominięto {line}.
        </li>
      ))}
    </ul>
  )
}
