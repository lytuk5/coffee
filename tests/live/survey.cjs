require('./qa.cjs')(async ({page,go,login,test,assert})=>{
    for(const role of ['guest','member','admin']){
        const p=await page(1440)
        if(role==='member') await login(p,'survey_qa',true)
        if(role==='admin') await login(p)
        if(role==='guest') await test('category, sort and detail',async()=>{
            await go(p,'/Menu')
            const category=await p.locator('#menu-category option').nth(1).getAttribute('value')
            for(const [selector,value] of [['#menu-category',category],['#menu-sort','low'],['#menu-sort','high'],['#menu-sort','name']]){
                const [response]=await Promise.all([p.waitForNavigation(),p.selectOption(selector,value)])
                assert.equal(response.status(),200)
                assert.equal(await p.inputValue('#menu-category'),category)
                assert.equal(await p.inputValue(selector),value)
            }
            await go(p,'/Menu')
            const [response]=await Promise.all([p.waitForResponse(r=>r.request().isNavigationRequest() && new URL(r.url()).pathname.includes('Details')),p.locator('.menu-detail-link').first().click()])
            assert.equal(response.status(),200)
            assert(new URL(p.url()).pathname.includes('Details'))
        })
        if(role==='admin') await test('revenue date range',async()=>{
            const path='/AdminOrders/Revenue'
            const valid=await go(p,path+'?from=2025-01-01&to=2025-01-31')
            assert.equal(valid.status(),200)
            assert.equal(await p.inputValue('[name=from]'),'2025-01-01')
            const invalid=await go(p,path+'?from=2025-02-01&to=2025-01-31')
            assert.equal(invalid.status(),200)
            assert.equal(new URL(p.url()).search,'')
            assert.match(await p.innerText('body'),/366/)
        })
        const paths={
            guest:['/','/Menu','/Cart','/Orders','/Account/Login','/Account/Register','/Account/ForgotPassword'],
            member:['/Menu','/Account/Profile','/Addresses','/Cart','/Orders'],
            admin:['/Admin','/AdminOrders','/AdminOrders/Operations','/AdminOrders/Revenue','/PaymentSettings','/Account/Security','/Store']
        }
        for(const path of paths[role]) await test(role+' '+path,async()=>{
            const r=await go(p,path)
            assert.equal(r.status(),200)
            if(path!=='/') assert.equal(new URL(p.url()).pathname.toLowerCase(),path.toLowerCase())
            if(role==="guest")await p.locator("#app-root").waitFor({state:"attached"})
            for(const width of [320,1440]){
                await p.setViewportSize({width,height:800})
                await p.waitForTimeout(250)
                const extra=await p.evaluate(()=>document.documentElement.scrollWidth-innerWidth)
                assert(extra<=1,'horizontal overflow '+extra+'px at '+width)
            }
        })
    }
})