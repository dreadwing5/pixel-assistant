/**
 * The cat's drawings, the same as in Pixel PDF. k is outline, d fur, m soft fur line, w white, s white shade, e eye, g glint, p pupil,
 * n pink and t tongue.
 */
export const HEAD: readonly string[] = [
  '..k...........k..',
  '.kdk.........kdk.',
  '.kdnk.......kndk.',
  '.kdnndkkkkkdnndk.',
  '.kdddddddddddddk.',
  'kdddddddddddddddk',
  'kdddddddddddddddk',
  'kdddddddddddddddk',
  'kdddddddddddddddk',
  'kdddddddddddddddk',
  '.kdddddddddddddk.',
  '..kdddddddddddk..',
  '...kkdddddddkk...',
]

export const HEAD_FLICK: readonly string[] = ['..k..............', '.kdk.............', '.kdnk........kkk.', '.kdnndkkkkkddnnk.', ...HEAD.slice(4)]

export const FACE: readonly string[] = ['.....w.....', '.....w.....', '....www....', '.wwwwnwwww.', 'wwwwkwkwwww', '.wwwwwwwww.', '...wwwww...']

export const EYES = {
  open: ['gee', 'epe', 'epe'],
  left: ['gee', 'pee', 'pee'],
  right: ['gee', 'eep', 'eep'],
  up: ['gpe', 'epe', 'eee'],
  half: ['...', 'epe', 'epe'],
  closed: ['...', 's.s', '.s.'],
  happy: ['...', '.s.', 's.s'],
} as const satisfies Record<string, readonly string[]>

export const BODY: readonly string[] = [
  '....kdwwwwwdk....',
  '...kddwwwwwddk...',
  '..kdddwwwwwdddk..',
  '..kddddwwwddddk..',
  '.kdddkdwwwdkdddk.',
  '.kdddkddwddkdddk.',
  '.kdddkddkddkdddk.',
  '.kddkwwwkwwwkddk.',
  '..kkkwwwkwwwkkk..',
]

export const BODY_IN: readonly string[] = [
  '....kdwwwwwdk....',
  '..kdddwwwwwdddk..',
  '.kddddwwwwwddddk.',
  '.kdddddwwwdddddk.',
  '.kdddkdwwwdkdddk.',
  '.kdddkddwddkdddk.',
  '.kdddkddkddkdddk.',
  '.kddkwwwkwwwkddk.',
  '..kkkwwwkwwwkkk..',
]

export const PAW: readonly string[] = ['.kkkk..', 'kswswk.', 'kwwwwk.', '.kwwdk.', '..kmdk.', '..kmddk', '...kmdk']

export const YAWN: readonly string[] = ['.kkkkk.', 'kkkkkkk', 'kknnnkk', '.kkkkk.']

export const HEART: readonly string[] = ['.nn.nn.', 'nnnnnnn', 'nnnnnnn', '.nnnnn.', '..nnn..', '...n...']

export const LAPTOP: readonly string[] = [
  '.kkkkkkkkkkkkk.',
  '.kmmmmmmmmmmmk.',
  '.kmmmmmmmmmmmk.',
  '.kmmmmmwmmmmmk.',
  '.kmmmmmmmmmmmk.',
  '.kmmmmmmmmmmmk.',
  'kkkkkkkkkkkkkkk',
  'kssssssssssssk.',
  'kkkkkkkkkkkkkk.',
]

export const ZED: readonly string[] = ['wwww', '..w.', '.w..', 'wwww']
