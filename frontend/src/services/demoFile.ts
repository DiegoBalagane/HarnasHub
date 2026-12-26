/** Why a picked file can't be a demo, in Polish; null when it is worth uploading. */
export function demoFileProblem(file: File): string | null {
  if (!file.name.toLowerCase().endsWith('.dem')) {
    return 'to nie jest plik .dem (archiwum trzeba najpierw rozpakować)'
  }
  return file.size === 0 ? 'plik jest pusty' : null
}

/** Splits picked files into uploadable demos and one line per rejected file saying why. */
export function splitDemoFiles(files: File[]): { demos: File[]; rejected: string[] } {
  const demos: File[] = []
  const rejected: string[] = []
  for (const file of files) {
    const problem = demoFileProblem(file)
    if (problem) rejected.push(`${file.name}: ${problem}`)
    else demos.push(file)
  }
  return { demos, rejected }
}
