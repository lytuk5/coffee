const {randomUUID}=require('node:crypto')

require('./qa.cjs')(async ({page,go,tab,login,token,post,base,sql,one,val,test,assert,init,place,order})=>{
    const admin=await page(1440), customer=await page(), second=await page(), other=await page(), guest=await page()
    const name='QA_Target'
    const path='/AdminAccounts'
    const rows=admin.locator('.accounts-board .od-table tbody tr')
    const target=rows.filter({hasText:name})
    const account=()=>one('SELECT Id AS id,LoginVersion AS version,IsLocked AS locked FROM CustomerAccounts WHERE UserName=?',name)
    const profile=async p=>(await p.request.get(base+'/Account/Profile',{maxRedirects:0})).status()
    async function signedOut(p){
        assert([302,401].includes(await profile(p)))
    }
    async function fits(){
        assert(await admin.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1 &&
            [...document.querySelectorAll('.accounts-board .od-frame, dialog[open]')]
                .every(el=>el.scrollWidth<=el.clientWidth+1)))
    }
    async function apply(operation){
        await go(admin,path+'?q='+name)
        await target.locator('button[data-operation="'+operation+'"]').click()
        const dialog=admin.locator('dialog[open]')
        await dialog.waitFor()
        assert.match(await dialog.innerText(),/QA_Target/)
        if(operation==='Lock'){
            await dialog.locator('[name=reason]').fill('Xác nhận với chủ tài khoản')
            await dialog.locator('[name=hours]').selectOption('0')
        }
        await fits()
        await Promise.all([
            admin.waitForNavigation({waitUntil:'domcontentloaded'}),
            dialog.locator('button[type=submit]').click()
        ])
    }

    await login(admin)
    await login(customer,name,true)
    await login(second,name)
    await login(other,'QA_Other',true)
    await go(guest,'/Menu')
    const original=account()
    const snapshot={id:original.id,version:original.version}
    await test('account management requires admin rights and an antiforgery token',async()=>{
        for(const p of [guest,other]){
            const read=await p.request.get(base+path,{maxRedirects:0})
            assert([302,401,403].includes(read.status()))
            if(read.status()===302)assert.match(read.headers().location,/\/Account\/(Login|Denied)/i)
            for(const action of ['Lock','Unlock','LogoutAll','Export','Phone','Create','UpdateNote']){
                const r=await p.request.post(base+path+'/'+action,{
                    form:{...snapshot,__RequestVerificationToken:await token(p)},maxRedirects:0
                })
                assert([302,401,403].includes(r.status()))
                if(r.status()===302)assert.match(r.headers().location,/\/Account\/(Login|Denied)/i)
                assert.deepEqual(account(),original)
            }
        }
        const missing=await admin.request.post(base+path+'/Lock',{form:snapshot,maxRedirects:0})
        assert.equal(missing.status(),400)
        assert.deepEqual(account(),original)
    })

    await test('account list pages, searches by login and phone, and fits narrow and wide screens',async()=>{
        // Seed only the isolated SQLite fixture, keeping registration limits intact.
        for(let i=0;i<12;i++){
            const user=i===0?'A'.repeat(64):'QA_Fixture'+i
            sql('INSERT INTO CustomerAccounts (Id,UserName,NormalizedUserName,PhoneNumber,PasswordHash,LoginVersion,IsLocked,RegistrationBonusPoints,RegistrationBonusNotified) VALUES(?,?,?,?,?,0,0,0,1)',
                randomUUID().toUpperCase(),user,user.toUpperCase(),'09100000'+String(i).padStart(2,'0'),'')
        }
        const response=await go(admin,path)
        assert.equal(response.status(),200)
        assert.equal(await rows.count(),12)
        assert(!(await admin.content()).includes(val('SELECT PasswordHash FROM CustomerAccounts WHERE UserName=?',name)))
        await fits()
        for(const width of [1161,1100,1011,820,741,721,600,390,320,360]){
            await admin.setViewportSize({width,height:800})
            await fits()
        }
        await go(admin,path+'?q=QA_&state=active&sort=orders&pageSize=100')
        assert.equal(await rows.count(),12)
        await go(admin,path+'?page=2')
        assert.equal(await rows.count(),2)
        await fits()
        for(const [q,match] of [['qa_tArGeT',name],['0910000007','QA_Fixture7']]){
            const input=admin.locator('.accounts-board input[type=search][name=q]')
            await input.fill(q)
            await Promise.all([admin.waitForNavigation({waitUntil:'domcontentloaded'}),input.press('Enter')])
            assert.equal(await rows.count(),1)
            assert((await rows.innerText()).includes(match))
        }
    })

    await test('details show only the selected member’s points and orders and return to the same filter',async()=>{
        const item=await init(customer)
        const orderId=await place(customer,item)
        const otherOrder=await place(other,item)
        assert.equal(order(orderId).CustomerAccountId,account().id)
        await go(admin,path+'?state=active&q='+name)
        assert(!(await target.innerText()).includes('0900000008'))
        await target.locator('a.od-button').click()
        const details=admin.locator('.member-details')
        assert((await details.innerText()).includes('0900000008'))
        assert((await details.innerText()).includes('0 điểm'))
        const href=await details.locator('li a').getAttribute('href')
        assert(href.includes(orderId) && !href.includes(otherOrder))
        await fits()
        for(const p of [guest,other]){
            const r=await p.request.get(admin.url(),{maxRedirects:0})
            assert([302,401,403].includes(r.status()))
        }
        await admin.goto(new URL(href,base).href)
        await admin.locator('.member-order-items').waitFor()
        assert((await admin.locator('.member-order-items').innerText()).includes(val('SELECT Name FROM OrderItems WHERE OrderId=? LIMIT 1',orderId)))
        await admin.goBack({waitUntil:'domcontentloaded'})
        await details.locator('.member-back').click()
        await admin.waitForURL(url=>url.pathname===path && url.searchParams.get('q')===name)
        await target.waitFor({state:'visible'})
        assert.equal(new URL(admin.url()).searchParams.get('q'),name)
        assert.equal(new URL(admin.url()).searchParams.get('state'),'active')
        assert.equal(await target.count(),1)
    })

    await test('locking signs out both devices, prevents login and leaves the other customer signed in',async()=>{
        const extra=await tab(customer.context())
        await go(extra,'/Cart')
        await extra.evaluate(()=>sessionStorage.setItem('coffee.checkoutDraft','QA'))
        // A second tab can learn about the lock after the first tab clears their shared cookie.
        await extra.route('**/Cart/ViewScope*',route=>route.abort())
        await second.locator('[data-profile-url]').first().evaluate(button=>button.click())
        await second.locator('#profile-dialog[open] [data-profile-name]').first().waitFor({state:'attached'})
        await apply('Lock')
        for(const p of [customer,second,extra]){
            const dialog=p.locator('#session-lock[open]')
            await dialog.waitFor()
            assert.equal(await dialog.locator('.login-lock-reason').innerText(),'Xác nhận với chủ tài khoản')
            assert.equal(await dialog.locator('time').isVisible(),false)
            assert.equal(await p.locator('#account-logout,#app-root,#profile-dialog,[data-cafe-chat]').count(),0)
            assert.equal(await p.evaluate(()=>sessionStorage.getItem('coffee.checkoutDraft')),null)
            assert(!(await p.context().cookies()).some(c=>c.name.endsWith('.Account')))
            assert(await dialog.evaluate(el=>el.scrollWidth<=el.clientWidth+1))
        }
        for(const p of [other,guest,admin])assert.equal(await p.locator('#session-lock').count(),0)
        await extra.keyboard.press('Escape')
        await extra.locator('[data-open-login]').first().waitFor({state:'attached'})
        await extra.close()
        await customer.locator('#session-lock a').click()
        await customer.locator('[data-open-login]').first().waitFor({state:'attached'})
        assert.equal(await customer.locator('#session-lock').count(),0)
        assert.equal(account().locked,1)
        assert(account().version>original.version)
        await go(admin,path+'?state=locked')
        assert.equal(await rows.count(),1)
        assert.equal(await target.count(),1)
        await go(admin,path+'?state=active&q='+name)
        assert.equal(await target.count(),0)
        await signedOut(customer)
        await signedOut(second)
        assert.equal(await profile(other),200)
    })

    await test('a locked customer sees the admin reason only after the correct password',async()=>{
        await go(guest,'/Menu')
        await guest.locator('[data-open-login]').first().click()
        const dialog=guest.locator('#login-dialog[open]')
        const reason='Xác nhận với chủ tài khoản'
        await dialog.locator('#login-user-name').fill(name)
        await dialog.locator('#login-password').fill('Wrong-demo-1234!')
        await dialog.locator('button.btn-primary').click()
        await dialog.locator('.login-validation.validation-summary-errors').waitFor()
        assert.match(await dialog.innerText(),/Tên đăng nhập hoặc mật khẩu không đúng/)
        assert(!(await guest.content()).includes(reason))
        assert.equal(await dialog.locator('.login-lock').count(),0)
        await dialog.locator('#login-password').fill(process.env.COFFEE_TEST_PASSWORD)
        await dialog.locator('button.btn-primary').click()
        await dialog.locator('.login-lock').waitFor()
        assert.equal(await dialog.locator('h2').innerText(),'Tài khoản đã bị khóa')
        assert.equal(await dialog.locator('.login-lock-reason').innerText(),reason)
        assert.equal(await dialog.locator('time').count(),0)
        assert(await dialog.locator('[data-account-form]').isHidden())
        assert.equal(await dialog.locator('#login-password').inputValue(),'')
        assert.equal(val('SELECT Outcome FROM SecurityEvents WHERE Activity=? ORDER BY Id DESC LIMIT 1','Account.Login'),'Từ chối')
        await signedOut(guest)
        await dialog.locator('[data-back-to-login]').click()
        assert.equal(await dialog.locator('h2').innerText(),'Đăng nhập')
        assert.equal(await dialog.locator('#login-user-name').inputValue(),name)
        assert.equal(await dialog.locator('#login-password').inputValue(),'')
        assert.equal(await dialog.locator('.login-lock').count(),0)
        await guest.keyboard.press('Escape')
        await dialog.waitFor({state:'hidden'})
    })

    await test('unlock permits a fresh sign-in without reactivating old sessions',async()=>{
        await admin.setViewportSize({width:1440,height:900})
        await apply('Unlock')
        assert.equal(account().locked,0)
        await signedOut(customer)
        await signedOut(second)
        await login(customer,name)
        await login(second,name)
        assert.equal(await profile(customer),200)
        assert.equal(await profile(second),200)
    })

    await test('sign out all devices invalidates the old admin form without locking the account',async()=>{
        const {id,version}=account()
        await apply('LogoutAll')
        await second.locator('[data-open-login]').first().waitFor({state:'attached'})
        assert.equal(await second.locator('#session-lock').count(),0)
        const current=account()
        assert.equal(current.locked,0)
        assert(current.version>version)
        await signedOut(customer)
        await signedOut(second)
        const stale=await admin.request.post(base+path+'/Lock',{
            form:{id,version,reason:'Yêu cầu cũ',hours:24,__RequestVerificationToken:await token(admin)},maxRedirects:0
        })
        assert([200,302,303,400,409].includes(stale.status()))
        assert.deepEqual(account(),current)
        assert.equal(await profile(other),200)
        await login(customer,name)
        assert.equal(await profile(customer),200)
    })

    await test('admin creates a customer, copies the registered phone and exports the filtered directory',async()=>{
        const created='qa_new_member', pw=process.env.COFFEE_TEST_PASSWORD
        await go(admin,path)
        await admin.locator('.accounts-top a[href*="Create"]').click()
        const form=admin.locator('#create-member')
        for(const [key,value] of Object.entries({UserName:created,FullName:'Nguyễn Minh Anh',
            PhoneNumber:'0900012345',Password:pw,ConfirmPassword:pw}))await form.locator('#'+key).fill(value)
        await form.locator('[type=submit]').click()
        await rows.first().waitFor()
        assert.equal(await rows.count(),1)
        assert((await rows.innerText()).includes('Nguyễn Minh Anh'))
        assert(!((await admin.content()).includes('0900012345')))
        const createdRow=one('SELECT RegisteredAtUtc,LastLoginUtc,PhoneNumber FROM CustomerAccounts WHERE UserName=?',created)
        assert(createdRow.RegisteredAtUtc)
        assert.equal(createdRow.LastLoginUtc,null)
        assert.equal(createdRow.PhoneNumber,'0900012345')
        assert.equal(val('SELECT COUNT(*) FROM AdminAccounts WHERE UserName=?',created),0)
        const duplicate=await post(admin,path+'/Create',{UserName:created.toUpperCase(),PhoneNumber:'0900011111',Password:pw,ConfirmPassword:pw})
        assert.equal(duplicate.status(),200)
        assert.equal(val('SELECT COUNT(*) FROM CustomerAccounts WHERE NormalizedUserName=?',created.toUpperCase()),1)
        await go(admin,path+'?state=new&sort=recent&q=Minh')
        assert.equal(await rows.count(),1)
        await admin.context().grantPermissions(['clipboard-read','clipboard-write'],{origin:base})
        await rows.locator('button[data-copy-phone]').click()
        await admin.waitForSelector('.copy-feedback:visible')
        assert.equal(await admin.evaluate(()=>navigator.clipboard.readText()),'0900012345')
        const exported=await post(admin,path+'/Export',{q:created,state:'new',sort:'orders'})
        assert.match(exported.headers()['content-type'],/spreadsheetml.sheet/)
        assert.equal((await exported.body()).subarray(0,2).toString(),'PK')
    })

    await test('notes protect concurrent edits and stay out of customer profiles',async()=>{
        const {id,version}=account()
        await go(admin,path+'/Details/'+id)
        const form=admin.locator('.member-note')
        const revision=await form.locator('[name=revision]').inputValue()
        await form.locator('textarea').fill('Chỉ quản trị viên xem ghi chú QA')
        await form.locator('button').click()
        await admin.waitForFunction(()=>document.querySelector('.member-note textarea')?.value.includes('ghi chú QA'))
        await post(admin,path+'/UpdateNote',{id,revision,staffNote:'Stale update'})
        assert.equal(val('SELECT StaffNote FROM CustomerAccounts WHERE Id=?',id),'Chỉ quản trị viên xem ghi chú QA')
        assert.equal(account().version,version)
        const customerPage=await customer.request.get(base+'/Account/Profile')
        assert.equal(customerPage.status(),200)
        assert(!(await customerPage.text()).includes('ghi chú QA'))
    })

    await test('admin totals and favorites count delivered orders and ignore cancellations',async()=>{
        const {id}=account()
        const saved=one('SELECT Id,TotalAmount FROM Orders WHERE CustomerAccountId=? LIMIT 1',id)
        const item=val('SELECT Name FROM OrderItems WHERE OrderId=? LIMIT 1',saved.Id)
        sql('UPDATE Orders SET Status=2 WHERE Id=?',saved.Id)
        await go(admin,path+'/Details/'+id+'?status=Delivered&from=2020-01-01&to=2100-01-01')
        assert.equal(await admin.locator('.member-history li').count(),1)
        assert.equal(await admin.locator('.member-spent dd').innerText(),saved.TotalAmount.toLocaleString('vi-VN')+'đ')
        assert((await admin.locator('.member-favorites').innerText()).includes(item))
        await go(admin,path+'?sort=spending')
        assert((await rows.first().innerText()).includes(name))
        sql('UPDATE Orders SET Status=1 WHERE Id=?',saved.Id)
        await go(admin,path+'/Details/'+id+'?status=Delivered')
        assert.equal(await admin.locator('.member-history li').count(),0)
        assert.equal(await admin.locator('.member-spent dd').innerText(),'0đ')
        assert.equal(await admin.locator('.member-favorites li').count(),0)
        await go(admin,path+'/Details/'+id+'?from=2026-01-02&to=2026-01-01')
        assert.equal(await admin.locator('.member-warning').count(),1)
    })

    await test('timed lock rejects invalid input, expires and never revives an old session',async()=>{
        const before=account()
        await go(admin,path+'?q='+name)
        for(const datum of [{hours:1,reason:'   '},{hours:2,reason:'unexpected duration'}]){
            await post(admin,path+'/Lock',{...before,...datum})
            assert.deepEqual(account(),before)
        }
        await customer.context().setOffline(true)
        try{
            await post(admin,path+'/Lock',{id:before.id,version:before.version,hours:1,reason:'Khóa thử có thời hạn'})
        }finally{await customer.context().setOffline(false)}
        await customer.waitForSelector('#session-lock[open] time')
        assert.equal(await customer.innerText('#session-lock .login-lock-reason'),'Khóa thử có thời hạn')
        assert.equal(account().locked,1)
        assert(val('SELECT LockedUntilUtc FROM CustomerAccounts WHERE Id=?',before.id))
        await go(admin,path+'?state=locked&q='+name)
        await target.locator('[data-operation=Unlock]').waitFor()
        await go(guest,'/Account/Login')
        await guest.fill('#login-user-name',name)
        await guest.fill('#login-password',process.env.COFFEE_TEST_PASSWORD)
        await guest.click('#login-dialog button.btn-primary')
        await guest.waitForSelector('#login-dialog .login-lock time')
        assert.equal(await guest.innerText('.login-lock-reason'),'Khóa thử có thời hạn')
        const stamp=await guest.getAttribute('.login-lock time','datetime')
        const local=val("SELECT strftime('%Y-%m-%dT%H:%M:%S',LockedUntilUtc,'+7 hours') FROM CustomerAccounts WHERE Id=?",before.id)
        assert.equal(stamp,local+'+07:00')
        assert.equal(Math.floor(Date.parse(await customer.getAttribute('#session-lock time','datetime'))/1000), Date.parse(stamp)/1000)
        await signedOut(guest)
        await guest.keyboard.press('Escape')
        await guest.waitForURL(url=>url.pathname==='/'||url.pathname==='/Menu')
        await guest.locator('[data-mode=buyNow]').first().waitFor({state:'attached'})
        assert.equal(await guest.locator('.login-lock').count(),0)
        sql("UPDATE CustomerAccounts SET LockedUntilUtc=datetime('now','-1 minute') WHERE Id=?",before.id)
        await signedOut(customer)
        await go(admin,path+'?state=active&q='+name)
        await target.locator('[data-operation=Lock]').waitFor()
        await login(customer,name)
        assert.equal(await profile(customer),200)
        await signedOut(second)
    })

    await test('audit access, 100 newest events and at most 12 visible rows per page',async()=>{
        for (const p of [guest,other]) {
            const read=await p.request.get(base+'/Account/Audit',{maxRedirects:0})
            assert([302,401,403].includes(read.status()))
            const download=await p.request.post(base+'/Account/ExportAudit',{
                form:{ids:'1',__RequestVerificationToken:await token(p)},maxRedirects:0
            })
            assert([302,401,403].includes(download.status()))
        }
        assert.equal((await admin.request.post(base+'/Account/ExportAudit',{form:{ids:'1'}})).status(),400)
        for(let i=0;i<101;i++) {
            sql('INSERT INTO SecurityEvents(OccurredUtc,Actor,Activity,Outcome) VALUES(?,?,?,?)',
                i===100?'2026-12-25 17:00:00':'2026-12-25 16:59:59',i===0?'Excluded':i%2?'QA_Member':'admin',
                i===100?'AdminAccounts.Lock ('+'a'.repeat(32)+')':'Account.Login',i%3?'Đã đăng nhập':'Từ chối')
        }
        await go(admin,path)
        await admin.locator('a[href*="Account/Audit"]').first().click()
        const events=admin.locator('.audit tbody tr:visible')
        await admin.locator('#audit-count:not(:empty)').waitFor()
        assert.equal(await admin.locator('.audit tbody tr').count(),100)
        assert(!((await admin.innerText('.audit')).includes('Excluded')))
        assert.equal(await events.count(),12)
        assert.match(await events.first().innerText(),/26\/12\/2026 00:00:00/)
        await admin.getByRole('button',{name:'Trang 9',exact:true}).click()
        assert.equal(await events.count(),4)
        assert.equal(await admin.innerText('#audit-count'),'Hiển thị 97–100 trong 100 bản ghi')
        for(const width of [1440,1258,1024,790,760,420,375,320]) {
            await admin.setViewportSize({width,height:800})
            await fits()
            assert(await admin.evaluate(()=>document.querySelector('.audit-panel').scrollWidth<=innerWidth))
        }
    })

    await test('audit search, detail, filters, dates, empty list and Excel export',async()=>{
        const events=admin.locator('.audit tbody tr:visible')
        await admin.fill('#audit-q','tu choi')
        assert.equal(await events.count(),12)
        await admin.selectOption('#audit-actor','QA_Member')
        await admin.selectOption('#audit-action','Account.Login')
        await admin.selectOption('#audit-outcome','Đã đăng nhập')
        assert.equal(await events.count(),0)
        assert(await admin.locator('#audit-export button').isDisabled())
        await admin.locator('#audit-clear').click()
        await admin.locator('#audit-range').click()
        await admin.fill('#audit-dates [name=from]','2026-12-26')
        await admin.fill('#audit-dates [name=to]','2026-12-25')
        await admin.locator('#audit-dates button[type=submit]').click()
        assert(await admin.locator('#audit-dates').isVisible())
        await admin.fill('#audit-dates [name=to]','2026-12-26')
        await admin.locator('#audit-dates button[type=submit]').click()
        assert.equal(await events.count(),1)
        await events.first().locator('.audit-view').click()
        assert((await admin.innerText('#audit-detail')).includes('a'.repeat(32)))
        await fits()
        await admin.keyboard.press('Escape')
        const [download]=await Promise.all([admin.waitForEvent('download'),admin.locator('#audit-export button').click()])
        assert.match(download.suggestedFilename(),/^nhat-ky-bao-mat-.*\.xlsx$/)
        assert.equal(await download.failure(),null)
        await admin.locator('#audit-clear').click()
        await admin.selectOption('#audit-limit','6')
        assert.equal(await events.count(),6)
        assert.equal(await admin.evaluate(()=>new FormData(document.querySelector('#audit-export')).getAll('ids').length),100)
        await admin.locator('.audit-top a').click()
        await admin.waitForSelector('.accounts-board')
    })
})
