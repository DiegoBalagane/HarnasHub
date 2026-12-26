/** Screen box of a label already drawn: centre x, baseline y, width. */
export interface LabelBox {
  x: number
  y: number
  width: number
}

/** Baseline for a new label: the wanted one, moved up line by line while it covers an earlier label. Adds it to
 * `placed`. */
export function placeLabel(
  placed: LabelBox[],
  x: number,
  y: number,
  width: number,
  lineHeight: number,
): number {
  const covers = (box: LabelBox, at: number) =>
    Math.abs(box.x - x) < (box.width + width) / 2 && Math.abs(box.y - at) < lineHeight
  let baseline = y
  while (placed.some((box) => covers(box, baseline))) baseline -= lineHeight
  placed.push({ x, y: baseline, width })
  return baseline
}
