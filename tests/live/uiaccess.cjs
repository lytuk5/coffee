require('./qa.cjs')(async ({page,go,login,init,add,fill,order,place,latest,post,one,assert})=>{
    const admin=await page(320), customer=await page(390)
    const name='QA_UiAccess'
    await login(admin)
    await login(customer,name,true)
    const product=await init(customer)
    const viewport=async (p,width,height)=>{
        await p.setViewportSize({width,height})
        await p.evaluate(()=>new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done(true)))))
        assert(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1))
    }
    // A normal Playwright click can scroll a covered control out from under an overlay.
    async function hit(locator) {
        const covered=await locator.evaluate(el=>{
            const box=el.getBoundingClientRect()
            const top=document.elementFromPoint(box.left+box.width/2,box.top+box.height/2)
            return el.contains(top)?null:(top?.className||'outside viewport')
        })
        assert.equal(covered,null,locator+' covered by '+covered)
    }
    const incoming=async text=>{
        if(await customer.isVisible('[data-chat-open]'))await customer.click('[data-chat-open]')
        const input=customer.locator('[data-chat-form] input:enabled')
        await input.fill(text)
        await input.press('Enter')
        await admin.waitForSelector('[data-chat-unread]:visible')
    }
    const position=async locator=>{
        const {x,y,width,height}=await locator.boundingBox()
        return [x+width/2,y+height/2]
    }
    async function sameButton(locator,point) {
        const next=await position(locator)
        assert(next.every((v,i)=>Math.abs(v-point[i])<1),locator+' moved from '+point+' to '+next)
        await hit(locator)
    }
    await viewport(admin,320,568)
    await go(admin,'/AdminAccounts?q='+name)
    const lock=admin.locator('button[data-operation=Lock]').first()
    await hit(lock)
    const lockPoint=await position(lock)
    await incoming('Quán cho hỏi về tài khoản')
    await sameButton(lock,lockPoint)
    await admin.mouse.click(...lockPoint)
    await admin.waitForSelector('.access-confirm[open]')
    await admin.keyboard.press('Escape')
    await admin.click('[data-chat-open]')
    await admin.locator('.chat-message-text').filter({hasText:'Quán cho hỏi về tài khoản'}).waitFor()
    await admin.click('[data-chat-minimize]')
    await customer.click('[data-chat-minimize]')
    await hit(lock)
    console.log('PASS lock and chat are independently usable at 320x568')

    await add(customer,product)
    await go(customer,'/Cart')
    const toast=customer.locator('.toast-success'), more=customer.locator('[data-store-add]')
    await toast.waitFor()
    for(const [w,h] of [[390,844],[320,568],[1440,900]]){
        await viewport(customer,w,h)
        const a=await toast.boundingBox(), b=await more.boundingBox()
        assert(a&&b&&(a.y+a.height<=b.y||b.y+b.height<=a.y||a.x+a.width<=b.x||b.x+b.width<=a.x))
        await hit(more)
    }
    await viewport(customer,320,568)
    const quantity=customer.locator('.quantity-input').first()
    const morePoint=await position(more), qtyPoint=await position(quantity)
    await toast.waitFor({state:'hidden'})
    await sameButton(more,morePoint)
    await sameButton(quantity,qtyPoint)
    console.log('PASS cart actions stay in place when the confirmation disappears')
    await more.click()
    await customer.waitForURL('**/#thuc-don')
    console.log('PASS add-more link stays clear of the cart confirmation')

    await viewport(customer,390,844)
    await go(customer,'/Cart/Checkout')
    await fill(customer)
    const submit=customer.locator('[data-checkout-submit]')
    for(const [w,h] of [[320,568],[360,640],[390,844],[667,375],[768,1024]]){
        await viewport(customer,w,h)
        for(const method of ['transfer','cash']){
            await customer.selectOption('#PaymentMethod',method)
            if(method==='cash')assert.equal(await customer.locator('#PaymentMethod option:checked').innerText(),'Trả khi nhận hàng (COD)')
            const ok=await customer.locator('#checkout-dialog').evaluate(d=>{
                const fields=['#RecipientName','#RecipientPhone','#Address','#PaymentMethod','#Voucher']
                return d.scrollWidth<=d.clientWidth+1 && fields.every(selector=>{
                    const e=d.querySelector(selector)
                    return e.offsetHeight>=44 && parseFloat(getComputedStyle(e).fontSize)>=16
                }) && d.querySelector('[data-checkout-submit]').offsetHeight>=48
            })
            assert(ok,'checkout layout '+w+' '+method)
            await hit(submit)
        }
    }
    await submit.click()
    await customer.waitForURL('**/Orders**')
    const id=latest().Id
    console.log('PASS checkout field and button sizes, cash and bank transfer layouts')

    await viewport(admin,390,844)
    await go(admin,'/AdminOrders')
    await admin.waitForSelector('[data-latest]:visible')
    const actions=admin.locator('.od-table .od-actions').first()
    const prep=actions.locator('button[value=Preparing]')
    for(const label of ['Chi tiết','Pha chế','Hủy'])await hit(actions.getByText(label,{exact:true}).first())
    const prepPoint=await position(prep)
    await incoming('Đơn của mình đã xong chưa?')
    await sameButton(prep,prepPoint)
    await admin.mouse.click(...prepPoint)
    await admin.waitForSelector('.od-table button[value=Shipping]')
    assert.equal(order(id).Status,3) // OrderStatus.Preparing
    assert.equal(await admin.locator('.od-table .od-pill').first().innerText(),'Đang pha chế')
    console.log('PASS pending order alert leaves all three order actions available')

    await viewport(admin,390,915)
    await admin.locator('[data-latest]').waitFor({state:'hidden'})
    await admin.locator('.toast-success').waitFor({state:'hidden'})
    const shipping=actions.locator('button[value=Shipping]')
    const shippingPoint=await position(shipping)
    await hit(shipping)
    await admin.fill('.od-filter input','đang nhập')
    const nextId=await place(customer,product,1,true)
    await admin.waitForFunction(()=>document.querySelector('[data-order-count=all]').textContent==='2 đơn')
    await sameButton(shipping,shippingPoint)
    assert.deepEqual(await admin.locator('[data-order-count]').allTextContents(),['2 đơn','1 đơn','1 đơn','0 đơn'])
    assert(await admin.isVisible('.od-alert [data-order-count=waiting]'))
    assert.equal(await admin.inputValue('.od-filter input'),'đang nhập')
    await admin.mouse.click(...shippingPoint)
    await admin.waitForSelector('.od-table button[value=Delivered]')
    assert.equal(await admin.locator('dialog#order-'+nextId).count(),1)
    assert.equal(order(id).Status,4) // OrderStatus.Shipping
    assert.equal(order(nextId).Status,0)
    console.log('PASS new transfer updates counters without moving or retargeting the shipping action')

    for(const width of [320,360,390,768,1024]){
        await viewport(admin,width,650)
        const note=admin.locator('.od-controls fieldset small').first()
        assert(await note.evaluate(el=>el.scrollWidth<=el.clientWidth+1),'stock note overflow at '+width)
        const clipped=await admin.locator('.od-filter select').evaluateAll(fields=>fields.filter(el=>{
            const style=getComputedStyle(el)
            const ctx=document.createElement('canvas').getContext('2d')
            ctx.font=style.font
            const room=el.clientWidth-parseFloat(style.paddingLeft)-parseFloat(style.paddingRight)-20
            return [...el.options].some(o=>ctx.measureText(o.text).width>room)
        }).map(el=>el.name))
        assert.deepEqual(clipped,[],'clipped filters at '+width)
    }
    console.log('PASS payment and status filters have room for all options')

    await go(admin,'/AdminAccounts?q='+name)
    const reason='Quán cần xác minh thông tin đơn hàng. '.repeat(8).slice(0,300).trim()
    const account=one('SELECT Id AS id,LoginVersion AS version FROM CustomerAccounts WHERE UserName=?',name)
    await viewport(customer,320,568)
    await post(admin,'/AdminAccounts/Lock',{...account,hours:1,reason})
    const dialog=customer.locator('#session-lock[open]')
    await dialog.waitFor()
    assert.equal(await dialog.locator('.login-lock-reason').innerText(),reason)
    for(const [w,h] of [[320,568],[667,375]]){
        await viewport(customer,w,h)
        assert(await dialog.evaluate(el=>{
            const title=el.querySelector('h2').getBoundingClientRect()
            return el.scrollTop===0 && title.top>=0 && title.bottom<innerHeight && el.scrollWidth<=el.clientWidth+1
        }))
    }
    await customer.keyboard.press('Tab')
    assert(await dialog.locator('a').evaluate(el=>el===document.activeElement))
    await customer.keyboard.press('Enter')
    await customer.waitForSelector('[data-open-login]',{state:'attached'})
    console.log('PASS long lock reason opens at the title and keyboard access reaches the menu')
})
