require('./qa.cjs')(async ({page,go,login,test,assert})=>{
    const p=await page(390)
    const base=process.env.ASPNETCORE_URLS
    const read=async path=>{
        const res=await p.request.get(base+path,{maxRedirects:0})
        assert.equal(res.status(),200,path)
        return res.headers()
    }
    await test('guest pages keep private data out of caches and use a new script nonce per response',async()=>{
        const menu=(await go(p,'/Menu')).headers()
        const orders=await read('/Orders')
        for(const h of [menu,orders]){
            assert.equal(h['cache-control'],'private, no-store')
            assert.equal(h['referrer-policy'],'no-referrer')
            assert.equal(h['x-content-type-options'],'nosniff')
            assert.equal(h['x-frame-options'],'DENY')
            assert.equal(h['cross-origin-resource-policy'],'same-origin')
            assert.equal(h['cross-origin-opener-policy'],'same-origin-allow-popups')
            assert.match(h['permissions-policy'],/geolocation=\(self\)/)
            const csp=h['content-security-policy']
            for(const rule of ["frame-ancestors 'none'","frame-src 'none'","script-src-attr 'none'",
                "form-action 'self'","font-src 'self' https://fonts.gstatic.com",
                "connect-src 'self' "+base.replace('http:','ws:')]) assert.ok(csp.includes(rule),rule)
            assert.match(csp,/script-src 'self' 'nonce-[^']+';/)
        }
        assert.notEqual(menu['content-security-policy'],orders['content-security-policy'])
    })
    await test('versioned styles can be reused while plain assets require revalidation',async()=>{
        const css=await p.locator('link[href*="/css/global.css"]').first().getAttribute('href')
        assert.ok(css.startsWith('/css/global.css?v='))
        assert.equal((await read(css))['cache-control'],'public, max-age=31536000, immutable')
        assert.equal((await read('/css/global.css'))['cache-control'],'no-cache')
    })
    await test('authenticated admin responses are private and not stored',async()=>{
        await login(p)
        assert.equal((await read('/AdminOrders'))['cache-control'],'private, no-store')
    })
})
