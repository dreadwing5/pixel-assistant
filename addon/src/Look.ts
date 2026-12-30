/** The colours of a theme, the same as in the other Pixel apps. Page is the panel, line its edge, chip a raised part and bar the accent. */
export interface Look {
  readonly page: string
  readonly line: string
  readonly chip: string
  readonly ink: string
  readonly mid: string
  readonly bar: string
}

const DUSK: Look = {page: '#fffefa', line: '#e8e6e2', chip: '#f1efea', ink: '#242329', mid: '#64636b', bar: '#b4532f'}
const LOFI: Look = {page: '#2a1c1f', line: '#4b3539', chip: '#39272a', ink: '#f6e7d3', mid: '#c8ad9a', bar: '#eda766'}

export const lookOf = (theme: string): Look => theme === 'lofi' ? LOFI : DUSK
