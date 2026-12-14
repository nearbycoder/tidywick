const canvas = document.querySelector('#unity')
const loading = document.querySelector('#loading')
const statusLine = document.querySelector('#status')
const fill = document.querySelector('#fill')
const rail = document.querySelector('#rail')
const fig = document.querySelector('#fig')
const again = document.querySelector('#retry')
let failed = false
canvas.addEventListener('contextmenu', event => event.preventDefault())
const dir = 'Build/Tidywick.'
const version = '0.3.0'
const buildFile = file => dir + file + '?v=' + version + '-1'
function failure(error) {
  console.error(error)
  failed = true
  rail.hidden = true
  loading.classList.remove('ready')
  fig.classList.remove('awake')
  fig.src = '../images/desk/peek.webp'
  statusLine.textContent = 'The game couldn’t load. Check your connection and try again in a browser with WebGL 2.'
  again.href = location.href
  again.hidden = loading.hidden = false
  again.focus()
}
const loader = document.createElement('script')
loader.src = buildFile('loader.js')
loader.onerror = () => failure('Missing game loader')
loader.onload = async () => {
  try {
    if (!window.WebAssembly || !window.WebGL2RenderingContext) throw Error('WebGL 2 or WebAssembly unavailable')
    await createUnityInstance(canvas, {
      dataUrl: buildFile('data.unityweb'),
      frameworkUrl: buildFile('framework.js.unityweb'),
      codeUrl: buildFile('wasm.unityweb'),
      streamingAssetsUrl: 'StreamingAssets',
      companyName: 'nearbycoder',
      productName: 'Tidywick',
      productVersion: version,
      devicePixelRatio: Math.min(devicePixelRatio || 1, 2),
      autoSyncPersistentDataPath: true,
      showBanner: (message, type) => type === 'error' ? failure(message) : console.warn(message)
    }, progress => {
      if (failed) return
      const percent = Math.round(progress * 100)
      rail.setAttribute('aria-valuenow', percent)
      fill.style.width = Math.max(2, percent) + '%'
      if (progress > .82 && !fig.classList.contains('awake')) {
        statusLine.textContent = 'Waking up Fig…'
        fig.src = '../images/desk/wave.webp'
        fig.classList.add('awake')
      }
    })
    if (failed) return
    const address = new URL(location.href)
    if (address.searchParams.has("chapter")) {
      address.searchParams.delete("chapter")
      address.searchParams.set("play", "1")
      history.replaceState(null, "", address)
    }
    canvas.focus()
    loading.classList.add('ready')
    setTimeout(() => { if (!failed) loading.hidden = true }, 290)
  } catch (error) {
    failure(error)
  }
}
document.body.append(loader)
