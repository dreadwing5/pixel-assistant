import type {Pose} from './catDrawing.js'
import type {Mood} from './messages.js'

export const TICKS_PER_SECOND = 10
const QUIET_THINGS_FIRST = 3
const CHANCE_OF_SOMETHING_BIG = .6
const PAWS = [1, 0, 2, 0] as const
/** Open or closed on each tick, uneven so that it looks like speech. */
const LIPS = [1, 1, 0, 1, 0, 0, 1, 1, 0, 1, 1, 0] as const

const BIG = ['lick', 'stretch', 'yawn', 'sleep'] as const
const SMALL = ['blink', 'slowBlink', 'ear', 'left', 'right'] as const
type Action = typeof BIG[number] | typeof SMALL[number] | 'rest' | 'happy'

const hold = (count: number, pose: Pose): Pose[] => Array<Pose>(count).fill(pose)
const repeat = (count: number, make: (i: number) => readonly Pose[]): Pose[] => Array.from({length: count}, (_, i) => make(i)).flat()

const HALF: Pose = {eyes: 'half'}
const CLOSED: Pose = {eyes: 'closed'}
const EAR: Pose = {ear: true}

const asleep = (i: number): Pose => ({
  kind: 'sleep', breath: i % 32 < 16, zed: 1 + Math.floor(i / 8) % 3, ear: i % 47 > 42, twitch: i % 61 <= 48 ? 0 : i % 4 < 2 ? 1 : 2,
})

const stretch = (reach: number): Pose => ({kind: 'stretch', reach})

/** What the cat does, one tick at a time. Nothing here draws. */
export class CatMind {
  readonly #random: () => number
  #bag: Action[] = []
  #action: Action = 'rest'
  #frames: readonly Pose[]
  #at = 0
  #ticks = 0
  #sinceBig = 0

  constructor(random: () => number = Math.random) {
    this.#random = random
    this.#frames = this.#script('rest')
  }

  pet(): void {
    this.#start('happy')
  }

  /** The next moment. Only an idle cat pleases itself. */
  step(mood: Mood): Pose {
    this.#ticks++
    const alive = {breath: this.#ticks % 30 < 14, tail: this.#ticks / 8}
    const isPleased = this.#action === 'happy' && this.#at + 1 < this.#frames.length
    if (mood !== 'idle' && !isPleased) {
      if (this.#action !== 'rest') this.#start('rest')
      return {...alive, ...this.#busy(mood)}
    }
    if (++this.#at >= this.#frames.length) this.#start(this.#choose())
    return {...alive, ...this.#frames[this.#at]}
  }

  #busy(mood: Mood): Pose {
    const isBlinking = this.#ticks % 37 < 2
    switch (mood) {
      case 'working': return {typing: PAWS[Math.floor(this.#ticks / 2) % PAWS.length] ?? 0}
      case 'talking': return {...isBlinking ? CLOSED : {}, ...LIPS[this.#ticks % LIPS.length] ? {mouth: 'talk'} : {}}
      case 'asking': return {eyes: isBlinking ? 'closed' : 'up', paw: this.#ticks % 10 < 5 ? 0 : 1}
      case 'waking': return HALF
      default: return {eyes: isBlinking ? 'closed' : 'up', ear: this.#ticks % 41 < 3}
    }
  }

  /** Things are shuffled, with quiet ones in between, so that it never looks like a loop. A cat that was petted washes itself. */
  #choose(): Action {
    if (this.#action === 'happy') return 'lick'
    if (this.#action !== 'rest') return 'rest'
    if (this.#sinceBig++ < QUIET_THINGS_FIRST || this.#random() >= CHANCE_OF_SOMETHING_BIG) return SMALL[this.#upTo(SMALL.length)] ?? 'blink'
    if (!this.#bag.length) this.#bag = [...BIG].sort(() => this.#random() - .5)
    this.#sinceBig = 0
    return this.#bag.pop() ?? 'rest'
  }

  #upTo(count: number): number {
    return Math.floor(this.#random() * count)
  }

  #start(next: Action): void {
    this.#action = next
    this.#at = 0
    this.#frames = this.#script(next)
  }

  #script(action: Action): Pose[] {
    switch (action) {
      case 'blink': return [...hold(1, HALF), ...hold(2, CLOSED), ...hold(1, HALF)]
      case 'slowBlink': return [...hold(3, HALF), ...hold(8, CLOSED), ...hold(3, HALF)]
      case 'ear': return [...hold(2, EAR), ...hold(2, {}), ...hold(2, EAR)]
      case 'left': return hold(18, {turn: -1})
      case 'right': return hold(18, {turn: 1})
      case 'lick': return [
        ...hold(3, {...HALF, paw: 3}),
        ...repeat(6, () => [...hold(3, {...CLOSED, paw: 1, drop: 1, mouth: 'tongue'}), ...hold(3, {...CLOSED, paw: 0})]),
        ...hold(3, {...HALF, paw: 3}),
      ]
      case 'stretch': return [...hold(4, stretch(0)), ...hold(4, stretch(1)), ...hold(16, stretch(2)), ...hold(5, stretch(1)), ...hold(4, {...stretch(0), ...HALF})]
      case 'yawn': return [...hold(4, HALF), ...hold(14, {...CLOSED, mouth: 'yawn'}), ...hold(4, CLOSED), ...hold(4, HALF)]
      case 'sleep': return [
        ...hold(6, {...CLOSED, drop: 1}),
        ...repeat(110 + this.#upTo(80), i => [asleep(i)]),
        ...hold(8, {kind: 'sleep', eyes: 'half', lift: 1}),
        ...hold(12, {kind: 'sleep', eyes: 'open', lift: 2}),
      ]
      case 'happy': return repeat(20, i => [{eyes: 'happy', blush: true, heart: Math.min(6, 1 + Math.floor(i / 2))}])
      default: return hold(25 + this.#upTo(30), {})
    }
  }
}
