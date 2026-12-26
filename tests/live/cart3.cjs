require('./qa.cjs')(async({page,go,tab,login,token,post,init,add,checkout,fill,form,place,stock,status,count,order,latest,db,sql,one,val,base,test,assert})=>{

const p=await page(1440),m=await page()
await login(p,'qa_member',true)
await login(m,'qa_member')
const id=await init(p);await go(m,'/Menu')
const qty=async t=>(await (await t.request.get(base+'/Cart/Summary')).json()).count
await test('08 simultaneous first cart',async()=>{
 await Promise.all([add(p,id),add(m,id)])
 assert.equal(await qty(p),2)
})
await go(p,'/Cart');await go(m,'/Cart')
const key=await p.locator('.cart-quantity-form [name=key]').first().inputValue()
await test('09 stale absolute quantity conflict',async()=>{
 const old=await qty(p), revision=(await (await p.request.get(base+'/Cart/Summary')).json()).revision
 await post(p,'/Cart/SetQuantity',{key,quantity:4,expectedQuantity:old,revision})
 await post(m,'/Cart/SetQuantity',{key,quantity:7,expectedQuantity:old,revision})
 assert.equal(await qty(p),4)
})
await test('extra simultaneous increment',async()=>{
 const n=await qty(p)
 await Promise.all([p,m].map(t=>post(t,'/Cart/Update',{key,delta:1})))
 assert.equal(await qty(p),n+2)
})
await test('stale remove preserves three items', async()=>{
 await post(p,'/Cart/SetQuantity',{key,quantity:1,expectedQuantity:await qty(p),revision:(await (await p.request.get(base+'/Cart/Summary')).json()).revision})
 await go(p,'/Cart')
 const revision=(await (await p.request.get(base+'/Cart/Summary')).json()).revision
 // Keep the independent QA connection reading the old snapshot across the HTTP write.
 // Always release it before checking the committed quantity from the next request.
 db.exec('BEGIN')
 try{
  assert.equal(val('SELECT COUNT(*) FROM CustomerCarts'),1)
  const write=await post(m,'/Cart/SetQuantity',{key,quantity:3,expectedQuantity:1,revision})
  assert.equal(write.status(),302)
 }finally{db.exec('ROLLBACK')}
 await post(p,'/Cart/Remove',{key,revision})
 assert.equal(await qty(m),3)
})
await test('older revision rejected even after quantity returns to three',async()=>{
 await go(p,'/Cart')
 const revision=await p.locator('form[action$="/Remove"] [name=revision]').first().inputValue()
 const current=async()=> (await (await m.request.get(base+'/Cart/Summary')).json()).revision
 await post(m,'/Cart/Update',{key,delta:1,revision})
 assert.equal(await qty(p),4)
 await post(m,'/Cart/Update',{key,delta:-1,revision:await current()})
 assert.equal(await qty(p),3)
 assert.notEqual(revision,await current())
 await post(p,'/Cart/Update',{key,delta:-1,revision})
 await post(p,'/Cart/Remove',{key,revision})
 assert.equal(await qty(p),3)
 await post(p,'/Cart/Remove',{key})
 assert.equal(await qty(p),3)
})
await test('07 stale checkout',async()=>{
 await checkout(p,id,0)
 await add(m,id)
 const r=await post(p,'/Cart/Checkout',await form(p))
 assert.equal(count(),0);assert.equal(stock(id),60)
 assert.equal(r.status(),200)
 assert.match(await r.text(),/Giỏ hàng đã thay đổi|Gi&#x1ECF;/)
})
// The second browser has finished its concurrent edits. Close it before rotating
// the test server's ephemeral keys so only the checkout browser retries its cookie.
await m.context().close()
await test('59 restart after commit before client follows redirect',async()=>{
 await checkout(p,id,0)
 const data=await form(p),n=await qty(p)
 const r=await post(p,'/Cart/Checkout',data)
 assert.equal(r.status(),302);assert.equal(count(),1)
 const before=latest().Id
 const ready=new Promise(r=>process.once('message',r))
 process.send('restart');assert.equal(await ready,'ready')
 await login(p,'qa_member')
 await go(p,'/Menu')
 const retry=await post(p,'/Cart/Checkout',data)
 assert.equal(retry.status(),302)
 assert.equal(count(),1);assert.equal(latest().Id,before);assert.equal(stock(id),60-n)
})
await test('60 back and replay same checkout',async()=>{
 await checkout(p,id)
 const data=await form(p)
 await p.click('[data-checkout-submit]');await p.waitForURL('**/Orders**')
 let n=count(),left=stock(id)
 await p.goBack({waitUntil:'domcontentloaded'})
 await go(p,'/Menu')
 await post(p,'/Cart/Checkout',data)
 assert.equal(count(),n);assert.equal(stock(id),left);assert.equal(await qty(p),0)
})
await test('10 old tab after logout and different login',async()=>{
 await checkout(p,id)
 await p.fill('#RecipientName','QA PRIVATE')
 const other=await tab(p.context());await go(other,'/Menu')
 await post(other,'/Account/Logout')
 await login(other,'admin')
 await p.bringToFront()
 await p.waitForTimeout(700)
 assert.notEqual(await p.locator('#RecipientName').evaluateAll(a=>a[0]?.value),'QA PRIVATE')
})
})
