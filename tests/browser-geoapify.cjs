const {chromium}=require("playwright-core"), assert=require("node:assert/strict");
(async()=>{
    const base=process.env.ASPNETCORE_URLS
    assert(/^http:\/\/127\.0\.0\.1:\d+$/.test(base))
    assert.equal(process.env.Delivery__Provider,"Geoapify")
    const browser=await chromium.launch({channel:"chrome",headless:true})
    try {
        const started=Date.now()
        for(const width of [390,1440]){
            // The shipping endpoint permits 12 calls per minute per client.
            if(width===1440) await new Promise(resolve=>setTimeout(resolve,Math.max(0,62000-(Date.now()-started))))
            const page=await browser.newPage({viewport:{width,height:844},permissions:[]})
            page.setDefaultTimeout(18000)
            await page.goto(base+"/Menu")
            await page.locator("[data-mode=buyNow]").first().click()
            await page.click("#modal-confirm")
            await page.waitForSelector("#Address")
            await page.locator("#checkout-dialog .shipping-info summary").waitFor()
            assert.equal(await page.locator('#checkout-dialog a[href="https://www.geoapify.com/"], #checkout-dialog a[href*="openstreetmap.org/copyright"]').count(),0)
            async function quote(text){
                const pending=page.waitForResponse(r=>r.url().endsWith("/Cart/Shipping"))
                await page.fill("#Address",text)
                const response=await pending
                assert.notEqual(response.status(),429,"Shipping test exceeded the rate limit")
                return response.json()
            }
            const result=await quote("Bưu điện Trung tâm Sài Gòn")
            assert(result.meters>0 && result.meters<10000,result.error)
            assert.equal(result.fee,5*result.meters)
            await page.waitForFunction(()=>!!document.querySelector("[name=RouteToken]").value)
            assert(await page.isEnabled("[data-checkout-submit]"))
            console.log("PASS",width,result.meters,"m",result.fee,"VND")
            const ambiguous=await quote("Chợ Bến Thành")
            assert.match(ambiguous.error,/trùng tên/)
            assert.equal(await page.inputValue("[name=RouteToken]"),"")
            assert(await page.isDisabled("[data-checkout-submit]"))
            console.log("PASS ambiguity clears quote",width)
            if(width===390){
                const cases=[
                    ["5 Châu Văn Liêm, Phường Chợ Lớn, TP.HCM",106.6589,10.7511],
                    ["47C Phạm Ngọc Thạch, Phường Xuân Hòa, TP.HCM",106.6933,10.7850],
                    ["Chung cư 42 Nguyễn Huệ, Hồ Chí Minh",106.7042,10.7741],
                    ["Chung cư 14 Tôn Thất Đạm, Hồ Chí Minh",106.7042,10.7696],
                    ["287/70 Đường Nguyễn Đình Chiểu, TP.HCM"],
                    ["287/68 Nguyễn Đình Chiểu, Hồ Chí Minh"],
                    ["287/70/999 Nguyễn Đình Chiểu, TP.HCM"],
                    ["Chung cư 42 Nguyễn Huệ, Block ZZ999, TP.HCM"],
                    ["5 Châu Văn Liêm, Phường Xuân Hòa, TP.HCM"]
                ]
                let failures=0
                for(const [address,x,y] of cases){
                    const data=await quote(address)
                    console.log(address,data.meters??data.error)
                    if(x){
                        const [lon,lat]=(data.deliveryPin||'').split(',').map(Number)
                        if(!(Math.abs(lon-x)<0.001 && Math.abs(lat-y)<0.001 && data.meters>0 && data.fee===5*data.meters)) failures++
                    }else{
                        if(data.token || !/xác định|xác minh|trùng tên/.test(data.error)) failures++
                        await page.waitForFunction(()=>!document.querySelector("[name=RouteToken]").value)
                        assert(await page.isDisabled("[data-checkout-submit]"))
                    }
                }
                assert.equal(failures,0)
            }
            await page.close()
        }
    } finally {await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
