// Exercise only the public buttons, canvas controls and accessible text.
// On staging, fail each kind of download once to test a real recovery.
const assert = require('node:assert/strict')
const path = require('node:path')
const {root, loadSite, run} = require('./browser.cjs')
const campaign = require('../../Game/Assets/Resources/Content/island.json')
const live = process.argv.includes('--live')

async function fitInstrument(page) {
  const original = page.viewportSize()
  await page.locator('.instrument>img').evaluate(image=>image.decode())
  const sizes = [[320,568],[320,640],[360,640],[375,667],[390,664],[393,708],
    [390,844],[412,915],[428,810],[430,748],[768,1024]]
  for (const [width,height] of sizes) {
    await page.setViewportSize({width,height})
    const metrics = await page.evaluate(async()=>{
      document.querySelector('#song').scrollIntoView({block:'start',behavior:'instant'})
      await new Promise(requestAnimationFrame)
      const keys = document.querySelector('.keys').getBoundingClientRect()
      return {gap:innerHeight - keys.bottom, overflow:document.documentElement.scrollWidth - innerWidth}
    })
    assert(metrics.gap >= 20 && metrics.overflow <= 1, 'Music box at ' + width + ' × ' + height + ' ' + JSON.stringify(metrics))
  }
  await page.setViewportSize(original)
}

async function site(page, base) {
  const calls = new Set()
  page.on('request', r => {
    if (r.url().includes('/notes/')) calls.add(r.url())
  })
  await page.emulateMedia({reducedMotion:'reduce'})
  await page.goto(base, {timeout:75000})
  await page.evaluate(()=>document.fonts.ready)
  assert.equal(await page.locator('#room-preview option').count(), campaign.rooms.length)
  assert.equal(await page.locator('.destinations button').count(), campaign.chapters.length)
  assert(await page.evaluate(()=>document.documentElement.scrollWidth <= innerWidth + 1))
  const click = selector => page.locator(selector).click()
  await click('#volume')
  await page.waitForFunction(()=>!document.querySelector('#music').paused)
  await click('#watch')
  await page.waitForFunction(()=>{
    const film = document.querySelector('video')
    return document.querySelector('#theater').open && film.currentTime > .1 &&
      film.textTracks[0]?.cues?.length > 5 && document.querySelector('#music').paused
  })
  const timing = await page.locator('video').evaluate(video=>{
    const cues = Array.from(video.textTracks[0].cues)
    return {duration:video.duration, end:cues.at(-1).endTime}
  })
  assert(Math.abs(timing.duration - timing.end) < .15, 'Captions and film end together')
  await page.keyboard.press('Escape')
  await page.waitForFunction(()=>!document.querySelector('#music').paused)
  await click('#volume')
  await click('#listen')
  await page.waitForSelector('.keys .sounding')
  await click('#listen')
  assert.equal(await page.locator('.keys .sounding').count(), 0)
  await click('#listen')
  await page.waitForFunction(()=>document.querySelector('#listen').textContent.includes('Hear'))
  assert.equal(await page.locator('.song-error').textContent(), '')
  assert.equal(calls.size, new Set(campaign.rooms.slice(0,6).map(r=>r.pitch)).size)
  await page.locator('.books button').last().click()
  await page.locator('.destinations button').last().click()
  const last = campaign.chapters.length
  assert.equal(await page.locator('#jump').getAttribute('href'), 'play/?play=1&chapter='+last)
  await page.keyboard.press('ArrowRight')
  assert.equal(await page.locator('#chapter').textContent(),campaign.chapters[0].name)
  await page.locator('.books button').last().click()
  assert.equal(await page.locator('#chapter').textContent(), campaign.chapters.at(-1).name)
  await click('#peek')
  await page.waitForFunction(name=>document.querySelector('#room-title').textContent.endsWith(name),
    campaign.rooms.at(-6).name)
  assert.equal(await page.evaluate(()=>document.activeElement.id),'room-preview')
  await click('#next-room')
  await page.waitForFunction(name=>document.querySelector('#room-title').textContent.endsWith(name),
    campaign.rooms.at(-5).name)
  await page.locator('#reveal').focus()
  await page.keyboard.press('Home')
  assert.equal(await page.locator('#reveal').getAttribute('aria-valuetext'),'100% tidy')
  await page.evaluate(()=>Promise.all([...document.querySelectorAll('.wipe img')].map(img=>img.decode())))
  await fitInstrument(page)
  console.log('Passed the gallery, books, music box, film, captions and audio controls')
}

async function helpPages(page, base) {
  const original = page.viewportSize()
  for (const name of ['support', 'privacy'])
    assert.equal(await page.locator('footer a[href="' + name + '.html"]').count(), 1)
  await page.locator('footer a[href="privacy.html"]').click()
  assert.equal(await page.locator('h1').textContent(), 'Privacy & ad choices')
  await page.goto(base + 'privacy.html#choices')
  await page.locator('#choices').waitFor()
  for (const name of ['privacy','support']) {
    if (name === 'support') {
      await page.locator('a[href="support.html#report"]').click()
      await page.locator('#report').waitFor()
      assert.equal(await page.locator('h1').textContent(), 'Game support')
    }
    await page.evaluate(()=>document.fonts.ready)
    assert(await page.locator('main a[href^="mailto:"]').count() > 0)
    for (const width of [320,390,768,1024,1280]) {
      await page.setViewportSize({width,height:800})
      const fits = await page.evaluate(()=>document.documentElement.scrollWidth <= innerWidth + 1 &&
        Array.from(document.links).every(link=>{
          const r = link.getBoundingClientRect()
          return r.left >= -1 && r.right <= innerWidth + 1 && r.height > 0
        }))
      assert(fits, name + ' links must fit at ' + width + 'px')
    }
  }
  await page.setViewportSize(original)
  console.log('Passed privacy choices, support links and contact layouts')
}

async function player(page, base) {
  const view = (name, room) => page.waitForFunction(([name,room])=>{
    const d = document.querySelector('#unity')?.dataset
    return d?.view === name && (!room || d.room === room)
  }, [name, room], {timeout:60000})
  const move = (count, basket=0) => page.waitForFunction(([count,basket])=>{
    const d = document.querySelector('#unity').dataset
    return Number(d.packed) === count && Number(d.basket) === basket
  }, [count,basket], {timeout:10000})
  const label = text => page.waitForFunction(text=>document.querySelector('#room-status').textContent.includes(text), text)
  const key = name => page.keyboard.press(name)
  const tap = (x,y) => page.touchscreen.tap(x,y)
  const started = () => page.locator('#loading').waitFor({state:'hidden', timeout:90000})
  // Let the player receive real network errors. No game state is injected.
  const failOnce = pattern => page.route(pattern, route=>route.abort('failed'), {times:1})
  if (!live) {
    await failOnce('**/Tidywick.loader.js*')
    await failOnce('**/rooms/hall.jpg')
  }
  await page.goto(base+'play/?play=1', {timeout:70000})
  if (!live) {
    await page.locator('#retry').waitFor()
    assert.match(await page.locator('#status').textContent(),/couldn’t load/)
    await page.locator('#retry').click()
    await view('Error')
    await label('try again')
    await tap(260,478)
  }
  await started()
  await view('Intro','hall')
  await key('Enter')
  await view('Game','hall')
  // Long press and slide over the pile. Releasing must leave it untouched.
  await page.mouse.move(58,579)
  await page.mouse.down()
  await page.waitForTimeout(670)
  await page.mouse.move(238,605,{steps:4})
  await page.mouse.up()
  await page.waitForTimeout(300)
  await move(0)
  await key('ArrowRight')
  await page.waitForFunction(()=>/left|Save in basket/.test(document.querySelector('#focus-status').textContent))
  await key('Tab')
  await page.waitForFunction(()=>{
    const s=document.querySelector('#focus-status').textContent
    return s && !/left|Save in basket/.test(s)
  })
  await key('h')
  await label('Press Enter to take this step')
  await key('Enter')
  await move(1)
  await key('u')
  await move(0)
  await tap(58,579)
  await move(1)
  await tap(265,307)
  await move(1,1)
  await page.waitForTimeout(650)
  await page.reload()
  await started()
  await view('Game','hall')
  await move(1,1)
  await tap(98,768)
  await move(1)
  await key('Escape')
  await view('Menu')
  await tap(121,461)
  await view('How')
  await key('Escape')
  await view('Menu')
  await key('Escape')
  await view('Game')
  await tap(195,47)
  await view('Rooms')
  await tap(103,656)
  await view('Songs')
  await key('2')
  await label('Galley Kitchen')
  await key('Escape')
  await view('Rooms')
  await tap(89,171)
  await view('Chapters')
  await key('ArrowRight')
  await label('Book 2')
  await key('Escape')
  await view('Rooms')
  await key('ArrowRight')
  await label('Honeybell Market')
  if (!live) {
    // The first room of a new chapter must not replace the current room
    // if its backdrop loads but the matching object sheet is unavailable.
    await failOnce('**/sheets/market.png')
    await tap(267,657)
    await view('Error','hall')
    await key('Escape')
    await view('Rooms','hall')
    await key('Escape')
    await view('Game','hall')
    await move(1)
    await tap(195,47)
    await view('Rooms')
    await key('ArrowRight')
    await label('Honeybell Market')
  }
  await tap(267,657)
  await view('Intro','mill')
  console.log('Passed inspection, keyboard, basket, reload, guide, notes, atlas and chapter change')
  if (!live) console.log('Recovered from interrupted player, room and object downloads')
}

run(async browser=>{
  const page = await browser.newPage({viewport:{width:390,height:844}, hasTouch:true, isMobile:true, deviceScaleFactor:1})
  const base = await loadSite(page,live)
  const failures = []
  page.on('pageerror', e=>failures.push(e.message))
  page.on('response', r=>{ if (r.status()>=400) failures.push(r.url()) })
  page.on('console', m=>{ if (/Unhandled|Exception|abort\(/i.test(m.text())) failures.push(m.text().slice(0,180)) })
  try {
    await site(page,base)
    await helpPages(page,base)
    await player(page,base)
    assert.deepEqual(failures,[])
  } catch(e) {
    console.error('Last screen',await page.evaluate(()=>[document.querySelector('#room-status')?.textContent,
      document.querySelector('#focus-status')?.textContent]),failures)
    await page.screenshot({path:path.join(root,'.work','interface-failure.png')})
    throw e
  }
}).catch(e=>{console.error(e);process.exitCode=1})
