require('./qa.cjs')(async ({page, login, init, checkout, form, post, stock, count, order, latest, sql, val, go, base, test, assert}) => {
    const left = await page(360), right = await page(1280)
    const id = await init(left)
    await go(right, '/Menu')
    sql('UPDATE MenuItems SET StockQuantity=1 WHERE Id=?',id)
    await test('X01 two guest sessions compete for the last item', async () => {
        for (const p of [left, right]) {
            await post(p,'/Cart/Add',{itemId:id,size:'M',quantity:1})
            await p.evaluate(()=>location.assign('/Cart/Checkout'))
            await p.waitForSelector('#Address')
            await p.fill('#RecipientName','QA guest')
            await p.fill('#RecipientPhone','0900000003')
            await p.fill('#Address','Test nearby')
            await p.waitForFunction(()=>!!document.querySelector('[name=RouteToken]').value)
        }
        const requests = await Promise.all([form(left),form(right)])
        const replies = await Promise.all([left,right].map((p,i)=>post(p,'/Cart/Checkout',requests[i])))
        assert.equal(replies.filter(r=>r.headers().location?.includes('/Orders')).length,1)
        assert.equal(stock(id),0)
        assert.equal(count(),1)
        assert.equal(val('select sum(Quantity) from OrderItems'),1)
    })
    await test('X02 unconfigured admin record cannot break primary login or notifications', async () => {
        sql("INSERT INTO AdminAccounts(UserName,PasswordHash,LoginVersion) SELECT 'inactive_qa',PasswordHash,0 FROM AdminAccounts WHERE UserName='admin'")
        const admin=await page(1440)
        await login(admin)
        await go(admin,'/AdminOrders')
        await admin.waitForSelector('[data-latest]:visible')
        assert.equal(await admin.locator('dialog#order-'+latest().Id).count(),1)
        await go(admin,'/Account/Security')
        assert.equal(await admin.locator('#account-logout').count(),1)
    })
    await test('X03 unrelated guest cannot cancel or view private support', async () => {
        const outsider=await page()
        await go(outsider,'/Menu')
        const key=latest().Id
        const result=await outsider.request.get(base+'/DeliverySupport/Index/'+key)
        assert.equal(result.status(),404)
        const response=await outsider.request.post(base+'/Orders/Cancel',{form:{
            id:key,__RequestVerificationToken:await outsider.locator('input[name=__RequestVerificationToken]').first().inputValue()
        },maxRedirects:0})
        assert(response.status()<500)
        assert.equal(order(key).Status,0)
        assert.equal(stock(id),0)
    })

    for(const [width,height,offset] of [[360,340],[320,300],[375,320],[412,360],[360,310,90]]) await test(width+'x'+height+' X04 touch checkout while visual viewport shrinks', async () => {
        const {chromium}=require('playwright-core')
        const browser=await chromium.launch(require('./opts.cjs'))
        try {
            const context=await browser.newContext({isMobile:true,hasTouch:true,viewport:{width,height:780}})
            await context.route(/^https?:\/\/(?!127\.0\.0\.1:39571)/,r=>r.abort())
            const p=await context.newPage()
            p.setDefaultTimeout(10000)
            const product=await init(p)
            await post(p,'/Cart/Add',{itemId:product,size:'M',quantity:1})
            await p.evaluate(()=>location.assign('/Cart/Checkout'))
            await p.fill('#RecipientName','Mobile QA')
            await p.fill('#RecipientPhone','0900000003')
            await p.tap('#Address')
            await p.keyboard.insertText('Test nearby')
            await p.waitForFunction(()=>document.querySelector('[name=RouteToken]')?.value)
            if(offset===undefined)await p.setViewportSize({width,height})
            else await p.evaluate(({height,offset})=>{
                // Keyboard shrinks and pans only the visual viewport.
                Object.defineProperties(visualViewport,{height:{value:height},offsetTop:{value:offset}})
                visualViewport.dispatchEvent(new Event('resize'))
                visualViewport.dispatchEvent(new Event('scroll'))
            },{height,offset})
            await p.waitForTimeout(500)
            const info=await p.evaluate(()=>{
                const visible=e=>{
                    const b=e.getBoundingClientRect()
                    return b.top>=visualViewport.offsetTop && b.bottom<=visualViewport.offsetTop+visualViewport.height &&
                        e.contains(document.elementFromPoint(b.x+b.width/2,b.y+b.height/2))
                }
                const state=document.querySelector('#checkout-state')
                return {focused:document.activeElement.id, height:visualViewport.height,
                    total:visible(state)&&!!document.querySelector(".checkout-dialog-total strong").textContent.trim()&&state.textContent.includes(document.querySelector('.checkout-dialog-total strong').textContent),
                    submit:visible(document.querySelector('[data-checkout-submit]'))}
            })
            console.log('mobile measurements',info)
            assert.equal(info.focused,'Address')
            assert(info.total&&info.submit)
            await p.tap('[data-checkout-submit]')
            await p.waitForURL('**/Orders**')
        } finally { await browser.close() }
    })
    await test('X05 composing address waits for commit',async()=>{
        const p=await page(360)
        await checkout(p,await init(p))
        const session=await p.context().newCDPSession(p)
        const requests=[]
        p.on('request',r=>{if(new URL(r.url()).pathname==='/Cart/Shipping')requests.push(r.url())})
        await p.focus('#Address')
        await p.locator('#Address').selectText()
        const draft='Đường Nguyễn'
        await session.send('Input.imeSetComposition',{text:draft,selectionStart:draft.length,selectionEnd:draft.length})
        assert.equal(await p.inputValue('#Address'),draft)
        assert.equal(await p.inputValue('[name=RouteToken]'),'')
        assert(await p.isDisabled('[data-checkout-submit]'))
        await p.waitForTimeout(1200)
        assert.equal(requests.length,0,'draft address should stay local')
        // A shop refresh or a voucher reset may ask for a quote outside the key event handler.
        await p.evaluate(()=>{
            const v=document.querySelector('[name=Voucher]')
            const original=v.value
            for(const value of ['TEMP',original]){
                v.value=value
                v.dispatchEvent(new Event('input',{bubbles:true}))
            }
        })
        await p.waitForTimeout(1000)
        assert.equal(requests.length,0,'voucher reset during composition must not send a draft')
        assert.equal(await p.inputValue('[name=RouteToken]'),'')
        assert(await p.isDisabled('[data-checkout-submit]'))
        await session.send('Input.insertText',{text:'Test nearby'})
        assert.equal(await p.inputValue('#Address'),'Test nearby')
        await p.waitForFunction(()=>document.querySelector('[name=RouteToken]').value)
        await p.waitForTimeout(950)
        assert.equal(requests.length,1)
        assert(await p.isEnabled('[data-checkout-submit]'))
        assert.equal(await p.evaluate(()=>document.activeElement.id),'Address')
        await p.close()
    })
})
