require('./qa.cjs')(async({page,go,tab,login,token,post,init,add,checkout,fill,form,place,stock,status,count,order,latest,db,sql,one,val,base,test,assert})=>{

const a=await page(1440),p=await page()
await login(a);await login(p,'net_test',true)
await go(a,'/AdminOrders')
const item=await init(p)
await test('59 cut response after commit, restart, retry',async()=>{
 await checkout(p,item)
 const data=await form(p), before=stock(item)
 let ack=false
 await p.route('**/Cart/Checkout',async r=>{
   const result=await r.fetch({maxRedirects:0})
   ack=result.status()===302&&count()===1
   await r.abort('connectionreset')
 },{times:1})
 await p.click('[data-checkout-submit]').catch(()=>{})
 await p.waitForTimeout(300)
 assert(ack)
 const saved=latest().Id
 const ready=new Promise(r=>process.once('message',r))
 process.send('restart');assert.equal(await ready,'ready')
 await p.context().clearCookies();await a.context().clearCookies()
 await login(p,'net_test');await go(p,'/Menu')
 const res=await post(p,'/Cart/Checkout',data)
 assert.equal(res.status(),302);assert.equal(count(),1);assert.equal(latest().Id,saved);assert.equal(stock(item),before-1)
})
await login(a);await go(a,'/AdminOrders')
await test('57 slow acknowledgement and another tab sending same review',async()=>{
 const id=latest().Id
 for(const s of ['Preparing','Shipping','Delivered'])await status(a,id,s)
 await go(p,'/Orders')
 const other=await tab(p.context());await go(other,'/Orders')
 await p.route('**/Menu/Review/**',async r=>{
  const response=await r.fetch({maxRedirects:0})
  await new Promise(done=>setTimeout(done,1200));await r.fulfill({response})
 })
 for(const t of [p,other]){
   await t.click('.order-review summary')
   await t.locator('.order-review-form label:has([value="5"])').first().click()
   await t.fill('.order-review-form textarea','QA test')
 }
 await Promise.all([p.click('.order-review-form button'),(async()=>{await other.waitForTimeout(450);await other.click('.order-review-form button')})()])
 assert.equal(val('select count(*) from MenuReviews'),1)
 await other.close()
})
await test('58 reconnect and check each id after reload',async()=>{
 await go(a,'/AdminOrders')
 const first=await place(p,item)
 await a.context().setOffline(true)
 await post(p,'/Orders/Cancel',{id:first,requestApproval:true})
 const ids=[]
 for(let n=0;n<3;n++)ids.push(await place(p,item))
 await a.context().setOffline(false)
 await a.waitForFunction(()=>document.querySelector('[data-latest]').textContent.includes('3 đơn chờ xử lý · 1 yêu cầu hủy'))
 // One earlier order was delivered. The Pending filter includes the cancellation,
 // while the notification reports that request separately.
 const counters=()=>a.locator('[data-order-count]').allTextContents()
 assert.deepEqual(await counters(),['5 đơn','4 đơn','0 đơn','1 đơn'])
 await a.reload()
 assert.deepEqual(await counters(),['5 đơn','4 đơn','0 đơn','1 đơn'])
 for(let id of [first,...ids])assert.equal(await a.locator('dialog#order-'+id).count(),1)
 assert.equal(await a.locator('dialog#order-'+first+' form[action*="ReviewCancellation"]').count(),1)
})
})
