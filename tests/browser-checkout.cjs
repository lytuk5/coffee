if (!process.env.COFFEE_TEST_PASSWORD) throw new Error('Use tests/run-isolated.ps1')
const {chromium}=require("playwright-core"), assert=require("assert");
(async()=>{
assert(/^http:\/\/127\.0\.0\.1:\d+$/.test(process.env.ASPNETCORE_URLS));
const b=await chromium.launch({channel:'chrome',headless:true});
try{
for(const width of [390,1440]){
const p=await b.newPage({viewport:{width,height:844}});p.setDefaultTimeout(5500)
let errors=[];p.on("pageerror",e=>{errors.push(e.message);console.log(e.message)})
await p.goto(process.env.ASPNETCORE_URLS+"/Menu")
await p.locator('[data-mode=cart]').nth(1).click()
await p.click('#modal-confirm')
await p.waitForSelector('[data-cart-summary]:not([hidden])')
await p.locator('[data-mode=buyNow]').first().click()
assert.match(await p.innerText('[data-existing-cart]'), /1 phần/)
const size=p.locator('#modal-size-list span').last()
await size.click()
const rect=await size.boundingBox()
console.log(width,rect)
assert(rect.height>=44)
await p.locator('#modal-confirm').click()
await p.waitForSelector('#checkout-state')
assert.match(await p.innerText('#checkout-state'), /Nhập địa chỉ/)
assert.equal(await p.getAttribute('#checkout-state','data-count'),'2')
assert(await p.isDisabled('[data-checkout-submit]'))
// Intercept only the deliberately failing and delayed quotes.
const attempts=[]
let delayed
const release = new Promise(resolve => { delayed=resolve })
await p.route('**/Cart/Shipping', async route=>{
    const address=new URLSearchParams(route.request().postData()).get('address')
    attempts.push(address)
    if(address==='Rate limited') return route.fulfill({status:429,body:''})
    if(address==='Network lost') return route.abort('internetdisconnected')
    if(address==='Old address'){
        await release
        return route.fulfill({json:{token:'obsolete',deliveryPin:'106,10',fee:9999,meters:2000,remainingMs:600000}})
    }
    return route.continue()
})
await p.fill('#Address','Partial input')
await p.fill('#Address','Rate limited')
await p.waitForFunction(()=>document.querySelector('#address-result').textContent.includes('một phút'))
assert.deepEqual(attempts,['Rate limited'])
assert(await p.isDisabled('[data-checkout-submit]'))
await p.fill('#Address','Network lost')
await p.waitForFunction(()=>document.querySelector('#address-result').textContent.includes('thử lại'))
assert.equal(await p.inputValue('#Address'),'Network lost')
const pendingQuote=p.waitForRequest('**/Cart/Shipping')
await p.fill('#Address','Old address')
await pendingQuote
await p.locator('[name=Address]').fill('Test street')
await p.waitForFunction(()=>document.querySelector('[name=RouteToken]')?.value)
const currentToken=await p.inputValue('[name=RouteToken]')
delayed()
await p.unrouteAll({behavior:'wait'})
assert.equal(await p.inputValue('[name=RouteToken]'),currentToken)
assert.notEqual(currentToken,'obsolete')
console.log('PASS',width,'debounce, 429, offline, stale response')
await p.selectOption('[name=PaymentMethod]','transfer')
assert(await p.isVisible('[data-transfer-summary]'))
await p.fill('[name=Address]','abc')
assert(await p.isDisabled('[data-checkout-submit]'))
assert(!await p.isVisible('[data-transfer-summary]'))
assert.equal(await p.inputValue('[name=RouteToken]'),'')
await p.fill('[name=Address]','Test street')
await p.waitForSelector('[data-transfer-summary]:visible')
assert.match(await p.innerText('#checkout-state'), /Tổng 2 phần/)
await p.fill('[name=Voucher]','ABC')
await p.selectOption('[name=PaymentMethod]','cash')
await p.selectOption('[name=PaymentMethod]','transfer')
assert(!await p.isVisible('[data-transfer-summary]'))
assert(await p.isDisabled('[data-checkout-submit]'))
assert(!errors.length)
console.log('PASS',width,'size, route, voucher, payment')
}
for(const role of ['guest','member','admin']) await orderForRecipient(b,role)
await restartGuestChrome()
}finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1})

async function orderForRecipient(browser, role) {
    const base = process.env.ASPNETCORE_URLS
    const context = await browser.newContext({ viewport: { width: 390, height: 844 }, permissions: [] })
    const page = await context.newPage()
    page.setDefaultTimeout(7500)
    await page.addInitScript(() => {
        window.requestedGps = false
        for (const method of ["getCurrentPosition", "watchPosition"]) {
            navigator.geolocation[method] = () => { window.requestedGps = true }
        }
    })
    if (role !== "guest") {
        const member = role === "member"
        const action = member ? "Register" : "Login"
        await page.goto(base + "/Account/" + action)
        await page.fill("[name=UserName]", member ? "delivery_member" : "admin")
        await page.fill("[name=Password]", process.env.COFFEE_TEST_PASSWORD)
        if (member) {
            await page.fill("[name=PhoneNumber]", "0900000002")
            await page.fill("[name=ConfirmPassword]", process.env.COFFEE_TEST_PASSWORD)
        }
        await page.click('form[action*="' + action + '"] button.btn-primary')
        await page.waitForSelector('form[action*="Logout"]', {state:"attached"})
        if (member) {
            await page.goto(base + "/Addresses")
            await page.fill("[name=address]", "Test street")
            await page.click('form[action*="Save"] .btn-primary')
            await page.waitForSelector('[name=address][value="Test street"]')
        }
    }
    await page.goto(base + "/Menu")
    await page.locator("[data-mode=buyNow]").first().click()
    await page.click("#modal-confirm")
    await page.waitForSelector("#Address")
    assert.equal(await page.locator("#PointsUserName").count(), role === "admin" ? 1 : 0)
    if (role === "member") {
        assert.equal(await page.inputValue("#Address"), "Test street")
        await page.waitForFunction(() => !!document.querySelector("[name=RouteToken]").value)
    }
    await page.fill("#RecipientName", "Receiver " + role)
    await page.fill("#RecipientPhone", "0900000003")
    const destination = "Nguyen Binh Khiem, HCMC"
    const shipping = page.waitForResponse(r => r.url().endsWith("/Cart/Shipping"))
    await page.fill("#Address", destination)
    const response = await shipping
    const body = new URLSearchParams(response.request().postData())
    assert.equal(body.get("address"), destination)
    assert(!body.has("deliveryPin") && !body.has("useCurrentLocation"))
    assert.equal(response.status(), 200)
    await page.waitForFunction(() => !!document.querySelector("[name=RouteToken]").value)
    assert(await page.locator("#Address").evaluate(el => el === document.activeElement))
    assert.equal(await page.inputValue("[name=DeliveryPin]"), "106.705600,10.787800")
    assert(!await page.evaluate(() => window.requestedGps))
    assert(await page.isEnabled("[data-checkout-submit]"))
    if (role !== "admin") {
        await page.fill("#Note", "Test F5")
        const refreshed = page.waitForResponse(r => r.url().endsWith("/Cart/Shipping"))
        await page.reload()
        const quote = await refreshed
        assert.equal(quote.status(), 200)
        assert.equal(new URLSearchParams(quote.request().postData()).get("address"), destination)
        assert.equal(await page.inputValue("#Address"), destination)
        assert.equal(await page.inputValue("#RecipientName"), "Receiver " + role)
        assert.equal(await page.inputValue("#RecipientPhone"), "0900000003")
        assert.equal(await page.inputValue("#Note"), "Test F5")
        await page.waitForFunction(() => !!document.querySelector("[name=RouteToken]").value)
    }
    await page.click("[data-checkout-submit]")
    await page.waitForURL("**/Orders*")
    await page.locator(".history-card").first().getByText(destination, {exact:true}).waitFor()
    console.log("PASS", role, "typed recipient address, automatic quote without GPS or blur, COD")
    if(role==="guest"){
        assert(!(await context.cookies()).some(c=>c.name.includes("GuestOrders")))
        await page.reload()
        await page.locator(".history-card").first().waitFor()
        await page.goto(base+"/Orders")
        await page.locator(".history-card").first().waitFor()
        const menu=await context.newPage()
        menu.setDefaultTimeout(8000)
        await menu.goto(base+"/Menu")
        await menu.locator('[data-mode=cart]').first().click()
        await menu.click('#modal-confirm')
        await menu.waitForSelector('[data-cart-summary]:not([hidden])')
        await menu.reload()
        await menu.waitForSelector('[data-cart-summary]:not([hidden])')
        await page.close()
        await menu.goto(base+"/Menu")
        await menu.waitForSelector('[data-cart-summary]:not([hidden])')
        const stillOpen=await context.newPage()
        await stillOpen.goto(base+"/Orders")
        await stillOpen.locator(".history-card").first().waitFor({timeout:6000})
        await stillOpen.close()
        await menu.close()
        const fresh=await context.newPage()
        await fresh.goto(base+"/Orders")
        await fresh.locator(".order-lookup").waitFor({timeout:6000})
        assert.equal(await fresh.locator(".history-card").count(),0)
        assert.equal((await (await context.request.get(base+"/Cart/Summary")).json()).count,0)
        console.log("PASS guest reload, two tabs, last tab closed, empty cart and order history")
    }
    await context.close()
}

async function restartGuestChrome() {
    const fs=require('node:fs'), os=require('node:os'), path=require('node:path')
    const profile=fs.mkdtempSync(path.join(os.tmpdir(),'coffee-guest-'))
    const launch=()=>chromium.launchPersistentContext(profile,{channel:'chrome',headless:true})
    const base=process.env.ASPNETCORE_URLS
    let context
    try {
        context=await launch()
        const page=context.pages()[0]
        await page.goto(base+'/Menu')
        await page.locator('[data-mode=cart]').first().click()
        await page.click('#modal-confirm')
        await page.waitForSelector('[data-cart-summary]:not([hidden])')
        assert((await (await context.request.get(base+'/Cart/Summary')).json()).count>0)
        await context.close()
        context=await launch()
        const fresh=context.pages()[0]
        await fresh.goto(base+'/Orders')
        await fresh.locator('.order-lookup').waitFor({timeout:8000})
        assert.equal((await (await context.request.get(base+'/Cart/Summary')).json()).count,0)
        console.log('PASS Chrome restart with same profile clears guest cart')
    } finally {
        await context?.close()
        fs.rmSync(profile,{recursive:true,force:true,maxRetries:3})
    }
}
