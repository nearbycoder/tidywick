// Drive the shipped player using real browser input. There are no test-only
// commands in the player. Its accessibility text reports the resulting state.
const assert = require('node:assert/strict')
const path = require('node:path')
const fs = require('node:fs')
const { chromium } = require('playwright-core')

const root = path.resolve(__dirname, '../..')
const site = path.join(root, 'site')
const args = process.argv.slice(2)
const live = args.includes('--live')
const phone = !args.includes('--desktop')
const base = live ? 'https://nearbycoder.github.io/tidywick/' : 'https://tidywick.test/tidywick/'
const option = (name, fallback) => Number(args.find(arg => arg.startsWith('--' + name + '='))?.split('=')[1] ?? fallback)
const campaign = require('../../Game/Assets/Resources/Content/island.json')
const routes = require('../../.work/routes.json').rooms
const chapter = option('chapter', 1)
const start = (chapter - 1) * 6
const count = option('rooms', args.includes('--all') ? routes.length - start : 1)
assert.deepEqual(routes.map(r => r.key), campaign.rooms.map(r => r.key), 'Run tools/build.sh touch again')
assert(Number.isInteger(chapter) && start >= 0 && Number.isInteger(count) && count > 0 && start + count <= routes.length)
const width = phone ? 390 : 1400
const height = phone ? 844 : 900
const scale = phone ? width / 1000 : height / 1330
const left = (width / scale - (phone ? 1000 : 1640)) / 2
const top = (height / scale - (phone ? 1850 : 1250)) / 2
const roomY = top + (phone ? 315 : 0)

async function play(browser) {
  const page = await browser.newPage({
    viewport: {width, height}, isMobile: phone, hasTouch: phone, deviceScaleFactor: 1
  })
  const errors = []
  page.on('pageerror', e => errors.push(e.message))
  page.on('response', r => { if (r.status() >= 400) errors.push(r.status() + ' ' + r.url()) })
  page.on('console', m => {
    if (/Unhandled|Exception|abort\(|error CS/i.test(m.text())) errors.push(m.text().slice(0, 300))
  })
  if (!live) {
    await page.route('https://tidywick.test/**', async route => {
      const pathname = decodeURIComponent(new URL(route.request().url()).pathname)
      const file = path.resolve(site, pathname.replace(/^\/tidywick\//, ''), pathname.endsWith('/') ? 'index.html' : '')
      if (!file.startsWith(site + path.sep) || !fs.existsSync(file)) {
        return route.fulfill({status: 404, body: 'Missing staged game file'})
      }
      return route.fulfill({path: file})
    })
  }
  const state = () => page.locator('#unity').evaluate(canvas => ({ ...canvas.dataset }))
  const expectView = (view, key) => page.waitForFunction(([view, key]) => {
    const d = document.querySelector('#unity')?.dataset
    return d?.view === view && (!key || d.room === key)
  }, [view, key], { timeout: 90000 })
  const press = (x, y) => phone ? page.touchscreen.tap(x, y) : page.mouse.click(x, y)
  const center = (x, y) => press(width / 2 + x * scale, height / 2 + y * scale)
  function point({x, y, slot}) {
    if (slot < 0) return [scale * (left + x), scale * (roomY + y)]
    if (phone) return [scale * (left + 500 + 124 * (slot - 2)), scale * (roomY + 1498)]
    return [scale * (left + 1350 + 104 * (slot - 2)), scale * (top + 803)]
  }
  const checkMove = async step => {
    await page.waitForFunction(({packed, spare}) => {
      const d = document.querySelector('#unity').dataset
      return Number(d.packed) === packed && Number(d.basket) === spare
    }, step, {timeout: 15000})
  }
  const proof = async key => {
    if (args.includes('--pictures')) {
      await page.waitForTimeout(350)
      await page.screenshot({path: path.join(root, '.work', 'browser', key + '.jpg'), quality: 90})
    }
  }
  try {
    await page.goto(base + 'play/?play=1&chapter=' + chapter)
    await page.locator('#loading').waitFor({state:'hidden', timeout:90000})
    for (let i = start; i < start + count; i++) {
      const {key, taps} = routes[i]
      await expectView('Intro', key)
      await center(phone ? 0 : 313, phone ? 460 : 261)
      await expectView('Game', key)
      const total = Number((await state()).total)
      assert.equal(total, campaign.rooms[i].requests.length * 18)
      await proof(key + '-pile')
      if (i === start) {
        await press(...point(taps[0]))
        await checkMove(taps[0])
        if (phone) await press(scale * (left + 87), scale * (roomY + 1479))
        else await page.keyboard.press('u')
        await checkMove({packed: 0, spare: 0})
      }
      for (const [index, step] of taps.entries()) {
        await press(...point(step))
        try { await checkMove(step) } catch (e) {
          console.error('Unexpected move', key, index, step, await state())
          throw e
        }
        if (index === 34 && i === start) {
          await page.waitForTimeout(500)
          await page.reload()
          await expectView('Game', key)
          await page.locator('#loading').waitFor({state:'hidden', timeout:90000})
          await checkMove(step)
        }
      }
      await expectView('Clear', key)
      await proof(key + '-star')
      await press(scale * (left + 500), scale * (roomY + 744))
      await expectView('Found', key)
      await center(phone ? 150 : 460, phone ? 464 : 265)
      if (i % 6 === 5) {
        await expectView('Finale')
        await proof(key + '-end')
        if (i + 1 < start + count) {
          if (phone) await press(width / 2 + 197 * scale, Math.min(height - 877 * scale, height * .519) + 663 * scale)
          else await press((Math.max(62, width / scale * .043) + 590) * scale, height - 188 * scale)
        }
      } else {
        await expectView('Intro', routes[i + 1].key)
      }
      console.log('CLEAR', i + 1, key, total)
    }
    assert.deepEqual(errors, [])
  } catch (e) {
    console.error('Final state', await state(), errors)
    await page.screenshot({path:path.join(root, '.work', 'failed-route.png')})
    throw e
  }
}

async function main() {
  const browser = await chromium.launch({channel: 'chrome', headless: true, args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader']})
  try { await play(browser) } finally { await browser.close() }
}
main().catch(e => { console.error(e); process.exitCode = 1 })
