const el = selector => document.querySelector(selector)
const canvas = el('#wave'), ctx = canvas.getContext('2d')
const reduced = matchMedia('(prefers-reduced-motion: reduce)')
let visible = true, frame, last = -100, target = 0, offset = 0
function draw(t=0){
  cancelAnimationFrame(frame)
  if(!visible || document.hidden)return
  if(!reduced.matches) frame=requestAnimationFrame(draw)
  if(t && t-last<32)return
  last=t
  const w=canvas.width,h=canvas.height
  const phase=reduced.matches?0:t*.00044
  offset+=(target-offset)*.09
  ctx.clearRect(0,0,w,h)
  const grad=ctx.createLinearGradient(0,0,w,0)
  for(const [x,a] of [[0,.5],[.13,.28],[.35,.025],[.65,.025],[.87,.28],[1,.5]])
    grad.addColorStop(x,'rgba(200,218,209,'+a+')')
  ctx.strokeStyle=grad
  ctx.lineWidth=.85
  for(let n=0;n<46;n++){
    const k=n/45
    ctx.beginPath()
    for(let x=0;x<=w+6;x+=5){
      const u=x/w, a=u*9+phase+k*2.1
      const y=.53+.21*Math.sin(a)*Math.cos(6*u-phase*.54)+.13*Math.sin(16*u+k*3-phase*.7)+.22*(k-.5)+offset*Math.cos(8*u)
      ctx.lineTo(x,y*h)
    }
    ctx.stroke()
  }
}
function resize(){
  canvas.width=canvas.clientWidth;canvas.height=canvas.clientHeight
  draw()
}
el('#download').onpointermove=e=>{if(!reduced.matches)target=(e.clientY/innerHeight-.5)*.24}
el('#download').onpointerleave=()=>target=0
new IntersectionObserver(([entry])=>{visible=entry.isIntersecting;draw()}).observe(canvas)
window.addEventListener('resize',resize)
document.addEventListener('visibilitychange',()=>draw())
reduced.addEventListener('change',()=>draw())
resize()

const audio=el('audio'), input=el('input'), queue=el('#queue')
const files=[]
let index=-1,loop=false
function button(label,action){
  const b=document.createElement('button')
  b.textContent=label;b.onclick=action
  return b
}
function render(){
  audio.hidden=el('#controls').hidden=!files.length
  el('#track').textContent=files[index]?.name || 'No track selected'
  queue.replaceChildren()
  files.forEach((file,i)=>{
    const row=document.createElement('div')
    row.className='line'
    const track=button((i+1)+'   '+file.name,()=>play(i))
    track.setAttribute('aria-current',i===index)
    const remove=button('×',()=>{
      files.splice(i,1)
      if(!files.length)return clear()
      if(i===index)return play(Math.min(i,files.length-1))
      if(i<index)index--
      render()
    })
    remove.setAttribute('aria-label','Remove '+file.name)
    row.append(track,remove);queue.append(row)
  })
}
function clear(){
  files.length=0;index=-1
  audio.pause()
  if(audio.src)URL.revokeObjectURL(audio.src)
  audio.removeAttribute('src');audio.load();render()
}
async function play(i){
  if(!files.length)return
  index=(i+files.length)%files.length
  if(audio.src)URL.revokeObjectURL(audio.src)
  audio.src=URL.createObjectURL(files[index])
  render()
  try{enableSpectrum()}catch{ spectrum.hidden=true }
  try{await audio.play()}catch(err){
    if(err.name!=='AbortError')el('#track').textContent='Playback failed. Try another file or press play.'
  }
}
function add(items){
  for(const file of items)files.push(file)
  if(index<0)play(0)
  else render()
}
audio.onended=()=>{if(index+1<files.length||loop)play(index+1)}
el('#pick').onclick=()=>input.click()
input.onchange=()=>{add(input.files);input.value=''}
el('#listen').ondragover=e=>e.preventDefault()
el('#listen').ondrop=e=>{e.preventDefault();add(e.dataTransfer.files)}
el('#prev').onclick=()=>play(index-1)
el('#next').onclick=()=>play(index+1)
el('#repeat').onclick=e=>{loop=!loop;e.currentTarget.setAttribute('aria-pressed',loop)}
el('#clear').onclick=clear

const spectrum=el('#spectrum'), bars=spectrum.getContext('2d')
let engine, analyser, bins, animation
function visualize(){
  cancelAnimationFrame(animation)
  if(audio.paused||reduced.matches||!analyser||document.hidden){
    spectrum.hidden=true
    return
  }
  spectrum.hidden=false
  analyser.getByteFrequencyData(bins)
  bars.clearRect(0,0,960,96)
  bars.fillStyle='#39ed86'
  for(let i=0;i<120;i++){
    const height=3+bins[Math.floor(i*i/32)]*.35
    bars.fillRect(i*8,(96-height)/2,5,height)
  }
  animation=requestAnimationFrame(visualize)
}
function enableSpectrum(){
  if(!window.AudioContext||reduced.matches)return
  if(!engine){
    engine=new AudioContext()
    analyser=engine.createAnalyser()
    analyser.fftSize=1024
    bins=new Uint8Array(analyser.frequencyBinCount)
    engine.createMediaElementSource(audio).connect(analyser).connect(engine.destination)
  }
  engine.resume().catch(()=>{spectrum.hidden=true})
}
audio.onplaying=visualize
audio.onpause=visualize
document.addEventListener('visibilitychange',visualize)
reduced.addEventListener('change',visualize)
