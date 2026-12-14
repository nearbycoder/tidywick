// Record a tour of the real Web player in a fresh browser profile. This runs
// through the same public controls as a player. No private Unity API is used.
const {root, loadSite, run} = require('./browser.cjs')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const sharp = require('sharp')
const route = require('../../.work/routes.json').rooms
const out = path.join(root, '.work/tour')
const width = 1536
const height = 864
const scale = height / 1330
const left = width / scale / 2 - 500
const top = 40
const fps = 15

async function capture(browser) {
  const page = await browser.newPage({viewport: { width, height }, deviceScaleFactor: 1})
  fs.mkdirSync(out, {recursive:true})
  const frames = {}
  const sounds = []
  let n = 0
  const errors = []
  page.on('pageerror', e => errors.push(e.message))
  page.on('console', m => { if (/Exception|abort\(/.test(m.text())) errors.push(m.text()) })
  const base = await loadSite(page, false)
  const state = (view, room) => page.waitForFunction(([view,room]) => {
    const d = document.querySelector('#unity')?.dataset
    return d?.view === view && (!room || d.room === room)
  }, [view, room], {timeout:35000})
  async function open(query = '') {
    await page.goto(base + 'play/' + query)
    await page.locator('#loading').waitFor({state:'hidden',timeout:80000})
  }
  const point = ({x,y}) => [(left + x) * scale, (top + y) * scale]
  const click = (x,y) => page.mouse.click(width / 2 + x * scale, height / 2 + y * scale)
  const filename = i => path.join(out, String(i).padStart(4,'0') + '.jpg')
  function cue(file, volume) { sounds.push([n, file, volume]) }
  function hold(amount) {
    const first = filename(n - 1)
    while (amount-- > 0) fs.copyFileSync(first, filename(n++))
  }
  async function frame() {
    await page.screenshot({path:filename(n++),type:'jpeg',quality:95})
  }
  async function stop(key, count, wait = 350) {
    await page.mouse.move(width-2, 5)
    await page.waitForTimeout(wait)
    frames[key] = n
    console.log('Tour', key, n)
    await frame()
    hold(count - 1)
  }
  async function tap(step) {
    assert(step.slot < 0)
    await page.mouse.click(...point(step))
    await page.waitForFunction(({packed,spare})=>{
      const d = document.querySelector('#unity').dataset
      return Number(d.packed) === packed && Number(d.basket) === spare
    }, step, {timeout:9000})
  }
  try {
    await open()
    await state('Cover')
    await stop('cover', 25)
    await page.mouse.click(width*.285, 850*scale)
    await state('Chapters')
    cue('click', .4)
    await stop('map', 34)
    await click(-578, -179)
    await state('Rooms')
    await stop('album', 22)
    await click(458, 448)
    await state('Intro','hall')
    cue('star72', .54)
    await stop('intro', 49)
    await click(313,261)
    await state('Game','hall')
    await stop('hall', 28)
    const taps = route[0].taps
    await page.mouse.move(...point(taps[0]))
    await page.mouse.down()
    await page.waitForTimeout(710)
    frames.inspect = n
    await frame()
    hold(33)
    await page.mouse.up()
    await page.waitForTimeout(180)
    frames.picking = n
    for (let [i,step] of taps.entries()) {
      if (i < 4 || i % 37 === 0 || i === taps.length-1) cue(i === taps.length-1 ? 'packed' : 'pack', .48)
      if (i === 4) {
        // Save the boot on the windowsill for later, then return it.
        frames.stash = n
        cue('pocket', .68)
        await tap({x:680, y:315, slot:-1, packed:4, spare:1})
        for (let j=0; j<8; j++) await frame()
        hold(29)
        frames.restore = n
        cue('soft', .65)
        await click(646, 370)
        await page.waitForFunction(()=>document.querySelector('#unity').dataset.basket === '0')
        for (let j=0; j<8; j++) await frame()
        hold(21)
        frames.sorting = n
      }
      await tap(step)
      await frame()
      const extra = i < 4 ? 7 : i >= taps.length - 4 ? 4 : 0
      for(let j=0; j<extra; j++) await frame()
    }
    await state('Clear')
    await stop('star', 30, 720)
    await page.mouse.click(...point({x:500,y:744}))
    await state('Found')
    cue('star72',.82)
    await stop('found', 37, 560)
    await click(104,263)
    await state('Rooms')
    await click(-512, 449)
    await state('Songs')
    await stop('box', 25)
    await click(-594, 190)
    frames.key = n
    cue('star72',.81)
    await page.waitForFunction(()=>document.querySelector('#room-status').textContent.includes('The first chime'))
    for (let i=0; i<8; i++) await frame()
    hold(30)
    await page.keyboard.press('Escape')
    await state('Rooms')
    await click(-546,-482)
    await state('Chapters')
    await click(265,-410)
    await page.waitForFunction(()=>document.querySelector('#room-status').textContent.includes('Book 2'))
    await stop('beyond',31)
    for (let chapter of [12,15,16,19,20]) {
      let entry = route[(chapter-1)*6]
      await open('?play=1&chapter='+chapter)
      await state('Intro',entry.key)
      await click(313,261)
      await state('Game',entry.key)
      await stop(entry.key,8)
      cue('pack',.42)
      for(const step of entry.taps.slice(0,5)){
        await tap(step)
        for(let i=0;i<4;i++) await frame()
      }
      await stop(entry.key+'-last', 5,280)
    }
    await open()
    await state('Cover')
    await stop('end', 35)
    assert.deepEqual(errors, [])
    await sharp(filename(frames.hall)).resize(1400).webp({quality:92}).toFile(path.join(out,'poster.webp'))
    fs.writeFileSync(path.join(out,'tour.json'),JSON.stringify({frames,sounds,fps,n},null,2))
    console.log('Tour complete',n,'frames',n/fps,'seconds')
  } catch(error) {
    console.error(await page.locator('#unity').evaluate(c=>({...c.dataset})),errors)
    await page.screenshot({path:path.join(out,'problem.png')})
    throw error
  }
}

run(capture).catch(e => { console.error(e); process.exitCode = 1 })
