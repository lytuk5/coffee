require('./qa.cjs')(async({page,go,tab,login,token,post,init,add,checkout,fill,form,place,stock,status,count,order,latest,db,sql,one,val,base,test,assert})=>{

const p=await page(),a=await page(1440)
await login(a);await go(a,'/AdminOrders')
const item=await init(p)
const id=await place(p,item,1,true)
const amount=order(id).TotalAmount
async function report(no,content,sum,account='0000000000'){
 const r=await fetch(base+'/webhooks/sepay',{method:'POST',headers:{Authorization:'Apikey '+process.env.BankTransfer__WebhookApiKey,'Content-Type':'application/json'},body:JSON.stringify({id:no,transferType:'in',transferAmount:sum,accountNumber:account,content,gateway:'MB',transactionDate:new Date(Date.now()+25200000).toISOString().slice(0,19).replace('T',' ')})})
 assert.equal(r.status,200)
}
await test('34 two installments retained, no automatic settlement',async()=>{
 await report(101,'DH'+id,1000);await report(102,'DH'+id,amount-1000)
 assert.equal(val('select sum(Amount) from TransferReviews where OrderId=?',id),amount)
 assert.equal(order(id).TransferConfirmedAtUtc,null)
 await go(a,'/AdminOrders/Operations')
 assert.equal(await a.locator('[data-split-total]').first().getAttribute('data-split-total'),String(amount));assert.match(await a.innerText('body'),/SePay #101/);assert.match(await a.innerText('body'),/SePay #102/)
})
await test('extra duplicate callback',async()=>{
 await report(101,'DH'+id,1000)
 assert.equal(val('select count(*) from TransferReviews where TransactionId=101'),1)
})
await go(p,'/Menu')
const id2=await place(p,item,1,true)
await test('35 ambiguous allocation',async()=>{
 await report(103,'DH'+id+' DH'+id2,amount*2)
 assert.equal(val('select count(*) from TransferReviews where TransactionId=103 and OrderId is null'),1)
 assert.equal(order(id).TransferConfirmedAtUtc,null);assert.equal(order(id2).TransferConfirmedAtUtc,null)
})
await test('36 stored recipient account and wrong account review',async()=>{
 const acct=order(id2).BankTransferAccountNumber
 sql("UPDATE PaymentSettings SET BankCode='MB',AccountNumber='0000000009',BankName='QA',AccountName='QA'")
 await p.reload()
 assert.equal(order(id2).BankTransferAccountNumber,acct)
 assert((await p.innerText('body')).includes(acct))
 await report(104,'DH'+id2,amount,'0000000009')
 assert.equal(order(id2).TransferConfirmedAtUtc,null)
 await report(105,'DH'+id2,amount)
 assert.equal(order(id2).BankTransferTransactionId,105)
})
await test('manual confirmation keeps later notifications under review, even after refund',async()=>{
 // Simulate a shop enabling the webhook after this earlier order was created.
 sql('UPDATE Orders SET ManualTransfer=1 WHERE Id=?',id)
 await post(a,'/AdminOrders/ConfirmManualTransfer',{id})
 const when=order(id).TransferConfirmedAtUtc
 assert(when)
 await report(106,'DH'+id,amount)
 assert.match(val('SELECT Reason FROM TransferReviews WHERE TransactionId=106 AND OrderId=?',id),/xác nhận thủ công/)
 assert.equal(order(id).BankTransferTransactionId,null)
 await status(a,id,'Cancelled','Pending',{transferConfirmed:true})
 assert.equal(order(id).Status,1)
 await post(a,'/AdminOrders/Refund',{id,reference:'qa-manual-refund'})
 for(let i=0;i<2;i++)await report(107,'DH'+id,amount)
 assert.equal(val('SELECT count(*) FROM TransferReviews WHERE OrderId=? AND TransactionId=107 AND ResolvedUtc IS NULL',id),1)
 assert.equal(val('SELECT count(*) FROM OrderEvents WHERE OrderId=? AND IsRefund=1',id),1)
 assert.equal(order(id).BankTransferTransactionId,null)
 assert.equal(order(id).TransferConfirmedAtUtc,when)
})
await test('52 paid cancellation pending refund',async()=>{
 await status(a,id2,'Cancelled','Pending',{transferConfirmed:true})
 assert.equal(order(id2).Status,1)
 await go(a,'/AdminOrders/Operations')
 assert.equal(await a.locator('form[action*="Refund"] input[value="'+id2+'"]').count()+await a.locator('form[action*="Refund"][action*="'+id2+'"]').count(),1)
})
await test('53 duplicate refund',async()=>{
 await Promise.all([1,2].map(()=>post(a,'/AdminOrders/Refund',{id:id2,reference:'qa-refund'})))
 assert.equal(val('select count(*) from OrderEvents where OrderId=? and IsRefund=1',id2),1)
})
})
