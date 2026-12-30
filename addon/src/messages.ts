/** What the engine tells. `docs/development.md` explains each message. */
export type Mood = 'idle' | 'waking' | 'listening' | 'working' | 'talking' | 'asking'

export interface SessionInfo {
  readonly id: number
  readonly name: string
  readonly isBusy: boolean
}

export interface State {
  readonly mood: Mood
  readonly isListening: boolean
  readonly current: number
  readonly sessions: readonly SessionInfo[]
}

export interface Speech {
  readonly text: string
  readonly byUser: boolean
  readonly isFinal: boolean
}

export interface Question {
  readonly id: number
  readonly session: string
  readonly title: string
  readonly detail: string
}

export type Message =
  | {readonly type: 'state', readonly value: State}
  | {readonly type: 'said', readonly value: Speech}
  | {readonly type: 'question', readonly value: Question}
  | {readonly type: 'settled', readonly value: {readonly id: number}}
  | {readonly type: 'preparing' | 'problem', readonly value: {readonly text: string}}

export const ASLEEP: State = {mood: 'idle', isListening: false, current: 0, sessions: []}
