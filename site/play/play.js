const canvas = document.querySelector('#unity')
const loading = document.querySelector('#loading')
const statusLine = document.querySelector('#status')
const fill = document.querySelector('#fill')
const dir = 'Build/Tidywick.'
const version = '0.2.0'
const buildFile = file => dir + file + '?v=' + version
function failure(error) {
  console.error(error)
  loading.hidden = false
  loading.classList.remove('ready')
  document.querySelector('#rail').hidden = true
  statusLine.textContent = 'The game couldn’t load. Check your connection and try again in a browser with WebGL 2.'
  if (!document.querySelector('#retry')) {
    const again = document.createElement('a')
    again.id = 'retry'
    again.href = location.href
    again.textContent = 'Try again'
    loading.append(again)
  }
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
      fill.style.width = Math.max(3, Math.round(100 * progress)) + '%'
      if (progress > .87) statusLine.textContent = 'Waking up Fig…'
    })
    const address = new URL(location.href)
    if (address.searchParams.has("chapter")) {
      address.searchParams.delete("chapter")
      address.searchParams.set("play", "1")
      history.replaceState(null, "", address)
    }
    canvas.focus()
    loading.classList.add('ready')
    setTimeout(() => { loading.hidden = true }, 350)
  } catch (error) {
    failure(error)
  }
}
document.body.append(loader)
