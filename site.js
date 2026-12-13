'use strict'
const $ = selector => document.querySelector(selector)
const toggle = $('#menu-toggle')
const nav = $('#links')
const music = $('#music')
const volume = $('#volume')
const theater = $('#theater')
const movie = $('video')
const reduce = window.matchMedia('(prefers-reduced-motion: reduce)')

function menu(open) {
  toggle.setAttribute('aria-expanded', String(open))
  toggle.setAttribute('aria-label', open ? 'Close menu' : 'Open menu')
  toggle.querySelector('use').setAttribute('href', open ? '#cross' : '#menu')
}
toggle.addEventListener('click', () => menu(toggle.getAttribute('aria-expanded') !== 'true'))
document.addEventListener('click', event => {
  if (!toggle.contains(event.target)) menu(false)
})
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && toggle.getAttribute('aria-expanded') === 'true') {
    menu(false)
    toggle.focus()
  }
})
nav.addEventListener('focusout', event => {
  if (!nav.contains(event.relatedTarget) && event.relatedTarget !== toggle) menu(false)
})

function audioState() {
  const on = !music.paused
  volume.querySelector('use').setAttribute('href', on ? '#sound' : '#silent')
  volume.setAttribute('aria-pressed', String(on))
  volume.title = on ? 'Pause music' : 'Play music'
  volume.setAttribute('aria-label', volume.title)
}
music.volume = .55
music.addEventListener('play', audioState)
music.addEventListener('pause', audioState)
volume.addEventListener('click', () => {
  if (music.paused) music.play().catch(audioState)
  else music.pause()
})

let resumeMusic = false
$('#watch').addEventListener('click', event => {
  if (!theater.showModal) return
  event.preventDefault()
  resumeMusic = !music.paused
  music.pause()
  theater.showModal()
  movie.play().catch(() => movie.focus())
})
theater.addEventListener('click', event => {
  if (event.target === theater) theater.close()
})
theater.addEventListener('close', () => {
  movie.pause()
  movie.currentTime = 0
  if (resumeMusic) music.play().catch(audioState)
})

const compare = $('#reveal')
function reveal() {
  compare.parentNode.style.setProperty('--cut', compare.value + '%')
  compare.setAttribute('aria-valuetext', (100 - compare.valueAsNumber) + '% tidy')
}
compare.addEventListener('input', reveal)
reveal()

const choices = $('.destinations')
const buttons = []
function choose(index) {
  const [key, name, clue] = chapters[index]
  buttons.forEach((button, i) => {
    button.setAttribute('aria-pressed', String(i === index))
  })
  $('#number').textContent = 'Chapter ' + (index + 1)
  $('#chapter').textContent = name
  $('#clue').textContent = clue
  $('#jump').href = 'play/?play=1&chapter=' + (index + 1)
  $('#jump').setAttribute('aria-label', 'Play ' + name)
  $('#scene').src = 'images/chapters/' + key + '.webp'
  $('#scene').alt = 'An illustrated scene from ' + name
  if (choices.scrollWidth > choices.clientWidth) {
    const button = buttons[index]
    choices.scrollTo({
      left: button.offsetLeft - choices.offsetLeft - (choices.clientWidth - button.clientWidth) / 2,
      behavior: reduce.matches ? 'instant' : 'smooth'
    })
  }
}
chapters.forEach(([,name], index) => {
  const button = document.createElement('button')
  button.type = 'button'
  button.innerHTML = '<span></span><svg class="ico" aria-hidden="true"><use href="#arrow"/></svg>'
  button.firstElementChild.textContent = index + 1
  button.lastElementChild.before(document.createTextNode(name))
  button.addEventListener('click', () => choose(index))
  button.addEventListener('keydown', event => {
    const forward = ['ArrowDown','ArrowRight'].includes(event.key)
    const back = ['ArrowUp','ArrowLeft'].includes(event.key)
    if (!forward && !back) return
    event.preventDefault()
    const next = (index + (forward ? 1 : -1) + chapters.length) % chapters.length
    buttons[next].focus({preventScroll:true})
    choose(next)
  })
  choices.append(button)
  buttons.push(button)
})
$('#scale').textContent = chapters.length * 6 + ' rooms, ' + chapters.length + ' chapters. Start anywhere you like.'
choose(0)
