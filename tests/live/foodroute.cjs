require('./qa.cjs')(async ({page,go,test,assert,add,fill,form,post,count,sql,login,base,token,latest}) => {
    const checkMenu = async p => {
        await p.waitForSelector('#thuc-don > .view-header + .menu-toolbar')
        assert.equal(await p.locator('#menu-destination,[data-estimate-box],[src*="delivery-estimate"],[href*="delivery-estimate"]').count(), 0)
        assert(!await p.getByText('Xem phí giao đến chỗ bạn').count())
        assert(await p.isVisible('#menu-search'))
        assert(await p.isVisible('#menu-category'))
        assert(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1))
    }
    await test('menu goes straight to filters at phone and desktop widths, including search results', async () => {
        const p = await page(320)
        const before = count()
        const requests = []
        p.on('request', r => { if (/delivery-estimate|\/Cart\/(Estimate|Shipping)/i.test(r.url())) requests.push(r.url()) })
        await go(p,'/Menu#thuc-don')
        await checkMenu(p)
        await p.setViewportSize({width:1280,height:844})
        await go(p,'/Menu?q=bac+xiu#thuc-don')
        await checkMenu(p)
        assert.deepEqual(requests, [])
        assert.equal(count(), before)
        await p.close()
    })
    await test('checkout ignores legacy menu choices, calculates a fresh fee and places an order', async () => {
        const p = await page(390)
        try {
            await go(p,'/Menu')
            await p.evaluate(() => sessionStorage.setItem('coffee.menuDestination', JSON.stringify({
                scope:document.body.dataset.viewScope, label:'Test nearby', id:'legacy', until:Date.now()+600000
            })))
            await add(p,'bac-xiu')
            sql('UPDATE OnlineSettings SET PricePerKm=6000,Revision=?',require('node:crypto').randomUUID().toUpperCase())
            await go(p,'/Cart/Checkout')
            assert.equal(await p.inputValue('#Address'),'')
            await fill(p,'Test street')
            const data = await form(p)
            assert.equal(data.Address,'Test street')
            assert.equal(data.QuotedFee,'20400')
            await p.click('[data-checkout-submit]')
            await p.waitForURL('**/Orders**')
            assert.equal(latest().TotalAmount,49400)
        } finally {
            sql('UPDATE OnlineSettings SET PricePerKm=5000,Revision=?',require('node:crypto').randomUUID().toUpperCase())
            await p.close()
        }
    })
    await test('estimate cannot authorize checkout and is unavailable while paused', async () => {
        const p = await page(1280)
        try {
            await go(p,'/Menu')
            const result = await (await post(p,'/Cart/Estimate',{address:'Test street'})).json()
            assert.equal(result.fee,17000)
            assert(!result.token && !result.deliveryPin)
            sql('UPDATE OnlineSettings SET Paused=1')
            const r = await p.request.post(base+'/Cart/Estimate',{form:{address:'Test street',__RequestVerificationToken:await token(p)}})
            assert.equal(r.status(),400)
            await go(p,'/Menu')
            await checkMenu(p)
        } finally {
            sql('UPDATE OnlineSettings SET Paused=0')
            await p.close()
        }
    })
    await test('member menu omits address fields and checkout still rejects distant destinations', async () => {
        const p = await page(390)
        await login(p,'choosebuyer',true)
        await go(p,'/Menu')
        await checkMenu(p)
        await add(p,'bac-xiu')
        await go(p,'/Cart/Checkout')
        assert.equal(await p.inputValue('#Address'),'')
        await p.fill('#Address','Ben xe An Suong')
        await p.getByText(/vượt giới hạn/).first().waitFor()
        assert.equal((await form(p)).RouteToken,'')
        await p.close()
    })
})
