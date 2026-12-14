import test from 'node:test'
import assert from 'node:assert/strict'
import {simulate,shop} from './term.mjs'

test('all decision paths replay, with identical standard outcomes for every cosmetic set',()=>{
  const outcomes=new Set()
  for(let i=0;i<32;i++){
    const votes=Array.from({length:5},(_,j)=>(i>>j)&1)
    const state=simulate({votes})
    assert.ok(state.funds>=0)
    assert.equal(state.stories.length,5)
    outcomes.add(state.result)
    for(let mask=0;mask<8;mask++){
      const items=shop.slice(0,3).filter((_,j)=>mask&(1<<j)).map(([id])=>id)
      assert.deepEqual(simulate({votes,items}),state)
    }
  }
  assert.equal(outcomes.size,2)
})
test('private boosts never stack or enter standard play',()=>{
  const mode='sandbox'
  for(const [id] of shop.slice(3)){
    assert.throws(()=>simulate({items:[id]}))
    assert.throws(()=>simulate({mode,items:[id,'credit']}))
  }
  assert.equal(simulate({mode,items:['credit']}).funds,21)
  assert.equal(simulate({mode,items:['influence']}).support,51)
  assert.equal(simulate({mode,items:['defence']}).readiness,1)
  assert.throws(()=>simulate({votes:[0,0,0,0,0,1]}))
  assert.throws(()=>simulate({mode,items:['unknown']}))
})
