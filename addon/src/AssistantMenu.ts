import Clutter from 'gi://Clutter'
import Gio from 'gi://Gio'
import GLib from 'gi://GLib'
import St from 'gi://St'
import * as PopupMenu from 'resource:///org/gnome/shell/ui/popupMenu.js'
import type {State} from './messages.js'
import {sshHosts} from './sshHosts.js'

type Choices = readonly (readonly [value: string, name: string])[]

const VOICES: Choices = [['siwis', 'Siwis, French'], ['heart', 'Heart, American'], ['emma', 'Emma, British'], ['michael', 'Michael, American'], ['codex', 'Codex’s voice (online)']]
const WORKERS: Choices = [['claude', 'Claude Code'], ['codex', 'Codex'], ['local', 'Local model']]
const THEMES: Choices = [['dusk', 'Dusk'], ['lofi', 'Lo-fi']]
const HERE = 'This computer'

/** What the menu can ask of the assistant. */
export interface Owner {
  readonly state: State
  listen(isOn: boolean): void
  ask(request: string): void
  newSession(): void
  choose(session: number): void
  end(session: number): void
}

/** The menu in the top bar: talking, the sessions and every setting. It is made anew each time it opens. */
export class AssistantMenu {
  readonly #menu: PopupMenu.PopupMenu
  readonly #settings: Gio.Settings
  readonly #owner: Owner

  constructor(menu: PopupMenu.PopupMenu, settings: Gio.Settings, owner: Owner) {
    this.#menu = menu
    this.#settings = settings
    this.#owner = owner
    // NOTE: an empty menu does not open.
    this.fill()
  }

  fill(): void {
    this.#menu.removeAll()
    const {state} = this.#owner
    const listen = new PopupMenu.PopupSwitchMenuItem('Listen', state.isListening)
    listen.connect('toggled', (_item, isOn) => void this.#owner.listen(isOn))
    this.#menu.addMenuItem(listen)
    this.#menu.addMenuItem(this.#entry('Or type what you want', '', request => {
      if (request) this.#owner.ask(request)
      this.#menu.close(true)
    }, false))
    this.#addSessions(state)
    this.#menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem())
    this.#addWorker()
    this.#addComputer()
    this.#addChoice('Voice', 'voice', VOICES)
    this.#addChoice('Theme', 'theme', THEMES)
    const cat = new PopupMenu.PopupSwitchMenuItem('Cat on the screen', this.#settings.get_boolean('show-cat'))
    cat.connect('toggled', (_item, isOn) => void this.#settings.set_boolean('show-cat', isOn))
    this.#menu.addMenuItem(cat)
  }

  #addSessions({sessions, current}: State): void {
    this.#menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem('Sessions'))
    for (const {id, name, isBusy} of sessions) {
      const item = new PopupMenu.PopupMenuItem(isBusy ? `${name}  · working` : name)
      item.label.x_expand = true
      item.setOrnament(id === current ? PopupMenu.Ornament.CHECK : PopupMenu.Ornament.NONE)
      item.connect('activate', () => void this.#owner.choose(id))
      const end = new St.Button({
        style_class: 'pixel-assistant-end', accessible_name: `End ${name}`, can_focus: true,
        child: new St.Icon({icon_name: 'window-close-symbolic', icon_size: 14}),
      })
      end.connect('clicked', () => {
        this.#owner.end(id)
        item.destroy()
      })
      item.add_child(end)
      this.#menu.addMenuItem(item)
    }
    this.#menu.addAction('New session', () => void this.#owner.newSession())
  }

  #addWorker(): void {
    const menu = this.#addChoice('Work is done by', 'worker', WORKERS)
    const worker = this.#settings.get_string('worker')
    menu.addMenuItem(this.#setting('Model, or empty for the usual one', `${worker}-model`))
    if (worker === 'local') menu.addMenuItem(this.#setting('Address, or empty for Ollama here', 'local-url'))
  }

  #addComputer(): void {
    const menu = this.#addChoice('Works on', 'host', [['', HERE], ...hostsHere().map(host => [host, host] as const)])
    menu.addMenuItem(this.#setting('Folder, or empty for the home folder', 'folder'))
  }

  #addChoice(title: string, key: string, choices: Choices): PopupMenu.PopupSubMenu {
    const chosen = this.#settings.get_string(key)
    const name = choices.find(([value]) => value === chosen)?.[1] ?? chosen
    const item = new PopupMenu.PopupSubMenuMenuItem(`${title}:  ${name}`)
    for (const [value, text] of choices) {
      const choice = new PopupMenu.PopupMenuItem(text)
      choice.setOrnament(value === chosen ? PopupMenu.Ornament.CHECK : PopupMenu.Ornament.NONE)
      choice.connect('activate', () => void this.#settings.set_string(key, value))
      item.menu.addMenuItem(choice)
    }
    this.#menu.addMenuItem(item)
    return item.menu
  }

  #setting(hint: string, key: string): PopupMenu.PopupBaseMenuItem {
    return this.#entry(hint, this.#settings.get_string(key), text => void this.#settings.set_string(key, text), true)
  }

  /** A line to write in. It counts on Enter, and for a setting also when the user goes on to something else. */
  #entry(hint: string, text: string, use: (text: string) => void, isSetting: boolean): PopupMenu.PopupBaseMenuItem {
    const item = new PopupMenu.PopupBaseMenuItem({activate: false, hover: false, can_focus: false})
    const entry = new St.Entry({hint_text: hint, text, can_focus: true, x_expand: true, style_class: 'pixel-assistant-entry'})
    const finish = () => use(entry.text.trim())
    entry.clutter_text.connect('activate', finish)
    if (isSetting) entry.clutter_text.connect('key-focus-out', finish)
    item.connect('key-focus-in', () => entry.grab_key_focus())
    item.add_child(entry)
    item.track_hover = false
    entry.x_align = Clutter.ActorAlign.FILL
    return item
  }
}

function hostsHere(): string[] {
  try {
    const [, bytes] = GLib.file_get_contents(GLib.build_filenamev([GLib.get_home_dir(), '.ssh', 'config']))
    return sshHosts(new TextDecoder().decode(bytes))
  } catch {
    return []
  }
}
