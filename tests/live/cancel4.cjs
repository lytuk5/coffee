require('./qa.cjs')(async({page,go,tab,login,token,post,init,add,checkout,fill,form,place,stock,status,count,order,latest,db,sql,one,val,base,test,assert})=>{

const p=await page(),a=await page(1440),b=await page(1250)
await login(p,'m_test',true);await login(a)
const item=await init(p)
await go(a,'/AdminOrders')
const cancel=async id=>{await post(p,'/Orders/Cancel',{id,requestApproval:true});return order(id).CancellationRequestId}
const approve=(admin,id,requestId,approve)=>post(admin,'/AdminOrders/ReviewCancellation',{id,requestId,paid:false,reported:false,approve})
await test('38 two separate admin sessions on original account, conflicting decisions and replay',async()=>{
 await login(b);await go(b,'/AdminOrders')
 for(const mode of ['race','reverse','allow','deny']){
  const id=await place(p,item),req=await cancel(id)
  assert(req)
  const n=stock(item)
  const decisions=()=>db.prepare("SELECT rowid,Actor,Detail FROM OrderEvents WHERE OrderId=? AND Actor='admin' ORDER BY rowid").all(id)
  assert.equal(decisions().length,0)
  const yes=()=>approve(a,id,req,true),no=()=>approve(b,id,req,false)
  if(mode==='race')await Promise.all([yes(),no()])
  if(mode==='reverse')await Promise.all([no(),yes()])
  if(mode==='allow')await yes()
  if(mode==='deny')await no()
  const o=order(id),events=decisions()
  const accepted=o.Status===1&&!o.CancellationDeniedUtc
  assert(accepted||(o.Status===0&&o.CancellationDeniedUtc))
  if(mode==='allow'||mode==='deny')assert.equal(accepted,mode==='allow')
  assert.equal(events.length,1)
  assert.equal(stock(item),n+Number(accepted))
  await Promise.all([yes(),no()])
  assert.deepEqual(decisions(),events)
  assert.deepEqual(order(id),o)
  assert.equal(stock(item),n+Number(accepted))
  console.log('original admin',mode,accepted?'accepted':'denied','events',events.length,'stock delta',stock(item)-n)
 }
})
await test('42 contact from refreshed card',async()=>{
 const id=await place(p,item);await cancel(id)
 const btn=p.locator('#order-'+id+' [data-contact-order]')
 await btn.waitFor({timeout:10500});await btn.click()
 await p.waitForSelector('#cafe-chat-panel:not([hidden])',{timeout:1500})
 assert((await p.inputValue('[name=message]')).includes(id.slice(-6).toUpperCase()))
 assert(order(id).CancellationRequestId);assert.equal(order(id).Status,0)
})
await go(p,'/Menu')
const wire=await place(p,item,1,true)
const h=await tab(p.context());await go(h,'/Orders')
await test('32 drop acknowledgement after bank report POST',async()=>{
 await p.route('**/Orders/ReportTransfer*',async r=>{await r.fetch({maxRedirects:0});await r.abort('internetdisconnected')},{times:1})
 await p.goto(base+'/Orders')
 await p.click('#order-'+wire+' [action*="ReportTransfer"] button').catch(()=>{})
 await p.waitForTimeout(300)
 assert(order(wire).TransferReportedAtUtc)
 await go(p,'/Orders')
 assert.match(await p.innerText('#order-'+wire),/không chuyển lại/i)
 assert.equal(order(wire).TransferConfirmedAtUtc,null)
})
await test('31 report without cancellation updates second tab',async()=>{
 await h.waitForSelector('#order-'+wire+'[data-reported="1"]',{timeout:11000})
 assert.equal(await h.locator('#order-'+wire+' a[href*="/Orders/Payment/"]').count(),0)
 assert.equal(order(wire).CancellationRequestId,null)
})
await h.close();await go(p,'/Menu')
for(const [label,member,width] of [['guest mobile',false,360],['member desktop',true,1440]]){
 await test('two-tab QR cancellation and in-time rejection '+label,async()=>{
  const buyer=await page(width)
  if(member)await login(buyer,'qr_test',true)
  await go(buyer,'/Menu')
  const id=await place(buyer,item,1,true)
  const payment='/Orders/Payment/'+id,qr=base+'/Orders/TransferQr/'+id
  const view=await tab(buyer.context())
  const state=async()=> (await buyer.request.get(base+'/Orders/PaymentStatus/'+id)).json()
  const left=stock(item)
  try{
   await go(view,payment)
   await view.waitForFunction(()=>document.querySelector('.pay-square img')?.naturalWidth>0)
   assert.equal((await state()).awaiting,true)
   await post(buyer,'/Orders/Cancel',{id,requestApproval:true})
   const req=order(id).CancellationRequestId
   assert(req)
   assert.equal((await state()).awaiting,false)
   assert.equal((await buyer.request.get(qr)).status(),404)
   assert.equal((await buyer.request.get(base+payment,{maxRedirects:0})).status(),302)
   await view.waitForURL(u=>u.pathname==='/Orders',{timeout:15000})
   assert.equal(await view.locator('.pay-square img').count(),0)
   assert.equal(await view.locator('#order-'+id+' a[href*="/Orders/Payment/"]').count(),0)
   await approve(a,id,req,false)
   assert(order(id).CancellationDeniedUtc)
   assert.equal((await state()).awaiting,true)
   await go(view,payment)
   await view.waitForFunction(()=>document.querySelector('.pay-square img')?.naturalWidth>0)
   assert.equal(stock(item),left)
   assert.equal(order(id).TransferConfirmedAtUtc,null)
  }finally{await view.close();await buyer.close()}
 })
}
await test('39 rejection after expiry',async()=>{
 const id=await place(p,item,1,true)
 const req=await cancel(id)
 sql("UPDATE Orders SET CreatedAtUtc=datetime('now','-17 minutes') WHERE Id=?",id)
 await approve(a,id,req,false)
 assert(order(id).CancellationDeniedUtc)
 await go(p,'/Orders')
 assert.match(await p.innerText('#order-'+id),/hết hạn/)
 assert.equal((await p.request.get(base+'/Orders/TransferQr/'+id)).status(),404)
})
await test('38 stale reviewer screen shows a conflict and preserves the winning decision',async()=>{
 const buyer=await page(360),first=await page(1440),second=await page(1280)
 try{
  await login(buyer,'ui_decisions',true)
  await login(first)
  await login(second)
  const product=await init(buyer)
  for(const accept of [true,false]){
   const key=await place(buyer,product)
   await post(buyer,'/Orders/Cancel',{id:key,requestApproval:true})
   const request=order(key).CancellationRequestId
   assert(request)
   const left=stock(product)
   const events=()=>db.prepare("SELECT Actor,Detail FROM OrderEvents WHERE OrderId=? AND Actor='admin'").all(key)
   const open=async browser=>{
    await go(browser,'/AdminOrders')
    await browser.locator('[data-show-dialog="order-'+key+'"]:visible').first().click()
    const dialog=browser.locator('dialog#order-'+key+'[open]')
    assert.equal((await dialog.locator('[name=requestId]').inputValue()).toLowerCase(),request.toLowerCase())
    return dialog
   }
   const [fresh,stale]=await Promise.all([open(first),open(second)])
   const decide=async(browser,dialog,yes)=>{
    const [response]=await Promise.all([
      browser.waitForResponse(r=>r.url().includes('/AdminOrders/ReviewCancellation')&&r.request().method()==='POST'),
      dialog.getByRole('button',{name:yes?'Duyệt hủy':'Từ chối hủy',exact:true}).click()
    ])
    assert.equal(response.status(),302)
   }
   await decide(first,fresh,accept)
   await first.getByText(accept?'Đã duyệt hủy và cập nhật tồn kho.':'Đã từ chối yêu cầu hủy. Đơn tiếp tục được xử lý.',{exact:false}).first().waitFor({state:'visible'})
   const saved=order(key),audit=events()
   assert.equal(saved.Status,accept?1:0)
   assert.equal(Boolean(saved.CancellationDeniedUtc),!accept)
   assert.equal(audit.length,1)
   assert.equal(stock(product),left+Number(accept))
   await decide(second,stale,!accept)
   const warning=second.locator('.toast-error[role=alert]')
   await warning.waitFor({state:'visible'})
   const message=await warning.innerText()
   assert.doesNotMatch(message,/sao kê/i,'COD conflict should not require a bank statement')
   assert.match(message,/Không áp dụng quyết định này.*kiểm tra lại đơn và trạng thái thanh toán/i)
   assert.deepEqual(order(key),saved)
   assert.deepEqual(events(),audit)
   assert.equal(stock(product),left+Number(accept))
   assert.equal(await second.locator('dialog#order-'+key+' [name=approve]').count(),0)
  }
 }finally{await Promise.all([buyer.close(),first.close(),second.close()])}
})
})
