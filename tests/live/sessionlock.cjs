require('./qa.cjs')(async ({page,go,tab,login,post,base,init,checkout,one,count,stock,assert})=>{
    const admin=await page(1440), buyer=await page(390)
    const name='QA_LockCheckout', reason='Tạm khóa để kiểm tra'
    await login(admin)
    await login(buyer,name,true)
    const id=await init(buyer)
    await go(admin,'/AdminAccounts?q='+name)
    async function toggle(lock=true){
        const before=one('SELECT Id AS id,LoginVersion AS version FROM CustomerAccounts WHERE UserName=?',name)
        await post(admin,'/AdminAccounts/'+(lock?'Lock':'Unlock'),{
            ...before,...(lock?{hours:1,reason}:{})
        })
        assert.equal(one('SELECT IsLocked AS flag FROM CustomerAccounts WHERE UserName=?',name).flag,Number(lock))
    }
    async function checkNotice(p){
        const dialog=p.locator('#session-lock[open]')
        await dialog.waitFor({timeout:4500})
        assert.equal(await dialog.locator('.login-lock-reason').innerText(),reason)
        assert(await dialog.locator('time').isVisible())
        assert.equal(await p.locator('#account-logout,#app-root,[data-cafe-chat]').count(),0)
        assert.equal(await p.evaluate(()=>sessionStorage.getItem('coffee.checkoutDraft')),null)
        assert(!(await p.context().cookies()).some(c=>c.name.endsWith('.Account')))
    }
    const scopeFor=async (p,scope)=>(await p.request.get(base+'/Cart/ViewScope',{
        headers:{'X-View-Scope':scope}
    })).json()
    const blockChat=route=>route.abort()
    await buyer.route('**/js/chat.js*',blockChat)
    await checkout(buyer,id)
    const original=[count(),stock(id)]
    const scope=await buyer.getAttribute('body','data-view-scope')
    await toggle()
    const [response]=await Promise.all([
        buyer.waitForNavigation({waitUntil:'domcontentloaded'}),
        buyer.click('[data-checkout-submit]')
    ])
    assert.equal(response.status(),200)
    await checkNotice(buyer)
    assert.deepEqual([count(),stock(id)],original)
    console.log('PASS lock during checkout shows the lock dialog without creating an order or changing stock')

    const guest=await page()
    assert.equal((await scopeFor(guest,scope)).locked,undefined)
    assert.equal((await scopeFor(buyer,'0'.repeat(64))).locked,undefined)
    assert.equal((await scopeFor(buyer,scope)).locked.notice.reason,reason)
    await toggle(false)
    assert.equal((await scopeFor(buyer,scope)).locked,undefined)
    console.log('PASS recovery requires the same browser, matching tab and currently active lock')

    await buyer.unroute('**/js/chat.js*',blockChat)
    await login(buyer,name)
    await checkout(buyer,id,0)
    const late=await tab(buyer.context())
    await late.route('**/js/chat.js*',blockChat)
    let release,started
    const gate=new Promise(r=>{release=r})
    const waiting=new Promise(r=>{started=r})
    await late.route('**/js/site.js*',async r=>{started();await gate;await r.continue()},{times:1})
    const loading=go(late,'/Menu')
    await waiting
    try {
        await buyer.fill('#Address','Test delayed shipping address')
        await toggle()
        await checkNotice(buyer)
    } finally { release() }
    const requests=[]
    buyer.on('request',req=>requests.push(new URL(req.url()).pathname))
    await loading
    await checkNotice(late)
    console.log('PASS a late tab retrieves the same notice after missing the broadcast')
    await buyer.evaluate(()=>window.dispatchEvent(new Event('online')))
    await buyer.waitForTimeout(5300)
    assert.deepEqual(requests.filter(p=>/^\/Cart\/(Shipping|Availability|Checkout)$/.test(p)),[])
    assert.deepEqual([count(),stock(id)],original)
    console.log('PASS no delayed shipping, preview or availability requests after logout')
})
