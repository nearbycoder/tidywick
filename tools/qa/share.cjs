// Render the site's own title and tagline at the social preview aspect ratio.
// The preview is a link, so it needs no menu, sound switch or separate buttons.
const path = require('node:path')
const {root, loadSite, run} = require('./browser.cjs')
run(async browser=>{
  const page = await browser.newPage({viewport:{width:1200,height:630}, deviceScaleFactor:1})
  const base = await loadSite(page,false)
  await page.goto(base)
  await page.addStyleTag({content:`
    .mast, .actions, .glints, .wave {display:none}
    .hero {height:630px;min-height:0}
    .title-block {width:47%;left:5%;top:48%;transform:translateY(-50%)}
    .title-block p {font-size:29px;margin-top:20px}
  `})
  await page.evaluate(async()=>{
    await document.fonts.ready
    await Promise.all([...document.querySelectorAll('.hero img')].map(img=>img.decode()))
  })
  await page.screenshot({quality:92,path:path.join(root,'site/images/share.jpg')})
}).catch(error=>{console.error(error);process.exitCode=1})
