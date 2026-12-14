// Prepare a fresh set for human review from completed apple-displays.py runs.
// Copy original rendered pixels. Never replace an existing submission or upload.
const assert = require('node:assert/strict')
const crypto = require('node:crypto')
const fs = require('node:fs')
const path = require('node:path')
const sharp = require('sharp')

const sources = process.argv.slice(2)
assert(sources.length, 'Supply one or more directories produced by apple-displays.py')
const displays = {
  APP_IPHONE_67: ['1320x2868','1290x2796','1260x2736'],
  APP_IPHONE_61: ['1206x2622','1179x2556'],
  APP_IPHONE_DUO: ['1398x2034','2007x2853'],
  APP_IPHONE_65: ['1284x2778','1242x2688'],
  APP_IPHONE_58: ['1170x2532','1125x2436','1080x2340'],
  APP_IPHONE_55: ['1242x2208'],
  APP_IPHONE_47: ['750x1334'],
  APP_IPHONE_40: ['640x1136'],
  APP_IPHONE_35: ['640x960','320x480'],
  APP_IPAD_PRO_3GEN_129: ['2064x2752','2048x2732'],
  APP_IPAD_PRO_129: ['2048x2732'],
  APP_IPAD_PRO_3GEN_11: ['1668x2420','1668x2388','1640x2360','1512x2316','1488x2266'],
  APP_IPAD_105: ['1668x2224'],
  APP_IPAD_97: ['1536x2048','768x1024']
}
const scenes = [
  ['hall','Front-Hall'], ['inspect','Inspect'], ['basket','Basket'], ['star','Singing-Star'],
  ['note','First-Chime'], ['room3','Glasshouse'], ['finale','Welcome-Home'], ['map','Chapter-Map'],
  ['chapter-20','Paper-Mill'], ['song','Music-Box']
]

async function prepare() {
  const captures = new Map()
  for (const dir of sources) {
    for (const entry of fs.readdirSync(dir,{withFileTypes:true})) {
      if (!entry.isDirectory()) continue
      const folder = path.join(dir,entry.name)
      const done = path.join(folder,'done.txt')
      if (!fs.existsSync(done) || fs.existsSync(path.join(folder,'fail.txt'))) continue
      const result = fs.readFileSync(done,'utf8').trim()
      const match = result.match(/^(\d+x\d+) safe .+ source (simulator|canvas) (\d+) frames$/)
      assert(match && Number(match[3]) >= 28, 'Invalid journey result in ' + folder)
      const [,size,source] = match
      // Prefer the native screenshot. For the open Duo canvas, preserve the top inset.
      if (size === '2007x2853' && source === 'canvas' && entry.name !== 'DuoOpen') continue
      if (!captures.has(size) || source === 'simulator' && captures.get(size).source !== 'simulator')
        captures.set(size,{source,folder})
    }
  }
  const sizes = new Set(Object.values(displays).flat())
  const missing = [...sizes].filter(size=>!captures.has(size))
  assert.equal(missing.length, 0, 'Missing captures for ' + missing.join(', '))
  const parent = path.resolve(__dirname,'../../Builds/Marketing')
  fs.mkdirSync(parent,{recursive:true})
  const output = fs.mkdtempSync(path.join(parent,'Apple-candidate-'))
  const report = ['Apple set\tPosition\tFile\tPixels\tSource\tCapture\tSHA256']
  for (const [display,resolutions] of Object.entries(displays)) {
    fs.mkdirSync(path.join(output,display))
    const used = new Set()
    for (const [i,[frame,label]] of scenes.entries()) {
      // Keep detailed piles on the larger canvas in legacy display groups.
      const legacy = display === 'APP_IPHONE_35' || display === 'APP_IPAD_97'
      const size = resolutions[legacy ? Number(i===4 || i===6) : i % resolutions.length]
      const {source,folder} = captures.get(size)
      const file = path.join(folder,'frames',frame + '.jpg')
      const bytes = fs.readFileSync(file)
      const image = sharp(bytes,{failOn:'warning'})
      const {width,height,format,hasAlpha} = await image.metadata()
      assert(format === 'jpeg' && !hasAlpha && width+'x'+height === size, 'Unexpected format or dimensions in '+file)
      const sample = await image.resize({width:128}).png().toBuffer()
      assert((await sharp(sample).stats()).entropy > 2.8, 'Check for blank frame in '+file)
      const name = String(i+1).padStart(2,'0')+'-'+label+'-'+size+'.jpg'
      fs.writeFileSync(path.join(output,display,name), bytes, {flag:'wx'})
      const sha = crypto.createHash('sha256').update(bytes).digest('hex')
      report.push([display,i+1,name,size,source,path.basename(folder),sha].join('\t'))
      used.add(size)
    }
    assert.equal(used.size,resolutions.length)
  }
  fs.writeFileSync(path.join(output,'manifest.tsv'), report.join('\n')+'\n')
  console.log('Prepared',report.length-1,'screenshots at',sizes.size,'resolutions in',output)
}

prepare().catch(error=>{console.error(error);process.exitCode=1})
