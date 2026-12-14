// The lighthouse's six notes, recorded from the same instruments as the game.
// No audio context or note downloads until a visitor plays the music box.
;(() => {
  const keys = Array.from(document.querySelectorAll('.keys button'))
  const listen = document.querySelector('#listen')
  const message = document.querySelector('.song-error')
  const ambient = document.querySelector('#music')
  const samples = new Map()
  const ringing = new Set()
  const timers = new Map()
  let player
  let phrase = null
  let generation = 0

  async function prepare(pitch) {
    if (player.state !== 'running') await player.resume()
    if (!samples.has(pitch)) {
      const sound = fetch('notes/' + pitch + '.mp3')
        .then(result => {
          if (!result.ok) throw Error('Could not load note ' + pitch)
          return result.arrayBuffer()
        }).then(bytes => player.decodeAudioData(bytes))
      samples.set(pitch, sound)
    }
    return samples.get(pitch)
  }

  function light(key) {
    key.classList.add('sounding')
    clearTimeout(timers.get(key))
    timers.set(key, setTimeout(() => {
      key.classList.remove('sounding')
      timers.delete(key)
    }, 330))
  }

  function ring(sound, when) {
    const source = player.createBufferSource()
    source.buffer = sound
    source.connect(player.destination)
    ringing.add(source)
    source.onended = () => {
      source.disconnect()
      ringing.delete(source)
    }
    source.start(when)
  }

  function finish() {
    if (phrase) phrase.forEach(clearTimeout)
    phrase = null
    listen.querySelector('span').textContent = 'Hear the tune'
    ambient.volume = .55
  }

  function stop() {
    generation++
    finish()
    timers.forEach((timer, key) => {
      clearTimeout(timer)
      key.classList.remove('sounding')
    })
    timers.clear()
    ringing.forEach(source => source.stop())
  }

  async function play(key) {
    message.textContent = ''
    if (phrase) stop()
    const request = generation
    try {
      if (!player) player = new (window.AudioContext || window.webkitAudioContext)()
      if (key) {
        light(key)
        const sound = await prepare(key.dataset.pitch)
        if (request === generation) ring(sound, player.currentTime)
        return
      }
      stop()
      phrase = []
      const start = generation
      listen.querySelector('span').textContent = 'Stop the tune'
      ambient.volume = .14
      const notes = await Promise.all(keys.map(k => prepare(k.dataset.pitch)))
      if (start !== generation) return
      const beat = [0, .37, .74, 1.3, 1.67, 2.04]
      const first = player.currentTime + .05
      keys.forEach((button, i) => {
        ring(notes[i], first + beat[i])
        phrase.push(setTimeout(() => light(button), 50 + beat[i] * 1000))
      })
      phrase.push(setTimeout(finish, 3720))
    } catch {
      stop()
      samples.clear()
      message.textContent = 'The notes couldn’t load. Please try again.'
    }
  }

  keys.forEach(key => key.addEventListener('click', () => play(key)))
  listen.addEventListener('click', () => phrase ? stop() : play())
  document.querySelector('#watch').addEventListener('click', stop)
  document.addEventListener('visibilitychange', () => { if (document.hidden) stop() })
})()
