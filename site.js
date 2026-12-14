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

// Keep the first view small. Load just the selected room pair and
// change both sides together when a player quickly skips ahead.
const preview = $('#room-preview')
chapters.forEach(([, name], chapter) => {
  const group = document.createElement('optgroup')
  group.label = name
  const first = chapter * 6
  rooms.slice(first, first + 6).forEach(([, title, size], n) => {
    const i = first + n
    group.append(new Option((i + 1) + '. ' + title + ' · ' + size + ' items', String(i)))
  })
  preview.append(group)
})
let showing = 0
let request = 0
async function showRoom(index) {
  const next = (index + rooms.length) % rooms.length
  const [key, title, size] = rooms[next]
  const serial = ++request
  preview.value = String(next)
  const files = next === 0 ? ['images/before.webp', 'images/after.webp'] :
    ['images/piles/' + key + '.webp', 'play/StreamingAssets/rooms/' + key + '.jpg']
  $('#room-size').textContent = 'Opening ' + title + '…'
  try {
    await Promise.all(files.map(src => {
      const img = new Image()
      img.src = src
      return img.decode()
    }))
    if (request !== serial) return
    showing = next
    const before = $('.wipe .before')
    const after = $('.wipe img:first-child')
    before.src = files[0]
    after.src = files[1]
    before.alt = title + ' under ' + size + ' scattered objects'
    after.alt = title + ' after tidying'
    compare.setAttribute('aria-label', 'Compare the messy and tidy views of ' + title)
    $('#room-title').textContent = (next + 1) + '. ' + title
    $('#room-size').textContent = 'Slide to tidy ' + size + ' items'
  } catch {
    if (request !== serial) return
    preview.value = String(showing)
    $('#room-size').textContent = 'Couldn’t load that room. Try again.'
  }
}
$('#previous-room').addEventListener('click', () => showRoom(preview.selectedIndex - 1))
$('#next-room').addEventListener('click', () => showRoom(preview.selectedIndex + 1))
preview.addEventListener('change', () => showRoom(preview.selectedIndex))

const choices = $('.destinations')
const buttons = []
const books = [...document.querySelectorAll('.books button')]
const bookSize = 10
const lastChapter = books.map((_, i) => i * bookSize)
let selectedChapter = 0
$('#peek').addEventListener('click', () => {
  const first = selectedChapter * 6
  showRoom(first)
  $('.comparison').scrollIntoView({block:'center', behavior:reduce.matches ? 'instant' : 'smooth'})
  preview.focus({preventScroll:true})
})
books.forEach((book, i) => book.addEventListener('click', () => choose(lastChapter[i])))
function choose(index) {
  const [key, name, clue] = chapters[index]
  selectedChapter = index
  const book = Math.floor(index / bookSize)
  lastChapter[book] = index
  books.forEach((button, i) => button.setAttribute('aria-pressed', String(i === book)))
  buttons.forEach((button, i) => {
    button.hidden = Math.floor(i / bookSize) !== book
    button.setAttribute('aria-pressed', String(i === index))
  })
  $('#number').textContent = 'Chapter ' + (index + 1) + '   •   Rooms ' + (index * 6 + 1) + '–' + (index + 1) * 6
  $('#peek').setAttribute('aria-label', 'Preview rooms in ' + name)
  $('#chapter').textContent = name
  $('#clue').textContent = clue
  $('#jump').href = 'play/?play=1&chapter=' + (index + 1)
  $('#jump').setAttribute('aria-label', 'Play ' + name)
  $('#scene').src = 'images/chapters/' + key + '.webp'
  $('#scene').alt = 'An illustrated scene from ' + name
  if (choices.scrollWidth > choices.clientWidth) {
    const button = buttons[index]
    choices.scrollTo({
      left: button.offsetLeft - (choices.clientWidth - button.clientWidth) / 2,
      behavior: reduce.matches ? 'instant' : 'smooth'
    })
  }
}
chapters.forEach(([key,name], index) => {
  const button = document.createElement('button')
  button.type = 'button'
  const port = document.createElement('img')
  port.alt = ''
  port.fetchPriority = 'low'
  port.width = port.height = 188
  port.src = 'images/desk/ports/' + key + '.webp'
  const number = document.createElement('span')
  number.textContent = index + 1
  const label = document.createElement('strong')
  label.textContent = name
  button.append(number, port, label)
  button.addEventListener('click', () => choose(index))
  button.addEventListener('keydown', event => {
    const forward = ['ArrowDown','ArrowRight'].includes(event.key)
    const back = ['ArrowUp','ArrowLeft'].includes(event.key)
    if (!forward && !back) return
    event.preventDefault()
    const next = (index + (forward ? 1 : -1) + chapters.length) % chapters.length
    choose(next)
    buttons[next].focus({preventScroll:true})
  })
  choices.append(button)
  buttons.push(button)
})
$('#scale').textContent = chapters.length * 6 + ' rooms, ' + chapters.length + ' chapters. Pick any chapter to begin.'
choose(0)
