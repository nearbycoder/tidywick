// Original 3/4 miniature and short tactile cues. Rebuild with Node and FFmpeg.
// Audio is baked so the same sounds work on mobile browsers and native players.
import { spawnSync } from 'node:child_process';
import { mkdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
const out=fileURLToPath(new URL('../Game/Assets/Resources/Sound/',import.meta.url));
mkdirSync(out,{recursive:true});
const rate=32000, tau=Math.PI*2, sine=Math.sin;
let data, seed=392;
function noise() { seed=(1664525*seed+1013904223)>>>0; return seed/2147483648-1; }
function buffer(seconds) { data = new Float32Array(Math.round(rate * seconds)); }
function render(file) {
  const music=file.endsWith(".mp3");
  const ff=spawnSync('ffmpeg',['-loglevel','error','-y','-f','f32le','-ar',String(rate),'-ac','1','-i','pipe:0',
     ...(music?['-c:a','libmp3lame','-b:a','96k']:['-c:a','pcm_s16le']),out+file],
     {input:Buffer.from(data.buffer)});
  if(ff.status!==0)throw new Error(ff.stderr.toString());
}
function note(start,midi,length,gain,voice='harp'){
 const freq=440*Math.pow(2,(midi-69)/12), begin=Math.round(start*rate);
 for(let i=0;i<rate*length;i++){
   const t=i/rate, ph=t*freq*tau;
   let value, attack=.008;
   if(voice==='bell'){
     value=sine(ph)+.36*sine(ph*2.003)*Math.exp(-2*t)+.23*sine(3.005*ph)*Math.exp(-4*t)+.15*sine(5.21*ph)*Math.exp(-6*t);
   }else if(voice==='felt'){
     value=.76*sine(ph)+.23*sine(ph*1.003)+.13*sine(2*ph);
     attack=.09;
   }else if(voice==='wood'){
     value=sine(ph+1.8*(1-Math.exp(-33*t)))+.25*sine(ph*2.2)+.12*noise()*Math.exp(-80*t);
     attack=.002;
   }else{
     value=sine(ph)+.36*sine(ph*2)*Math.exp(-2*t)+.18*sine(ph*3.002)*Math.exp(-6*t)+.04*sine(ph*5.005);
   }
   const env=Math.min(1,t/attack)*Math.exp(-4.6*t/length)*Math.min(1,(length-t)*35);
   data[(i+begin)%data.length]+=value*env*gain;
 }
}
function cue(file,seconds,notes){
 buffer(seconds);
 for(const spec of notes)note(...spec);
 render(file+'.wav');
}
cue('click',.13,[[0,75,.13,.22,'wood']]);
cue('pocket',.31,[[0,62,.23,.23,'wood'],[.068,54,.24,.24,'wood']]);
cue('soft',.29,[[0,67,.26,.16,'wood'],[.058,64,.23,.17,'wood']]);
cue('pack',.33,[[0,66,.2,.17,'wood'],[.025,79,.28,.18,'harp']]);
cue('packed',.79,[[0,72,.5,.18,'harp'],[.076,76,.58,.19,'harp'],[.148,79,.64,.2,'bell']]);
const song=[67,69,72,74,76,77,79,81,84];
for(const midi of new Set(song))cue('star'+midi,1.83,[[0,midi-12,1.7,.11,'harp'],[.018,midi,1.8,.29,'bell']]);
const beat=.72, chords=[
 [48,55,64,67],[47,55,62,67],[45,52,60,64],[43,55,62,67],
 [41,48,57,64],[40,48,55,60],[38,45,53,60],[43,50,59,62],
 [48,55,60,64],[52,55,62,67],[45,52,60,64],[43,50,59,62],
 [41,48,57,60],[43,50,60,64],[43,50,59,62],[48,55,60,64]
];
const tune=[[72,76,79],[81,79,84],[76,0,72],[0,0,0],[69,72,76],[67,0,64],[65,69,72],[71,0,67],
 [72,0,76],[79,0,74],[76,72,69],[71,74,67],[69,0,72],[67,64,60],[62,0,59],[60,0,0]];
buffer(beat*3*chords.length*2);
for(let bar=0;bar<32;bar++){
  const time=bar*beat*3;
  const chord=chords[bar%16];
  note(time,chord[0],3.4,.108,'felt');
  note(time+.55*beat,chord[1],2.7,.071,'harp');
  note(time+beat,chord[2],2.8,.065,'felt');
  note(time+beat*1.5,chord[3],2.85,.043,'harp');
  if(bar>=16)note(time+beat*2.5,chord[1]+12,1.4,.039);
  tune[bar%16].forEach((pitch,i)=>{
    if(pitch && (bar<16 || bar%2===0))note(time+beat*i+.019*i,pitch,2.02,.085,bar>=16?'bell':'harp');
  });
}
let low=0,foam=0;
for(let i=0;i<data.length;i++){
  let t=i/data.length;
  low=.97*low+.03*noise(); foam=.82*foam+.18*noise();
  const wash=.55+.26*sine(t*tau*11)+.17*sine(t*tau*7);
  data[i]+=wash*(.07*low+.015*foam);
}
render('harbor.mp3');
