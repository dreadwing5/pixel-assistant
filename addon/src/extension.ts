import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js'
import {Assistant} from './Assistant.js'

export default class PixelAssistant extends Extension {
  #assistant: Assistant | null = null

  override enable(): void {
    this.#assistant = new Assistant(this.getSettings())
  }

  override disable(): void {
    this.#assistant?.destroy()
    this.#assistant = null
  }
}
