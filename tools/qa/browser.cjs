// Serve the staged site entirely through Playwright's request handler. The
// live variant uses a clean browser profile against the public Pages URL.
const path = require('node:path')
const fs = require('node:fs')
const { chromium } = require('playwright-core')
const root = path.resolve(__dirname, '../..')
const site = path.join(root, 'site')
const staging = 'https://tidywick.test/tidywick/'
const production = 'https://nearbycoder.github.io/tidywick/'

async function loadSite(page, live) {
  if (live) return production
  await page.route(staging + '**', async route => {
    const pathname = decodeURIComponent(new URL(route.request().url()).pathname)
    const relative = pathname.replace(/^\/tidywick\//, '')
    const file = path.resolve(site, relative, pathname.endsWith('/') ? 'index.html' : '')
    if (!file.startsWith(site + path.sep) || !fs.existsSync(file) || !fs.statSync(file).isFile())
      return route.fulfill({status:404, body:'Missing staged file ' + relative})
    return route.fulfill({path:file})
  })
  return staging
}

async function run(test) {
  const browser = await chromium.launch({channel:'chrome', headless:true,
    args:['--use-angle=swiftshader', '--enable-unsafe-swiftshader']})
  try { await test(browser) } finally { await browser.close() }
}
module.exports = {root, loadSite, run}
