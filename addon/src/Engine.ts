import Gio from 'gi://Gio'
import GLib from 'gi://GLib'
import type {Message} from './messages.js'

const PROGRAM = 'pixel-assistant'

/** What the add-on wants to hear of the engine. */
export interface Listener {
  onMessage(message: Message): void
  onEnd(problem: string): void
}

/** The program that listens, speaks and works. It starts when it is first needed, and exchanges one JSON message per line. */
export class Engine {
  readonly #listener: Listener
  readonly #cancel = new Gio.Cancellable()
  #process: Gio.Subprocess | null = null
  #input: Gio.OutputStream | null = null

  constructor(listener: Listener) {
    this.#listener = listener
  }

  get isRunning(): boolean {
    return !!this.#process
  }

  send(type: string, value?: unknown): void {
    if (!this.#process) return
    // NOTE: a short line fits in the pipe, so writing it never waits.
    try {
      this.#input?.write_all(new TextEncoder().encode(`${JSON.stringify({type, value})}\n`), null)
    } catch {
      this.#end('The assistant stopped')
    }
  }

  /** Returns false when it is not installed. */
  start(): boolean {
    if (this.#process) return true
    const program = GLib.find_program_in_path(PROGRAM) ?? GLib.build_filenamev([GLib.get_home_dir(), '.local', 'bin', PROGRAM])
    if (!GLib.file_test(program, GLib.FileTest.IS_EXECUTABLE)) return false
    const {STDIN_PIPE, STDOUT_PIPE, STDERR_SILENCE} = Gio.SubprocessFlags
    const started = Gio.Subprocess.new([program], STDIN_PIPE | STDOUT_PIPE | STDERR_SILENCE)
    this.#process = started
    this.#input = started.get_stdin_pipe()
    const output = started.get_stdout_pipe()
    if (output) this.#read(new Gio.DataInputStream({base_stream: output}), started)
    return true
  }

  destroy(): void {
    this.#cancel.cancel()
    // NOTE: it ends by itself when nobody writes to it any more, and takes the microphone and the workers with it.
    this.#input?.close(null)
    this.#input = null
    this.#process = null
  }

  #read(lines: Gio.DataInputStream, from: Gio.Subprocess): void {
    lines.read_line_async(GLib.PRIORITY_DEFAULT, this.#cancel, (_lines, result) => {
      if (this.#cancel.is_cancelled()) return
      let line: string | null = null
      try {
        [line] = lines.read_line_finish_utf8(result)
      } catch {
        line = null
      }
      if (this.#process !== from) return
      if (line === null) return this.#end('The assistant stopped')
      this.#listener.onMessage(JSON.parse(line) as Message)
      this.#read(lines, from)
    })
  }

  #end(problem: string): void {
    this.#process = null
    this.#input = null
    this.#listener.onEnd(problem)
  }
}
