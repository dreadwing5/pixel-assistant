import assert from 'node:assert/strict'
import test from 'node:test'
import {CatMind} from '../dist/CatMind.js'
import {draw, HEIGHT, INK, WIDTH} from '../dist/catDrawing.js'
import {sshHosts} from '../dist/sshHosts.js'

/** The same "random" numbers each time. */
const dice = () => {
  let at = 1
  return () => (at = at * 16807 % 2147483647) / 2147483647
}

test('an idle cat does many things, and each can be drawn', () => {
  const mind = new CatMind(dice())
  const seen = new Set()
  for (let i = 0; i < 20000; i++) {
    const pose = mind.step('idle')
    seen.add(pose.kind ?? pose.mouth ?? pose.eyes ?? 'rest')
    if (i % 7) continue
    const {cells} = draw(pose)
    assert.equal(cells.length, WIDTH * HEIGHT)
    assert.ok(cells.every(ink => ink === ' ' || ink in INK))
  }
  for (const thing of ['sleep', 'stretch', 'yawn', 'tongue', 'rest']) assert.ok(seen.has(thing), thing)
})

test('a mood shows at once, and typing means work', () => {
  const mind = new CatMind(dice())
  assert.notEqual(mind.step('working').typing, undefined)
  const talking = Array.from({length: 24}, () => mind.step('talking').mouth)
  assert.ok(talking.includes('talk') && talking.includes(undefined))
  assert.notEqual(mind.step('asking').paw, undefined)
  assert.equal(mind.step('idle').typing, undefined)
})

test('a cat that is petted is happy first', () => {
  const mind = new CatMind(dice())
  mind.pet()
  assert.equal(mind.step('listening').eyes, 'happy')
})

test('only computers one can work on are offered', () => {
  const config = `Host laptop desk-pc *.lan !old
  HostName 10.0.0.2
Host github.com
  User git
Host code
  User git
Host=server
  User me
Host *
  ForwardAgent no
Host -oProxyCommand=x`
  assert.deepEqual(sshHosts(config), ['laptop', 'desk-pc', 'server'])
})
