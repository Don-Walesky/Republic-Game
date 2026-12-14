import {simulate,shop} from './term.mjs'
const el=id=>document.getElementById(id)
const key='republic.nera.v1'
let terms=[{mode:'standard',items:[],votes:[]}]
let writable=true
try {
  const saved=JSON.parse(localStorage.getItem(key))
  if(saved!==null){
    if(!Array.isArray(saved)||!saved.length) throw Error()
    saved.forEach((term,i)=>{
      if(!Array.isArray(term.items)||!Array.isArray(term.votes)||!['standard','sandbox'].includes(term.mode)||
        (!simulate(term).result && i<saved.length-1)) throw Error()
    })
    terms=saved
  }
} catch { writable=false }
function save(){
  try { if(writable) localStorage.setItem(key,JSON.stringify(terms)) }
  catch { writable=false }
  render()
}
function button(parent,label,run,disabled=false){
  const b=document.createElement('button')
  b.textContent=label
  b.disabled=disabled
  b.onclick=run
  parent.append(b)
}
const delta=n=>n>0?'+'+n:n
function render(){
  if(!writable) el('warning').textContent='Storage unavailable or save unreadable. Playing in memory only.'
  const term=terms.at(-1), {mode,items,votes}=term
  const state=simulate(term)
  document.body.className=['walnut','maritime','gold'].filter((_,i)=>items.includes(shop[i][0])).join(' ')
  el('mode').textContent='Nera  /  '+mode+'  /  Offline'
  el('stats').innerHTML='<small>President Vale</small><span>Approval '+state.approval+'%</span><span>Treasury R'+state.funds+'m</span><span>Bello trust '+delta(state.trust)+'</span><span>Readiness '+state.readiness+'</span>'
  el('wire').textContent=state.stories.at(-1)?.headline??'NERA • Floods close the only paved route to the coast as Tala prepares for trade talks.'
  const desk=el('desk')
  if(state.issue){
    const [speaker,title,body,options]=state.issue
    desk.innerHTML='<small>0'+(votes.length+1)+' / 05　 '+speaker+'</small><h1>'+title+'</h1><p>'+body+'</p>'
    options.forEach(([name,cost,polls],i)=>button(desk,name+'　 '+delta(cost)+'m　 '+delta(polls)+' approval',()=>{
      votes.push(i)
      save()
    },state.funds+cost<0))
  } else {
    desk.innerHTML='<small>Election returns • '+state.support+'% for Vale</small><h1>'+state.result+'</h1><p>Review the national legacy below or replay the crisis.</p>'
    button(desk,'New standard term',()=>{
      terms.push({mode:'standard',votes:[],items:items.filter(id=>shop.slice(0,3).some(([k])=>k===id))})
      save()
    })
  }
  const offers=el('offers')
  offers.replaceChildren()
  if(!votes.length) button(offers,mode==='standard'?'Switch to private sandbox':'Return to standard and remove boost',()=>{
    term.mode=mode==='standard'?'sandbox':'standard'
    term.items=items.filter(id=>shop.slice(0,3).some(([k])=>k===id))
    save()
  })
  shop.forEach(([id,name,price],i)=>{
    const row=document.createElement('p')
    row.className='line'
    row.textContent=name+(['','','',' • +1 readiness for sanctions',' • +1 election point',' • +R1m starting funds'][i])
    const owned=items.includes(id)
    button(row,owned?'Equipped':'Buy · '+price+' demo credits',()=>{
      items.push(id)
      save()
    },owned||!!state.result||(i>=3&&(mode!=='sandbox'||votes.length>0||shop.slice(3).some(([k])=>items.includes(k)))))
    offers.append(row)
  })
  el('archive').innerHTML=terms.map((t,i)=>{
    const s=simulate(t)
    return '<p>Term '+(i+1)+' · '+t.mode+' · '+(s.result??'In office')+' · '+s.support+'% support · R'+s.funds+'m</p>'+
      s.stories.map(x=>'<p>'+x.choice+' ('+delta(x.cost)+'m, '+delta(x.polls)+' approval) — '+x.headline+'</p>').join('')
  }).reverse().join('')
}
render()
