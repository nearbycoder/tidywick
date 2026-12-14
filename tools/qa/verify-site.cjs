const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const vm = require('node:vm')
const campaign = require('../../Game/Assets/Resources/Content/island.json')

process.chdir(path.resolve(__dirname, '../..'))
const siteRoot = path.resolve('site')
const checkFile = (from, url) => {
  const file = path.resolve(path.dirname(from), url.split(/[?#]/)[0])
  assert(file.startsWith(siteRoot + path.sep) || file === siteRoot, 'Path outside site: ' + url)
  const stat = fs.statSync(file)
  if (stat.isDirectory()) assert(fs.statSync(path.join(file,'index.html')).size, url)
  else assert(stat.size > 0, url)
  return file
}
const chapters = vm.runInNewContext(fs.readFileSync('site/island.js', 'utf8') + '; chapters', {})
assert.equal(chapters.length, campaign.chapters.length)
const rooms = vm.runInNewContext(fs.readFileSync('site/rooms.js', 'utf8') + '; rooms', {})
assert.equal(rooms.length, campaign.rooms.length)
for (const [i, room] of campaign.rooms.entries()) {
  const [key, title, size] = rooms[i]
  assert.equal(key, room.key)
  assert.equal(title, room.name)
  assert.equal(size, room.requests.length * 18)
  const image = i === 0 ? 'before.webp' : 'piles/' + key + '.webp'
  assert(fs.statSync('site/images/' + image).size > 38000, image)
}
for (const [i, chapter] of campaign.chapters.entries()) {
  assert.equal(chapters[i][0], chapter.key)
  assert.equal(chapters[i][1], chapter.name)
  assert(chapters[i][2].length > 15)
  assert(fs.statSync('site/images/chapters/' + chapter.key + '.webp').size > 5000)
  checkFile('site/site.js', 'images/desk/ports/' + chapter.key + '.webp')
}
const page = fs.readFileSync('site/index.html','utf8')
assert.equal((page.match(/<button type="button" aria-pressed=/g) || []).length, Math.ceil(chapters.length / 10))
const pitches = [...page.matchAll(/data-pitch="(\d+)"/g)].map(match => Number(match[1]))
assert.deepEqual(pitches, campaign.rooms.slice(0,6).map(room=>room.pitch))
for (const pitch of new Set(pitches)) checkFile('site/song.js', 'notes/' + pitch + '.mp3')
for (const file of ['site/index.html', 'site/play/index.html', 'site/privacy.html', 'site/support.html']) {
  const html = fs.readFileSync(file, 'utf8')
  for (const [,url] of html.matchAll(/(?:src|srcset|href|poster)="([^"]+)"/gi)) {
    if (url.startsWith('#')) assert(html.includes('id="' + url.slice(1) + '"'), url)
    else if (!/^(https:|mailto:)/.test(url)) {
      const target = checkFile(file, url)
      const fragment = url.split('#')[1]
      if (fragment) assert(fs.readFileSync(target,'utf8').includes('id="' + fragment + '"'), url)
    }
  }
}
for (const file of ['site/style.css','site/play/start.css','site/help.css']) {
  for (const [,url] of fs.readFileSync(file,'utf8').matchAll(/url\(['"]?([^'")]+)['"]?\)/g)) {
    if (!url.startsWith('data:')) checkFile(file,url)
  }
}
const manifestFile = 'site/play/game.webmanifest'
const manifest = JSON.parse(fs.readFileSync(manifestFile, 'utf8'))
checkFile(manifestFile, manifest.start_url)
for (const icon of manifest.icons) {
  const bytes = fs.readFileSync(checkFile(manifestFile, icon.src))
  assert.equal(bytes.readUInt32BE(0), 0x89504e47, icon.src)
  assert.equal(bytes.readUInt32BE(16) + 'x' + bytes.readUInt32BE(20), icon.sizes)
}
const loader = fs.readFileSync('site/play/play.js', 'utf8')
const project = fs.readFileSync('Game/ProjectSettings/ProjectSettings.asset', 'utf8')
const version = project.match(/^  bundleVersion: (\S+)/m)[1]
assert(loader.includes("const version = '" + version + "'"), 'Update the Web player version')
for (const [,file] of loader.matchAll(/buildFile\('(.+?)'\)/g)) checkFile('site/play/play.js', 'Build/Tidywick.' + file)
for (const [,file] of loader.matchAll(/\.src = '([^']+)'/g)) checkFile('site/play/play.js', file)
const captions = fs.readFileSync(checkFile('site/index.html','gameplay.vtt'),'utf8')
assert(captions.startsWith('WEBVTT\n'))
assert((captions.match(/ --> /g) || []).length > 5)
let count = 0
for (const [folder, items, ext] of [
  ['rooms', campaign.rooms, 'jpg'],
  ['sheets', campaign.chapters, 'png'],
  ['endings', campaign.chapters.slice(1), 'jpg']
]) {
  for (const {key} of items) {
    const file = folder + '/' + key + '.' + ext
    const game = fs.readFileSync('Game/Assets/StreamingAssets/' + file)
    const site = fs.readFileSync('site/play/StreamingAssets/' + file)
    assert(game.equals(site), file)
    count++
  }
}
console.log('Verified',version,'marketing site, chapter links, music, icons, captions and',count,'streaming assets')
