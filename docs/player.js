const el = selector => document.querySelector(selector)
const hero = el('#hero'), audio = el('audio'), input = el('input')
const canvas = el('canvas'), ctx = canvas.getContext('2d')
const reduced = matchMedia('(prefers-reduced-motion: reduce)')
let engine, analyser, bins, frame
el('#download').onpointermove = e => {
  if (!reduced.matches && e.pointerType === 'mouse')
    hero.style.transform = 'rotate(' + (e.clientX / innerWidth - .5)*8 + 'deg)'
}
el('#download').onpointerleave = () => hero.style.transform = ''
function paint(){
  cancelAnimationFrame(frame)
  ctx.clearRect(0,0,1200,220)
  if(analyser) analyser.getByteFrequencyData(bins)
  for(let i=0;i<120;i++){
    const height = bins ? 5 + bins[Math.floor(i*i/32)]*.8 : 5
    ctx.fillStyle = '#00ee67'
    ctx.fillRect(i*10,110-height/2,6,height)
  }
  if(!audio.paused && !reduced.matches) frame=requestAnimationFrame(paint)
}
paint()
audio.onplaying = paint
audio.onerror = () => el('#track').textContent = 'Cannot play this file. Try another format.'
async function load(file){
  if(!file)return
  try{
    if(!engine && window.AudioContext){
      engine = new AudioContext()
      analyser = engine.createAnalyser()
      analyser.fftSize = 1024
      bins = new Uint8Array(analyser.frequencyBinCount)
      engine.createMediaElementSource(audio).connect(analyser).connect(engine.destination)
    }
    if(engine) await engine.resume()
    if(audio.src)URL.revokeObjectURL(audio.src)
    audio.src = URL.createObjectURL(file)
    audio.hidden = false
    el('#track').textContent = file.name
    await audio.play()
  }catch(err){
    if(err.name !== 'AbortError')el('#track').textContent = 'Press play or choose another audio file.'
  }
}
el('#pick').onclick = () => input.click()
input.onchange = () => {load(input.files[0]);input.value=''}
el('#deck').ondragover = e => e.preventDefault()
el('#deck').ondrop = e => {e.preventDefault();load(e.dataTransfer.files[0])}
