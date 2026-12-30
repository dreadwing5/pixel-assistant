/** The computers that an SSH settings file names. Patterns and places for code are left out, as nobody can work there. */
export function sshHosts(config: string): string[] {
  const hosts: string[] = []
  let current: string[] = []
  for (const line of config.split('\n')) {
    const [, key = '', value = ''] = /^\s*(\w+)(?:\s*=\s*|\s+)(.*?)\s*$/.exec(line) ?? []
    if (/^(host|match)$/i.test(key)) {
      hosts.push(...current)
      current = /^host$/i.test(key) ? value.split(/\s+/).filter(host => /^[\w.][\w.-]*$/.test(host) && !/^(github|gitlab|bitbucket)\b/i.test(host)) : []
    } else if (/^user$/i.test(key) && value === 'git') current = []
  }
  return [...new Set([...hosts, ...current])]
}
