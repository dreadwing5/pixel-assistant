import Clutter from 'gi://Clutter'
import Pango from 'gi://Pango'
import St from 'gi://St'
import type {Look} from './Look.js'
import type {Question, Speech} from './messages.js'

const WIDTH = 340
const DETAIL_HEIGHT = 180

/** The writing next to the cat: what was heard, what the cat says, and what needs a click. */
export class Bubble {
  readonly actor = column({style_class: 'pixel-assistant-bubble', reactive: true, width: WIDTH, visible: false})
  readonly #heard = label('pixel-assistant-heard')
  readonly #said = label('pixel-assistant-said')
  readonly #questions = column({style_class: 'pixel-assistant-questions'})
  readonly #cards = new Map<number, St.Widget>()
  readonly #answer: (question: number, isAllowed: boolean) => void
  #look: Look

  constructor(look: Look, answer: (question: number, isAllowed: boolean) => void) {
    this.#look = look
    this.#answer = answer
    for (const part of [this.#heard, this.#said, this.#questions]) this.actor.add_child(part)
    this.use(look)
  }

  /** It must stay while there is something to answer. */
  get isNeeded(): boolean {
    return this.#cards.size > 0
  }

  use(look: Look): void {
    this.#look = look
    this.actor.style = `background-color: ${look.page}; border-color: ${look.line}; box-shadow: 4px 4px 0 0 ${look.line};`
    this.#heard.style = `color: ${look.mid};`
    this.#said.style = `color: ${look.ink};`
  }

  say({text, byUser}: Speech): void {
    if (byUser) this.#write(this.#said, '')
    this.#write(byUser ? this.#heard : this.#said, text)
  }

  note(text: string): void {
    this.#write(this.#heard, '')
    this.#write(this.#said, text)
  }

  ask({id, session, title, detail}: Question): void {
    const {ink, mid, chip, bar, page} = this.#look
    const card = column({style_class: 'pixel-assistant-question'})
    const about = label('pixel-assistant-session', session)
    about.style = `color: ${mid};`
    const heading = label('pixel-assistant-title', title)
    heading.style = `color: ${bar};`
    const text = label('pixel-assistant-detail', detail)
    text.style = `color: ${ink};`
    text.clutter_text.set_line_wrap_mode(Pango.WrapMode.WORD_CHAR as number)
    // NOTE: the whole of it can be read by scrolling, as nobody should allow what they cannot see.
    const scroll = new St.ScrollView({style: `background-color: ${chip}; max-height: ${DETAIL_HEIGHT}px;`, style_class: 'pixel-assistant-scroll', overlay_scrollbars: false})
    const inside = column({})
    inside.add_child(text)
    scroll.add_child(inside)
    const buttons = new St.BoxLayout({style_class: 'pixel-assistant-buttons', x_align: Clutter.ActorAlign.END, x_expand: true})
    buttons.add_child(this.#button('Don’t allow', `background-color: ${chip}; color: ${ink};`, () => this.#answer(id, false)))
    buttons.add_child(this.#button('Allow', `background-color: ${bar}; color: ${page};`, () => this.#answer(id, true)))
    for (const part of [about, heading, scroll, buttons]) card.add_child(part)
    this.#cards.set(id, card)
    this.#questions.add_child(card)
  }

  settle(id: number): void {
    this.#cards.get(id)?.destroy()
    this.#cards.delete(id)
  }

  clear(): void {
    for (const id of [...this.#cards.keys()]) this.settle(id)
    this.note('')
  }

  #write(where: St.Label, text: string): void {
    where.text = text
    where.visible = text !== ''
  }

  #button(name: string, style: string, click: () => void): St.Button {
    const button = new St.Button({label: name, style, style_class: 'pixel-assistant-button', can_focus: true})
    button.connect('clicked', click)
    return button
  }
}

/** Things below each other. It must be told that text gets taller when it wraps. */
const column = (look: Partial<St.BoxLayout.ConstructorProps>): St.BoxLayout =>
  new St.BoxLayout({vertical: true, request_mode: Clutter.RequestMode.HEIGHT_FOR_WIDTH, ...look})

function label(style_class: string, text = ''): St.Label {
  const made = new St.Label({style_class, text, visible: text !== '', x_expand: true})
  made.clutter_text.line_wrap = true
  made.clutter_text.set_ellipsize(Pango.EllipsizeMode.NONE as number)
  return made
}
