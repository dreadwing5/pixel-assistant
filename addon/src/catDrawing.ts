import {BODY, BODY_IN, EYES, FACE, HEAD, HEAD_FLICK, HEART, LAPTOP, PAW, YAWN, ZED} from './catArt.js'

export const WIDTH = 40
export const HEIGHT = 30
const HEAD_X = 9
const BODY_X = 9
const CURVE_STEPS = 40
const TIP_STEPS = 33

export const INK: Readonly<Record<string, string>> = {
  k: '#100c1c', d: '#29233d', m: '#8d84b0', w: '#f6f1e9', s: '#c9bfd6', e: '#ffc94a', g: '#fff6d0', p: '#100c1c', n: '#f58ca0', t: '#f58ca0',
}

type Eyes = keyof typeof EYES
type Point = readonly [x: number, y: number]

/** How the cat looks for one moment. */
export interface Pose {
  readonly kind?: 'sit' | 'stretch' | 'sleep'
  readonly eyes?: Eyes
  readonly mouth?: 'yawn' | 'tongue' | 'talk'
  readonly breath?: boolean
  readonly tail?: number
  readonly drop?: number
  readonly turn?: number
  readonly ear?: boolean
  readonly blush?: boolean
  readonly paw?: number
  /** With a laptop: 0 for both paws down, 1 or 2 for the one that is lifted. */
  readonly typing?: number
  readonly heart?: number
  readonly reach?: number
  readonly lift?: number
  readonly twitch?: number
  readonly zed?: number
}

/** A picture of letters, each of which stands for a colour. A space is see-through. */
export class Picture {
  readonly cells: string[] = Array<string>(WIDTH * HEIGHT).fill(' ')

  dot(x: number, y: number, ink: string): void {
    if (x >= 0 && y >= 0 && x < WIDTH && y < HEIGHT) this.cells[y * WIDTH + x] = ink
  }

  rect(x: number, y: number, width: number, height: number, ink: string): void {
    for (let row = y; row < y + height; row++) for (let column = x; column < x + width; column++) this.dot(column, row, ink)
  }

  art(x: number, y: number, rows: readonly string[], repaint: Readonly<Record<string, string>> = {}): void {
    rows.forEach((row, dy) => [...row].forEach((ink, dx) => {
      if (ink !== '.') this.dot(x + dx, y + dy, repaint[ink] ?? ink)
    }))
  }
}

export function draw(pose: Pose): Picture {
  const on = new Picture()
  if (pose.kind === 'stretch') stretching(on, pose)
  else if (pose.kind === 'sleep') sleeping(on, pose)
  else sitting(on, pose)
  if (pose.heart) on.art(30, 8 - pose.heart, HEART)
  if (pose.zed) {
    // NOTE: a muted violet, because the cat sleeps in front of light and dark windows.
    on.art(2 + pose.zed, 12 - pose.zed * 2, ZED, {w: 'm'})
    on.art(9, 7 - pose.zed, ['www', '.w.', 'www'], {w: 'm'})
  }
  return on
}

function curve(on: Picture, a: Point, b: Point, c: Point, d: Point, thick: number): void {
  const along = (t: number, i: 0 | 1) => Math.round((1 - t) ** 3 * a[i] + 3 * (1 - t) ** 2 * t * b[i] + 3 * (1 - t) * t * t * c[i] + t ** 3 * d[i])
  const path = Array.from({length: CURVE_STEPS}, (_, i) => i / (CURVE_STEPS - 1)).map((t): Point => [along(t, 0), along(t, 1)])
  for (const [x, y] of path) {
    on.rect(x - 1, y, thick + 2, thick, 'k')
    on.rect(x, y - 1, thick, thick + 2, 'k')
  }
  path.forEach(([x, y], step) => {
    if (step < TIP_STEPS) on.rect(x, y, thick, thick, 'd')
  })
  for (const [x, y] of path.slice(TIP_STEPS)) on.rect(x, y, thick, thick, 'w')
}

function head(on: Picture, x: number, y: number, pose: Pose, usualEyes: Eyes = 'open'): void {
  const turn = pose.turn ?? 0
  const shift = turn * 2
  on.art(x, y, pose.ear ? HEAD_FLICK : HEAD)
  on.art(x + 3 + shift, y + 5, FACE)
  const eyes = pose.eyes ?? usualEyes
  const drawn = EYES[eyes !== 'open' ? eyes : turn < 0 ? 'left' : turn > 0 ? 'right' : 'open']
  on.art(x + 3 + shift, y + 6, drawn)
  on.art(x + 11 + shift, y + 6, drawn)
  if (pose.mouth === 'yawn') on.art(x + 5 + shift, y + 9, YAWN)
  if (pose.mouth === 'tongue') on.rect(x + 8 + shift, y + 11, 1, 2, 't')
  if (pose.mouth === 'talk') on.art(x + 7 + shift, y + 10, ['kkk', 'ktk'])
  if (pose.blush) {
    on.rect(x + 1 + shift, y + 9, 2, 1, 'n')
    on.rect(x + 14 + shift, y + 9, 2, 1, 'n')
  }
  for (const [dx, dy] of [[-2, 8], [-1, 9], [0, 9], [-2, 11], [-1, 10]] as const) {
    on.dot(x + dx + Math.min(0, shift), y + dy, 's')
    on.dot(x + 16 - dx + Math.max(0, shift), y + dy, 's')
  }
}

function sitting(on: Picture, pose: Pose): void {
  const tail = pose.tail ?? 0
  const drop = pose.drop ?? 0
  const sway = Math.sin(tail)
  const isCurled = Math.cos(tail) > .3
  curve(on, [23, 26], [33, 29], [35 + sway * 2, 21], [31 + sway * 3 + (isCurled ? -2 : 0), isCurled ? 15 : 14], 3)
  on.art(BODY_X, 20, pose.breath ? BODY_IN : BODY)
  head(on, HEAD_X, 8 + drop, pose)
  if (pose.paw !== undefined) {
    // NOTE: drawn after its own leg, which it covers.
    on.rect(BODY_X + 9, 27, 3, 2, 'd')
    on.art(BODY_X + 10, 17 + drop + pose.paw, PAW)
  }
  if (pose.typing === undefined) return
  on.art(BODY_X + 1, 21, LAPTOP)
  for (const [x, paw] of [[BODY_X - 3, 1], [BODY_X + 16, 2]] as const) {
    const y = pose.typing === paw ? 24 : 26
    on.rect(x, y, 4, 4, 'k')
    on.rect(x + 1, y + 1, 2, 2, 'w')
  }
}

function lump(on: Picture, cx: number, cy: number, rx: number, ry: number): void {
  const isInside = (x: number, y: number, grow: number) => ((x - cx) / (rx + grow)) ** 2 + ((y - cy) / (ry + grow)) ** 2 <= 1
  for (let y = Math.floor(cy - ry - 2); y <= cy + ry + 2; y++) {
    for (let x = Math.floor(cx - rx - 2); x <= cx + rx + 2; x++) {
      if (isInside(x, y, 0)) on.dot(x, y, 'd')
      else if (isInside(x, y, 1)) on.dot(x, y, 'k')
    }
  }
}

function stretching(on: Picture, pose: Pose): void {
  const reach = pose.reach ?? 0
  const sway = Math.sin(pose.tail ?? 0)
  curve(on, [31, 17], [36, 12], [34 + sway * 2, 6], [30 + sway * 3, 5], 3)
  lump(on, 29, 21 - reach, 7, 6)
  lump(on, 22, 24 - reach, 8, 4)
  lump(on, 31, 26, 3, 3)
  on.art(27, 28, ['wwwww', 'wwwww'])
  const x = 11 - reach * 3
  for (const at of [x - 5, x + 5]) {
    on.rect(at - 1, 25, 11, 1, 'k')
    on.rect(at, 26, 9, 3, 'd')
    on.rect(at - 1, 26, 1, 3, 'k')
    on.rect(at, 26, 4, 3, 'w')
    on.rect(at, 29, 9, 1, 'k')
  }
  const {mouth: _, ...still} = pose
  head(on, x + 1, 10 + reach, reach > 1 ? {...pose, mouth: 'yawn'} : still, 'closed')
}

function sleeping(on: Picture, pose: Pose): void {
  const twitch = pose.twitch ?? 0
  lump(on, 24, pose.breath ? 22.5 : 23, 12, pose.breath ? 7 : 6)
  head(on, 7, 16 - (pose.lift ?? 0), pose, 'closed')
  curve(on, [34, 25], [37, 30], [26, 28], [19 + twitch, 27 - twitch * 2], 3)
}
