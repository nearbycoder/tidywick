// Render the site's own title and tagline at the social preview aspect ratio.
// The preview is a link, so it needs no menu, sound switch or separate buttons.
const path = require('node:path')
const assert = require('node:assert/strict')
const fs = require('node:fs')
const sharp = require('sharp')
const {version} = require('./package.json')
const {root, loadSite, run} = require('./browser.cjs')

function listing(output) {
  const source = fs.readFileSync(path.join(root,'docs/STORE.md'),'utf8')
  const fields = new Map(source.split(/^## /m).slice(1).map(section=>{
    const [name,...copy] = section.split('\n')
    return [name, copy.join('\n').trim().replaceAll('**','')]
  }))
  const limits = {
    'Name':30, 'App Store subtitle':30, 'Google Play short description':80,
    'App Store promotional text':170, 'Description':4000, 'App Store keywords':100,
    'Reviewer notes':4000
  }
  const plain = Object.entries(limits).map(([key,max])=>{
    const copy = fields.get(key)
    assert(copy,'Missing ' + key)
    const length = key === 'App Store keywords' ? Buffer.byteLength(copy) : Array.from(copy).length
    assert(length <= max, key + ' exceeds the field limit')
    return key.toUpperCase() + '\n\n' + copy + '\n'
  })
  fs.writeFileSync(path.join(output,'Store listing.md'),source)
  fs.writeFileSync(path.join(output,'Listing text.txt'),plain.join('\n\n'))
}

run(async browser=>{
  const store = process.argv.includes('--store')
  const output = path.join(root,'Builds','Marketing',version)
  const viewport = store ? {width:1024,height:500} : {width:1200,height:630}
  const page = await browser.newPage({viewport,deviceScaleFactor:1})
  const base = await loadSite(page,false)
  await page.goto(base)
  await page.addStyleTag({content:`
    .mast, .actions, .glints, .wave {display:none}
    .hero {height:${viewport.height}px;min-height:0}
    .title-block {width:${store ? '42%' : '47%'};left:${store ? '10%' : '5%'};top:48%;transform:translateY(-50%)}
    .title-block p {font-size:${store ? 22 : 29}px;margin-top:20px}
  `})
  await page.evaluate(async()=>{
    await document.fonts.ready
    await Promise.all([...document.querySelectorAll('.hero img')].map(img=>img.decode()))
  })
  if (!store) return page.screenshot({quality:92,path:path.join(root,'site/images/share.jpg')})
  const google = path.join(output,'Google Play')
  const apple = path.join(output,'Apple')
  fs.mkdirSync(google,{recursive:true})
  fs.mkdirSync(apple,{recursive:true})
  listing(output)
  await page.screenshot({quality:95,path:path.join(google,'Feature.jpg')})
  const icon = path.join(root,'Game/Assets/Art/AppIcon.png')
  await sharp(icon).resize(512,512).ensureAlpha().png().toFile(path.join(google,'Icon.png'))
  fs.copyFileSync(icon,path.join(apple,'Icon.png'))
  for (const name of ['gameplay.mp4','gameplay.vtt','images/share.jpg'])
    fs.copyFileSync(path.join(root,'site',name),path.join(output,path.basename(name)))
}).catch(error=>{console.error(error);process.exitCode=1})
