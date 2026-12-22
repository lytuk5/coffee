require('./qa.cjs')(async({page,tab,go,login,init,checkout,add,count,stock,sql,val,test,assert,latest})=>{
    const revise=()=>sql('UPDATE OnlineSettings SET Revision=?',require('node:crypto').randomUUID().toUpperCase())
    for(const mode of ['reconnect','explicit','background']){
        const reapply=mode!=='reconnect'
        const title=mode==='background'?'apply during automatic refresh':reapply?'explicit reapply without polling or reconnect':'voucher preview response races with editing and reconnect'
        await test(title,async()=>{
            const p=await page(360)
            const previous=val('SELECT Coupons FROM OnlineSettings')
            let release
            const gate=new Promise(resolve=>{release=resolve})
            try{
                sql("UPDATE OnlineSettings SET Coupons='SALE=10'")
                revise()
                const id=await init(p)
                await checkout(p,id)
                const n=count(),left=stock(id)
                const b=await tab(p.context())
                await go(b,'/Menu')
                await add(b,id,1)
                await b.close()
                revise()
                await p.evaluate(()=>window.dispatchEvent(new Event('online')))
                const accept=p.locator('[data-accept-cart]')
                await accept.waitFor({state:'visible',timeout:14000})
                const total=async()=>Number((await p.innerText('.checkout-dialog-total strong')).replace(/\D/g,''))
                const full=await total()
                assert(full>0)
                const stopPolling=async()=>{
                    const endpoint=await p.getAttribute('[data-availability]','data-availability')
                    await p.route(new URL(endpoint,p.url()).href,r=>r.abort())
                }
                const requests=[]
                await p.route('**/Cart/Checkout',async route=>{
                    if(route.request().headers()['x-checkout-refresh']!=='1')return route.continue()
                    requests.push(route.request().postData())
                    if(requests.length===1)await gate
                    await route.continue()
                })
                const sent=p.waitForRequest(r=>r.headers()['x-checkout-refresh']==='1')
                if(mode==='background'){
                    revise()
                    await p.evaluate(()=>window.dispatchEvent(new Event('online')))
                    await sent
                    await stopPolling()
                }else{
                    if(reapply)await stopPolling()
                    await p.fill('#Voucher','BADCODE')
                    await p.click('[data-preview]')
                    await sent
                }
                await p.fill('#Voucher','SALE')
                await p.fill('#Note','Giao tại sảnh B')
                if(reapply){
                    await p.click('[data-preview]')
                    await p.click('[data-preview]')
                }
                assert.equal(requests.length,1)
                assert(await accept.isDisabled())
                const first=p.waitForResponse(r=>r.request().headers()['x-checkout-refresh']==='1')
                release()
                assert.equal((await first).status(),200)
                if(reapply){
                    await p.waitForSelector('[data-accept-cart]:enabled',{timeout:4000}).catch(async()=>{
                        throw Error('reapply stalled, preview requests='+requests.length+' '+await p.innerText('[data-availability]'))
                    })
                    assert.equal(requests.length,2)
                    assert(requests[1].includes('SALE'))
                    for(const body of requests)for(const key of ['RecipientName','RecipientPhone','Note'])
                        assert(!body.includes('name="'+key+'"'))
                }else{
                    await p.waitForFunction(()=>document.querySelector('[data-availability]').textContent.includes('Thông tin đã thay đổi') ||
                        Number(document.querySelector('[name=QuotedVoucher]').value)>0)
                    await p.evaluate(()=>window.dispatchEvent(new Event('online')))
                    await p.waitForSelector('[data-accept-cart]:enabled',{timeout:12000})
                }
                assert(await p.isHidden('#voucher-error'))
                assert.equal(await p.inputValue('#Voucher'),'SALE')
                assert.equal(count(),n)
                assert.equal(stock(id),left)
                assert.equal(await p.inputValue('#Note'),'Giao tại sảnh B')
                const discount=Number(await p.inputValue('[name=QuotedVoucher]'))
                assert(discount>0)
                assert.equal(await total(),full-discount)
                assert(await p.isDisabled('[data-checkout-submit]'))
                assert.match(await p.innerText('[data-review-message]'),/từ 1 thành 2 phần/)
                await accept.click()
                assert.equal(count(),n)
                assert.equal(stock(id),left)
                await p.click('[data-checkout-submit]')
                await p.waitForURL('**/Orders**')
                assert.equal(count(),n+1)
                assert.equal(latest().TotalAmount,full-discount)
                assert.equal(stock(id),left-2)
            }finally{
                release()
                await p.close()
                sql('UPDATE OnlineSettings SET Coupons=?',previous)
                revise()
            }
        })
    }
})
