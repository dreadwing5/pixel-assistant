import Gio from 'gi://Gio'
import GLib from 'gi://GLib'
import Meta from 'gi://Meta'
import Shell from 'gi://Shell'
import St from 'gi://St'
import * as Main from 'resource:///org/gnome/shell/ui/main.js'
import * as PanelMenu from 'resource:///org/gnome/shell/ui/panelMenu.js'
import type {PopupMenu} from 'resource:///org/gnome/shell/ui/popupMenu.js'
import {AssistantMenu} from './AssistantMenu.js'
import {Bubble} from './Bubble.js'
import {CatActor} from './CatActor.js'
import {Engine} from './Engine.js'
import {lookOf} from './Look.js'
import {ASLEEP} from './messages.js'
import type {Message, State} from './messages.js'

const READING_SECONDS = 8
const GAP = 10
const MISSING = 'The assistant itself is not installed yet. Run install.sh from its folder.'
/** The settings that the engine needs to know. */
const FOR_ENGINE = ['voice', 'worker', 'claude-model', 'codex-model', 'local-model', 'local-url', 'host', 'folder'] as const

const CAT_ICON = new Gio.FileIcon({file: Gio.File.new_for_uri(import.meta.url).resolve_relative_path('../icons/cat-symbolic.svg')})

type MenuSignals = {'open-state-changed': [isOpen: boolean]}

/** The cat, its writing and its place in the top bar, and the engine behind them. */
export class Assistant {
  readonly #settings: Gio.Settings
  readonly #engine: Engine
  readonly #cat: CatActor
  readonly #bubble: Bubble
  readonly #button = new PanelMenu.Button(.5, 'Pixel Assistant')
  readonly #microphone = new St.Icon({icon_name: 'audio-input-microphone-symbolic', style_class: 'system-status-icon pixel-assistant-on', visible: false})
  readonly #menu: AssistantMenu
  readonly #changed: number[]
  readonly #monitors: number
  #state: State = ASLEEP
  #hiding = 0

  constructor(settings: Gio.Settings) {
    this.#settings = settings
    this.#engine = new Engine({onMessage: message => this.#onMessage(message), onEnd: problem => this.#onEnd(problem)})
    this.#cat = new CatActor({
      onClick: () => this.#onClick(),
      onMenu: () => this.#button.menu.toggle(),
      onDrag: (x, y) => this.#moveTo(x, y),
      onDrop: () => this.#remember(),
    })
    this.#bubble = new Bubble(lookOf(settings.get_string('theme')), (question, isAllowed) => this.#engine.send(isAllowed ? 'allow' : 'refuse', question))
    this.#bubble.actor.connect('notify::hover', () => this.#hideLater())
    this.#bubble.actor.track_hover = true
    Main.layoutManager.addTopChrome(this.#bubble.actor)
    Main.layoutManager.addTopChrome(this.#cat.actor)

    const icons = new St.BoxLayout({style_class: 'panel-status-menu-box'})
    icons.add_child(new St.Icon({gicon: CAT_ICON, style_class: 'system-status-icon'}))
    icons.add_child(this.#microphone)
    this.#button.add_child(icons)
    const assistant = this
    const menu = this.#button.menu as PopupMenu<MenuSignals>
    this.#menu = new AssistantMenu(menu, settings, {
      get state() {
        return assistant.#state
      },
      listen: isOn => this.#listen(isOn),
      ask: request => this.#ask(request),
      newSession: () => this.#send('new'),
      choose: session => this.#send('choose', session),
      end: session => this.#send('end', session),
    })
    menu.connect('open-state-changed', (_menu, isOpen) => {
      if (isOpen) this.#menu.fill()
      return undefined
    })
    Main.panel.addToStatusArea('pixel-assistant', this.#button, 1, 'right')

    this.#changed = [
      ...FOR_ENGINE.map(key => settings.connect(`changed::${key}`, () => this.#tellSettings())),
      settings.connect('changed::theme', () => this.#bubble.use(lookOf(settings.get_string('theme')))),
      settings.connect('changed::show-cat', () => this.#show()),
    ]
    this.#monitors = Main.layoutManager.connect('monitors-changed', () => this.#place())
    Main.wm.addKeybinding('call', settings, Meta.KeyBindingFlags.IGNORE_AUTOREPEAT, Shell.ActionMode.NORMAL | Shell.ActionMode.OVERVIEW,
      () => this.#listen(!this.#state.isListening))
    this.#show()
    this.#place()
  }

  destroy(): void {
    Main.wm.removeKeybinding('call')
    Main.layoutManager.disconnect(this.#monitors)
    for (const id of this.#changed) this.#settings.disconnect(id)
    this.#stopHiding()
    this.#engine.destroy()
    this.#cat.destroy()
    this.#bubble.actor.destroy()
    this.#button.destroy()
  }

  #onClick(): void {
    if (this.#state.mood === 'talking') return this.#engine.send('hush')
    this.#cat.pet()
    this.#listen(!this.#state.isListening)
  }

  #listen(isOn: boolean): void {
    this.#send('listen', isOn)
  }

  #ask(request: string): void {
    this.#bubble.say({text: request, byUser: true, isFinal: true})
    this.#showBubble()
    this.#send('ask', request)
  }

  /** Starts the engine when it is needed for the first time. */
  #send(type: string, value?: unknown): void {
    if (!this.#engine.isRunning) {
      if (!this.#engine.start()) return this.#note(MISSING)
      this.#tellSettings()
    }
    this.#engine.send(type, value)
  }

  #tellSettings(): void {
    const text = (key: typeof FOR_ENGINE[number]) => this.#settings.get_string(key)
    const worker = text('worker')
    this.#engine.send('settings', {
      voice: text('voice'), worker, url: text('local-url'), host: worker === 'local' ? '' : text('host'), folder: text('folder'),
      model: this.#settings.get_string(`${worker}-model`),
    })
  }

  #onMessage(message: Message): void {
    switch (message.type) {
      case 'state':
        this.#state = message.value
        this.#cat.mood = message.value.mood
        this.#microphone.visible = message.value.isListening
        this.#hideLater()
        break
      case 'said':
        this.#bubble.say(message.value)
        this.#showBubble()
        break
      case 'question':
        this.#bubble.ask(message.value)
        this.#showBubble()
        break
      case 'settled':
        this.#bubble.settle(message.value.id)
        this.#place()
        this.#hideLater()
        break
      default:
        this.#note(message.value.text)
    }
  }

  #onEnd(problem: string): void {
    this.#onMessage({type: 'state', value: ASLEEP})
    this.#bubble.clear()
    this.#note(problem)
  }

  #note(text: string): void {
    this.#bubble.note(text)
    this.#showBubble()
  }

  #showBubble(): void {
    this.#bubble.actor.show()
    this.#place()
    this.#hideLater()
  }

  /** The writing goes when it has been read, but not while something is going on or needs a click. */
  #hideLater(): void {
    this.#stopHiding()
    const isBusy = this.#state.mood !== 'idle' && this.#state.mood !== 'listening'
    if (!this.#bubble.actor.visible || this.#bubble.isNeeded || this.#bubble.actor.hover || isBusy) return
    this.#hiding = GLib.timeout_add_seconds(GLib.PRIORITY_DEFAULT, READING_SECONDS, () => {
      this.#hiding = 0
      this.#bubble.actor.hide()
      return GLib.SOURCE_REMOVE
    })
  }

  #stopHiding(): void {
    if (this.#hiding) GLib.source_remove(this.#hiding)
    this.#hiding = 0
  }

  #show(): void {
    this.#cat.actor.visible = this.#settings.get_boolean('show-cat')
    this.#place()
  }

  /** The part of the screen that the cat can sit in. */
  #area() {
    return Main.layoutManager.getWorkAreaForMonitor(Main.layoutManager.primaryIndex)
  }

  #place(): void {
    if (!Main.layoutManager.primaryMonitor) return
    const {x, y, width, height} = this.#area()
    const [across, down] = this.#settings.get_value('cat-place').deepUnpack() as [number, number]
    const {actor} = this.#cat
    this.#moveTo(x + across * (width - actor.width), y + down * (height - actor.height))
  }

  #moveTo(left: number, top: number): void {
    const {x, y, width, height} = this.#area()
    const {actor} = this.#cat
    const within = (at: number, from: number, room: number) => Math.round(Math.max(from, Math.min(at, from + Math.max(0, room))))
    actor.set_position(within(left, x, width - actor.width), within(top, y, height - actor.height))
    const bubble = this.#bubble.actor
    if (!bubble.visible) return
    const [, tall] = bubble.get_preferred_height(bubble.width)
    const isAbove = actor.y - tall - GAP >= y
    bubble.set_position(within(actor.x + actor.width - bubble.width, x + GAP, width - bubble.width - 2 * GAP),
      within(isAbove ? actor.y - tall - GAP : actor.y + actor.height + GAP, y + GAP, height - tall - 2 * GAP))
  }

  #remember(): void {
    const {x, y, width, height} = this.#area()
    const {actor} = this.#cat
    const share = (at: number, room: number) => room > 0 ? Math.max(0, Math.min(1, at / room)) : 1
    this.#settings.set_value('cat-place', new GLib.Variant('(dd)', [share(actor.x - x, width - actor.width), share(actor.y - y, height - actor.height)]))
  }
}
