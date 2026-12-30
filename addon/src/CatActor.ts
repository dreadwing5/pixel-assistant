import Clutter from 'gi://Clutter'
import GLib from 'gi://GLib'
import St from 'gi://St'
import {CatMind, TICKS_PER_SECOND} from './CatMind.js'
import {draw, HEIGHT, INK, WIDTH} from './catDrawing.js'
import type {Mood} from './messages.js'

/** The size on the screen of one of the cat's own pixels. */
const DOT = 3
const DRAG_FROM = 8

const COLOURS = Object.entries(INK).map(([ink, hex]) => [ink, ...[1, 3, 5].map(at => parseInt(hex.slice(at, at + 2), 16) / 255)] as [string, number, number, number])

/** The part of GJS's Cairo that is used here, which the published types leave out. */
interface Brush {
  setAntialias(mode: number): void
  scale(x: number, y: number): void
  setSourceRGBA(red: number, green: number, blue: number, alpha: number): void
  rectangle(x: number, y: number, width: number, height: number): void
  fill(): void
  $dispose(): void
}

/** Cairo's own number for it. */
const NO_SMOOTHING = 1

/** What can be done with the cat. */
export interface Owner {
  onClick(): void
  onMenu(): void
  onDrag(x: number, y: number): void
  onDrop(): void
}

/** The cat on the screen. A click calls it, a drag moves it and a right click opens the menu. */
export class CatActor {
  readonly actor = new St.DrawingArea({
    width: WIDTH * DOT, height: HEIGHT * DOT, reactive: true, track_hover: true, can_focus: false, accessible_name: 'Pixel Assistant',
  })
  readonly #owner: Owner
  readonly #mind = new CatMind()
  #picture = ''
  #timer = 0
  #grab: Clutter.Grab | null = null
  #from: {x: number, y: number, left: number, top: number} | null = null
  #isDragged = false
  mood: Mood = 'idle'

  constructor(owner: Owner) {
    this.#owner = owner
    this.actor.connect('repaint', () => this.#paint())
    this.actor.connect('event', (_actor: Clutter.Actor, event: Clutter.Event) => this.#onEvent(event))
    this.actor.connect('notify::mapped', () => this.#sync())
  }

  pet(): void {
    this.#mind.pet()
  }

  destroy(): void {
    this.#release()
    if (this.#timer) GLib.source_remove(this.#timer)
    this.#timer = 0
    this.actor.destroy()
  }

  /** Moves only while it can be seen. */
  #sync(): void {
    if (this.actor.mapped === !!this.#timer) return
    if (this.#timer) {
      GLib.source_remove(this.#timer)
      this.#timer = 0
      return
    }
    this.#step()
    this.#timer = GLib.timeout_add(GLib.PRIORITY_DEFAULT_IDLE, 1000 / TICKS_PER_SECOND, () => {
      this.#step()
      return GLib.SOURCE_CONTINUE
    })
  }

  #step(): void {
    const next = draw(this.#mind.step(this.mood)).cells.join('')
    if (next === this.#picture) return
    this.#picture = next
    this.actor.queue_repaint()
  }

  #paint(): void {
    const on = this.actor.get_context() as unknown as Brush
    on.setAntialias(NO_SMOOTHING)
    const [width] = this.actor.get_surface_size()
    on.scale(width / WIDTH, width / WIDTH)
    for (const [ink, red, green, blue] of COLOURS) {
      on.setSourceRGBA(red, green, blue, 1)
      for (let at = this.#picture.indexOf(ink); at >= 0; at = this.#picture.indexOf(ink, at + 1)) on.rectangle(at % WIDTH, Math.floor(at / WIDTH), 1, 1)
      on.fill()
    }
    on.$dispose()
  }

  #onEvent(event: Clutter.Event): boolean {
    switch (event.type()) {
      case Clutter.EventType.BUTTON_PRESS:
        if (event.get_button() === Clutter.BUTTON_SECONDARY) this.#owner.onMenu()
        else if (event.get_button() === Clutter.BUTTON_PRIMARY) this.#press(event)
        return Clutter.EVENT_STOP
      case Clutter.EventType.MOTION:
        return this.#drag(event)
      case Clutter.EventType.BUTTON_RELEASE:
        if (!this.#from) return Clutter.EVENT_PROPAGATE
        this.#release()
        if (this.#isDragged) this.#owner.onDrop()
        else this.#owner.onClick()
        return Clutter.EVENT_STOP
      default:
        return Clutter.EVENT_PROPAGATE
    }
  }

  #press(event: Clutter.Event): void {
    const [x, y] = event.get_coords()
    const [left, top] = this.actor.get_transformed_position()
    this.#from = {x, y, left, top}
    this.#isDragged = false
    this.#grab ??= (global.stage as Clutter.Stage).grab(this.actor)
  }

  #drag(event: Clutter.Event): boolean {
    if (!this.#from) return Clutter.EVENT_PROPAGATE
    const [x, y] = event.get_coords()
    const {x: startX, y: startY, left, top} = this.#from
    if (!this.#isDragged && Math.hypot(x - startX, y - startY) < DRAG_FROM) return Clutter.EVENT_STOP
    this.#isDragged = true
    this.#owner.onDrag(left + x - startX, top + y - startY)
    return Clutter.EVENT_STOP
  }

  #release(): void {
    this.#from = null
    this.#grab?.dismiss()
    this.#grab = null
  }
}
