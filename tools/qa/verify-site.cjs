const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const vm = require('node:vm')
const campaign = require('../../Game/Assets/Resources/Content/island.json')

process.chdir(path.resolve(__dirname, '../..'))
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
}
for (const file of ['site/index.html', 'site/play/index.html']) {
  const html = fs.readFileSync(file, 'utf8')
  for (const [,url] of html.matchAll(/(?:src|srcset|href|poster)="([^"]+)"/gi)) {
    if (/^(?:https:|#)/.test(url)) continue
    const relative = url.split(/[?#]/)[0]
    assert(fs.existsSync(path.resolve(path.dirname(file), relative)), url)
  }
}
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
console.log('Verified the marketing site, chapter links and', count, 'streaming assets')
