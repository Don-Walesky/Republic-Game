// Offline classroom scenario. Only signed decisions are replayed.
export const shop = [
  ['office','Walnut panelling',3], ['flag','Maritime colours',2], ['seal','Gold state seal',2],
  ['defence','Readiness reserve',3], ['influence','Coalition organiser',3], ['credit','Development grant',3]
]
const assists = ['defence','influence','credit']
export function simulate({mode='standard',items=[],votes=[]}={}) {
  if (!['standard','sandbox'].includes(mode) || !Array.isArray(items) || !Array.isArray(votes))
    throw Error('Invalid term')
  const owned = new Set(items)
  const aid = items.filter(id=>assists.includes(id))
  if (owned.size !== items.length || items.some(id=>!shop.some(([key])=>key===id)) ||
      aid.length > (mode==='sandbox'?1:0)) throw Error('Invalid purchases')
  let funds=20+(owned.has('credit')?1:0), approval=50, trust=0, trade=false
  let readiness=owned.has('defence')?1:0
  const stories=[]
  function agenda() {
    switch(stories.length) {
      case 0: return ['Finance minister • Ada Bello','The road we promised',
        'Flooding cut the farms off from port. Bello wants the road open before the grain talks.',
        [['Fund the road',-8,6,1,'Road crews reconnect the grain belt. Bello backs the president.'],
         ['Protect reserves',0,-4,-1,'Farmers march on the capital. Bello distances herself.']]]
      case 1: return ['Shipping chair • Leon Okafor','Grain for fuel',
        'Tala needs our grain. Its refineries can supply diesel. Okafor wants exclusive shipping rights.',
        [['Sign the corridor',trust>0?5:2,-2,0,'Tala sends diesel as grain leaves port. Domestic prices rise.'],
         ['Keep grain at home',-3,4,0,'Bread prices fall. Tala seeks a new supplier.']]]
      case 2: return ['RGNN correspondent • Mina Lau','Who stood to gain?',
        trade?'Lau requests the shipping contract. Okafor threatens to pull his support.':'Lau wants the fuel import invoices. Bello fears a scandal.',
        [['Open the books',-2,5,-1,'RGNN publishes the accounts. Voters welcome scrutiny.'],
         ['Decline comment',0,-5,1,'Reform calls for hearings after the palace refuses disclosure.']]]
      case 3: return ['Tala summit • President Sori','The strait dispute',
        trade?'Sori threatens to block the fuel corridor over port fees.':'Sori wants guaranteed grain access in exchange for lower fuel duties.',
        [['Negotiate a pact',-4,3,1,'Tala and Nera agree on joint port fees and mutual access.'],
         ['Impose sanctions',trade?-7:-2,readiness?3:1,-1,'Tala retaliates. Importers pay more for diesel.']]]
      case 4: return ['Reform challenger • Ivo Sen','The final address',
        'Sen campaigns on household costs. You need more than 50% to keep office. Bello can rally voters if she trusts you.',
        [['Stand with Bello',0,Math.sign(trust)*4,0,trust>0?'Bello campaigns in the grain belt.':trust<0?'Bello refuses to appear.':'Bello stays neutral.'],
         ['Campaign alone',0,1,0,'The president takes questions at the market.']]]
    }
  }
  for (const index of votes) {
    const issue=agenda()
    if (!issue || ![0,1].includes(index)) throw Error('Invalid decision')
    const [choice,cost,polls,relationship,headline]=issue[3][index]
    if (funds+cost<0) throw Error('Insufficient funds')
    if(stories.length===1) trade=index===0
    funds+=cost
    approval+=polls
    trust+=relationship
    stories.push({choice,headline,cost,polls})
  }
  const support=approval+(owned.has('influence')?1:0)
  return {funds,approval,trust,stories,issue:agenda(),support,readiness,
    result:stories.length===5?(support>50?'President Vale re-elected':'Sen wins. Vale leaves office.'):null}
}
