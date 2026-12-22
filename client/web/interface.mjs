const byId = id => document.getElementById(id)
const dialog = byId('interface')
const root = document.documentElement
const key = 'republic.interface.v1'
const status = byId('settingsStatus')
const full = byId('fullscreen')

function apply(values) {
  const size = ['100', '115', '130'].includes(values?.scale) ? values.scale : '100'
  byId('scale').value = size
  root.style.fontSize = size + '%'
  for (const option of ['contrast', 'reduced']) {
    byId(option).checked = values?.[option] === true
    root.classList.toggle(option, byId(option).checked)
  }
}

function save() {
  const values = {scale: byId('scale').value, contrast: byId('contrast').checked, reduced: byId('reduced').checked}
  apply(values)
  try { localStorage.setItem(key, JSON.stringify(values)) }
  catch { status.textContent = 'Preferences apply to this session only.' }
}

async function fullscreen(enable) {
  try {
    if (enable) await root.requestFullscreen()
    else if (document.fullscreenElement) await document.exitFullscreen()
  } catch { status.textContent = 'Fullscreen is unavailable in this browser window.' }
  full.checked = !!document.fullscreenElement
}

try { apply(JSON.parse(localStorage.getItem(key))) }
catch { apply(null) }
for (const id of ['scale', 'contrast', 'reduced']) byId(id).onchange = save
full.disabled = !document.fullscreenEnabled
full.onchange = () => fullscreen(full.checked)
document.addEventListener('fullscreenchange', () => { full.checked = !!document.fullscreenElement })
byId('openSettings').onclick = () => dialog.showModal()
byId('closeSettings').onclick = () => dialog.close()
byId('defaults').onclick = () => { apply(null); save(); fullscreen(false) }
document.addEventListener('keydown', event => {
  if (event.key !== 'F10' || event.repeat) return
  event.preventDefault()
  if (dialog.open) dialog.close()
  else dialog.showModal()
})
