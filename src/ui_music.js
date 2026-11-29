// Adaptive music (WOW3a, ledger B62). Three layers (melody, harmony, rhythm) are synthesised as placeholders; MUSIC.stems can point at real Opus stems later (#190).
// Era comes from the year, mood from the nation's state; layers crossfade within 2 s. Off by default (OPT "music": 0, 0.35, 0.7). Never touches G or rng.
const MUSIC={bus:null,mix:{},era:0,mood:"peace",timer:0,next:0,step:0,fade:0,hidden:false,
 // Era x mood table. Set {mel,har,rhy} to an Opus path ("audio/1836_peace_mel.opus") and that layer loops the file instead of the synth.
 stems:{},
 eras:{1836:{bpm:66,wave:"sine",root:57,sc:[0,2,4,7,9],h:"triangle"},1848:{bpm:76,wave:"triangle",root:55,sc:[0,2,3,5,7,8,10],h:"sine"},
  1871:{bpm:104,wave:"sawtooth",root:53,sc:[0,2,4,5,7,9,11],h:"square"},1914:{bpm:120,wave:"square",root:55,sc:[0,2,4,7,9,10],h:"triangle"}},
 gains:{peace:{mel:.55,har:.5,rhy:0},tension:{mel:.3,har:.2,rhy:.45},war:{mel:.5,har:.45,rhy:1},crisis:{mel:0,har:.8,rhy:0}},
 vol(){const v=+OPT("music",0);return v>0?Math.min(1,v):0;},
 eraOf(t){const y=yearOf(t);return y<1848?1836:y<1871?1848:y<1914?1871:1914;},
 moodOf(){const c=me();if(c.tr<0)return "crisis";if(c.war&&c.war.length)return "war";if((c.infamy||0)>=15)return "tension";
  try{const m=movements(c);if(m.length&&m[0].n>2000)return "tension";}catch(e){}return "peace";},
 ctx(){return typeof SND!=="undefined"?SND.ensure():null;},
 ensure(){const c=this.ctx();if(!c)return null;if(!this.bus){this.bus=c.createGain();this.bus.gain.value=0;this.bus.connect(c.destination);
  for(const k of ["mel","har","rhy"]){const g=c.createGain();g.gain.value=0;g.connect(this.bus);this.mix[k]=g;}}return c;},
 stemFor(k){const s=this.stems[this.era+"."+this.mood];return s&&s[k]||null;},
 // Real-file layer: fetch, decode and loop. Falls back to synth if anything fails.
 loadStem(k,path){const c=this.ctx();this.files=this.files||{};if(this.files[path]||!c||typeof fetch==="undefined")return;this.files[path]={ok:false};
  fetch(path).then(r=>r.arrayBuffer()).then(b=>c.decodeAudioData(b)).then(buf=>{const s=c.createBufferSource();s.buffer=buf;s.loop=true;s.connect(this.mix[k]);s.start();this.files[path]={ok:true,src:s};}).catch(()=>{});},
 live(k){const p=this.stemFor(k);if(!p)return false;this.loadStem(k,p);const f=this.files&&this.files[p];return !!(f&&f.ok);},
 note(k,m,t,d,type,g){const c=this.ctx(),o=c.createOscillator(),e=c.createGain();o.type=type;o.frequency.value=440*Math.pow(2,(m-69)/12);
  e.gain.setValueAtTime(0.0001,t);e.gain.exponentialRampToValueAtTime(g,t+0.04);e.gain.exponentialRampToValueAtTime(0.0001,t+d);o.connect(e);e.connect(this.mix[k]);o.start(t);o.stop(t+d+0.05);},
 hit(t,g){const c=this.ctx(),o=c.createOscillator(),e=c.createGain();o.frequency.setValueAtTime(120,t);o.frequency.exponentialRampToValueAtTime(40,t+0.18);
  e.gain.setValueAtTime(g,t);e.gain.exponentialRampToValueAtTime(0.0001,t+0.25);o.connect(e);e.connect(this.mix.rhy);o.start(t);o.stop(t+0.3);},
 degree(e,i){const s=e.sc,n=s.length;return e.root+s[((i%n)+n)%n]+12*Math.floor(i/n);},
 // One beat of the synth score. Melody walks a fixed contour, harmony holds a bar chord, rhythm pulses (war: two hits a beat).
 beat(t){const e=this.eras[this.era],b=this.step++,dur=60/e.bpm,war=this.mood==="war";
  if(!this.live("mel")){const walk=[0,2,1,3,2,4,3,1];if(b%2===0)this.note("mel",this.degree(e,walk[(b>>1)%8]+5),t,dur*1.8,e.wave,.16);}
  if(!this.live("har")){if(b%4===0){const r=[0,3,4,2][(b>>2)%4];for(const d of [0,2,4])this.note("har",this.degree(e,r+d)-12,t,dur*4,e.h,.1);}}
  if(!this.live("rhy")){if(this.mood==="tension"||war||this.mood==="peace"){this.hit(t,war?.8:.5);if(war)this.hit(t+dur/2,.35);}}
  this.next=t+dur;},
 pump(){if(!this.bus||this.hidden)return;const c=this.ctx();if(!c)return;if(!this.next||this.next<c.currentTime)this.next=c.currentTime+0.05;
  while(this.next<c.currentTime+1.2)this.beat(this.next);},
 ramp(k,v,s){const g=this.mix[k].gain,c=this.ctx();g.cancelScheduledValues(c.currentTime);g.setValueAtTime(g.value,c.currentTime);g.linearRampToValueAtTime(v,c.currentTime+s);},
 apply(s){const m=this.gains[this.mood];for(const k in m)this.ramp(k,m[k],s);},
 start(){const c=this.ensure();if(!c||!this.vol())return;this.bus.gain.setTargetAtTime(this.vol()*.6,c.currentTime,.3);
  this.era=this.eraOf(G.t);this.mood=this.moodOf();this.apply(1.5);if(!this.timer)this.timer=setInterval(()=>MUSIC.pump(),400);this.pump();},
 stop(){if(this.bus)this.bus.gain.setTargetAtTime(0,this.ctx().currentTime,.2);if(this.timer){clearInterval(this.timer);this.timer=0;}},
 // Once a month: change mood by crossfade (1.5 s), change era by dipping all layers (1 s down, 1 s up).
 check(){if(!this.vol()){if(this.timer)this.stop();return;}if(!this.bus||!this.timer){this.start();return;}
  const era=this.eraOf(G.t),mood=this.moodOf();if(mood===this.mood&&era===this.era)return;
  if(era!==this.era){for(const k in this.mix)this.ramp(k,0,1);setTimeout(()=>{MUSIC.era=era;MUSIC.mood=mood;MUSIC.apply(1);},1000);}else{this.mood=mood;this.apply(1.5);}},
 state(){return{on:!!this.timer,era:this.era,mood:this.mood,layers:this.bus?Object.keys(this.mix).length:0,vol:this.vol()};}
};
function musRow(){const v=+OPT("music",0);const b=([l,x])=>`<button class="btn sm ${Math.abs(v-x)<.01?"on":""}" data-a="musset" data-v="${x}">${l}</button>`;
 return `<div class="setrow"><span class="small" style="align-self:center">Music</span><div class="seg">${[["Off",0],["Low",.35],["Medium",.7]].map(b).join("")}</div></div>`;}
Object.assign(ACT,{musset:d=>{const x=+d.v||0;OPTS("music",x);if(x)MUSIC.start();else if(MUSIC.bus)MUSIC.stop();openSettings();}});
{const f=sndRow;sndRow=function(){return f.apply(this,arguments)+musRow();};}
{const f=endMonth;endMonth=function(){const r=f.apply(this,arguments);try{MUSIC.check();}catch(e){}return r;};}
try{document.addEventListener("visibilitychange",()=>{try{MUSIC.hidden=!!document.hidden;if(!MUSIC.bus)return;const c=MUSIC.ctx();
 if(MUSIC.hidden){if(c&&c.suspend)c.suspend();}else{if(c&&c.resume)c.resume();MUSIC.next=0;}}catch(e){}});}catch(e){}
