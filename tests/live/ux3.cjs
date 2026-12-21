require('./qa.cjs')(async({page,go,tab,login,token,post,init,add,checkout,fill,form,place,stock,status,count,order,latest,db,sql,one,val,base,test,assert})=>{

const p=await page(360)
await p.addInitScript(()=>Object.defineProperty(window,'sessionStorage',{get(){throw new DOMException('storage blocked','SecurityError')}}))
const item=await init(p)
await test('12 storage blocked',async()=>{
 assert(await p.isVisible('[data-storage-warning]'));assert.match(await p.innerText('[data-storage-warning]'),/cookie/)
})
const sizes=db.prepare('select Label from MenuSizes where MenuItemId=?').all(item).map(r=>r.Label)
console.log('sizes',sizes)
sql('update MenuItems set StockQuantity=3 where Id=?',item)
const summary=async()=> (await (await p.request.get(base+'/Cart/Summary')).json()).count
await test('04 size cap',async()=>{
 assert(sizes.length>1);await add(p,item,2,sizes[0]);await add(p,item,2,sizes[1]);assert.equal(await summary(),2)
 await add(p,item,1,sizes[1]);assert.equal(await summary(),3)
})
await p.evaluate(()=>location.assign('/Cart/Checkout'));await p.waitForURL('**/Cart/Checkout')
await test('15 guest lookup hint',async()=>{
 assert.match(await p.innerText('#checkout-dialog'),/số điện thoại người nhận/)
})
await test('56 keyboard checkout',async()=>{
 const seen=[]
 for(let i=0;i<32;i++){
  const cur=await p.evaluate(()=>{const e=document.activeElement;return e.name||e.id||e.textContent.trim().slice(0,20)})
  if(cur==='RecipientName')await p.keyboard.insertText('QA User')
  if(cur==='RecipientPhone')await p.keyboard.insertText('0900000003')
  if(cur==='Address'){await p.keyboard.insertText('Test nearby');await p.waitForFunction(()=>!!document.querySelector('[name=RouteToken]').value)}
  seen.push(cur)
  if(await p.evaluate(()=>document.activeElement.matches('[data-checkout-submit]')))break
  await p.keyboard.press('Tab')
 }
 console.log('tabs',seen.join('/'))
 assert(seen.includes('RecipientPhone')&&seen.includes('Address'))
 assert(await p.evaluate(()=>document.activeElement.matches('[data-checkout-submit]:focus-visible')))
})
await test('55 reduced viewport 360x350',async()=>{
 await p.setViewportSize({width:360,height:350});await p.focus('#Address')
 await p.locator('[data-checkout-submit]').scrollIntoViewIfNeeded()
 await p.waitForTimeout(350)
 console.log('total',await p.innerText('#checkout-state'),await p.innerText('.checkout-dialog-total strong'));assert((await p.innerText('#checkout-state')).includes(await p.innerText('.checkout-dialog-total strong')));for(let sel of ['#checkout-state','[data-checkout-submit]']){
  const box=await p.locator(sel).boundingBox();console.log(sel,box)
  assert(await p.locator(sel).evaluate(e=>{const b=e.getBoundingClientRect();return e.contains(document.elementFromPoint(b.x+b.width/2,b.y+b.height/2))}));assert(box.y>=0&&box.y+box.height<=350&&box.x>=0&&box.x+box.width<=360)
 }
})
await p.setViewportSize({width:360,height:800})
await test('05 discontinued size on reorder',async()=>{
 await fill(p);await p.focus('[data-checkout-submit]');await p.keyboard.press('Enter')
 await p.waitForURL('**/Orders**')
 const id=latest().Id
 await post(p,'/Orders/Cancel',{id});assert.equal(order(id).Status,1)
 sql('DELETE FROM MenuSizes WHERE MenuItemId=? AND Label=?',item,sizes[1])
 await post(p,'/Orders/Reorder',{id});assert.equal(await summary(),2)
})
})
