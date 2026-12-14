// Encode the recorded player frames with the game's own music and one-shot
// effects. Derive every caption and sound cue from the real capture times.
const assert = require('node:assert/strict')
const { execFileSync } = require('node:child_process')
const fs = require('node:fs')
const path = require('node:path')
process.chdir(path.resolve(__dirname, '../..'))
const dir = '.work/tour/'
const {frames:f, sounds, fps, n} = JSON.parse(fs.readFileSync(dir + 'tour.json'))
const seconds = n / fps
const timestamp = frame => new Date(Math.round(1000 * frame / fps)).toISOString().slice(11,23)
const cues = [
  [f.cover, '[Soft harp and bells]\nFig has a lighthouse to save.'],
  [f.map + 11, 'Pick any of 20 chapters to begin.'],
  [f.intro, 'The storm scattered six singing stars.'],
  [f.hall, '216 things to pack in the Front Hall.'],
  [f.inspect, 'Hold an item to check its name.'],
  [f.picking, 'Tap a match to pack it.'],
  [f.stash, 'No boots on either list?\nPop one in the basket.'],
  [f.restore, 'Tap it again to put it back.'],
  [f.sorting, '[Time-lapse]\nEach full list makes way for another.'],
  [f.sorting+59, 'Saved items pack themselves\nwhen their list opens.'],
  [f.sorting+123, 'Need a clue? Tap Fig or a list picture.'],
  [f.sorting+172, 'The little boat tracks your progress.'],
  [f.star, 'Under the last item, a singing star!'],
  [f.found, '[A bell rings]\nOne note found. Five to go.'],
  [f.box, 'Each star becomes a music box key.'],
  [f.key+10, 'Play it to revisit Fig’s discovery.'],
  [f.beyond, 'Beyond the bay, a new journey.'],
  [f.station, 'All aboard the Poppy Line.'],
  [f.foyer, 'Unearth a fossil at Marble Museum.'],
  [f.spring, 'Take a dip at Mistfall Springs.'],
  [f.hangar, 'Float up to Cloudtop Harbor.'],
  [f.papers, 'Find the last letter in Letter Cove.'],
  [f.end, '120 rooms. No timer.\n[Music fades]']
]
let vtt = 'WEBVTT\n'
for (const [i,[start, words]] of cues.entries()) {
  const finish = (i+1 < cues.length ? cues[i+1][0] - 1 : n)
  assert(Number.isInteger(start) && finish - start >= 1.5*fps, 'Check the timing for ' + words)
  vtt += '\n' + timestamp(start) + ' --> ' + timestamp(finish) + '\n' + words + '\n'
}
const inputs = ['-framerate', String(fps), '-i', dir+'%04d.jpg', '-i', 'site/harbor.mp3']
const filters = ['[1:a]volume=1.4,afade=t=in:d=0.6,afade=t=out:st='+(seconds-2.5)+':d=2.5[music]']
let tracks = '[music]'
for (const [i,[frame, name, gain]] of sounds.entries()) {
  assert(frame >= 0 && frame < n && /^[a-z0-9]+$/.test(name))
  inputs.push('-i', 'Game/Assets/Resources/Sound/'+name+'.wav')
  filters.push('['+(i+2)+':a]volume='+(2.5*gain)+',adelay='+Math.round(frame*1000/fps)+':all=1[fx'+i+']')
  tracks += '[fx'+i+']'
}
filters.push(tracks+'amix=inputs='+(sounds.length+1)+':duration=first:normalize=0,volume=1.7,alimiter=limit=0.88:level=0,atrim=duration='+seconds+'[mix]')
function ffmpeg(...args) {
  execFileSync('ffmpeg', ['-nostdin','-v','error','-xerror','-y',...args], {stdio:'inherit'})
}
ffmpeg(...inputs, '-filter_complex', filters.join(';'), '-map','0:v', '-map','[mix]',
  '-vf','fps=30,scale=in_range=full:out_range=tv,format=yuv420p', '-c:v','libx264', '-threads','6',
  '-preset','medium','-crf','20', '-c:a','aac', '-b:a','128k','-movflags','+faststart',
  '-t',String(seconds), '-metadata','title=Tidywick • Fig’s first singing star',dir+'finished.mp4')
ffmpeg('-i',dir+'finished.mp4','-f','null','-')
fs.writeFileSync('site/gameplay.vtt',vtt)
fs.copyFileSync(dir+'finished.mp4','site/gameplay.mp4')
fs.copyFileSync(dir+'poster.webp','site/images/gameplay.webp')
console.log('Tour verified and installed', n, 'frames,', seconds, 'seconds,', cues.length, 'captions,', sounds.length, 'effects.')
