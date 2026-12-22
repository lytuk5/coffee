const fs=require('node:fs')
const zlib=require('node:zlib')
require('./qa.cjs')(async({page,go,login,init,checkout,add,stock,count,latest,sql,val,base,test,assert})=>{
    const a=await page(1440); let p=await page(360)
    await login(a)
    await go(a,'/AdminOrders')
    const item=await init(p)
    const price=val("SELECT Price FROM MenuSizes WHERE MenuItemId=? AND Label='M'",item)
    const request=async path=>{
        const response=await p.request.get(base+path,{maxRedirects:0})
        assert.equal(response.status(),200)
        return response.json()
    }
    const checkClock=async(time,open)=>{
        fs.writeFileSync(process.env.QA_CLOCK,time)
        assert.equal((await request('/Cart/Availability')).open,open,time)
        const before=(await request('/Cart/Summary')).count
        await add(p,item)
        assert.equal((await request('/Cart/Summary')).count,before+Number(open))
    }
    sql("UPDATE OnlineSettings SET Opens='22:00:00',Closes='02:00:00'")
    for(const [num,time,open] of [[25,'21:00',false],[26,'22:00',true],[27,'00:00',true],[28,'02:00',false]]){
        await test(num+' overnight availability '+time,async()=>{
            await checkClock(time,open)
            if(num===27) await checkClock('01:00',true)
        })
    }
    sql('UPDATE OnlineSettings SET Opens=Closes')
    await test('29 all-day service respects pause',async()=>{
        for(const time of ['00:00','02:00','12:00','23:59']) await checkClock(time,true)
        sql('UPDATE OnlineSettings SET Paused=1')
        try{await checkClock('12:00',false)}finally{sql('UPDATE OnlineSettings SET Paused=0')}
        await checkClock('12:00',true)
    })
    await p.close()
    p=await page(360)
    await go(p,'/Menu')
    const finish=async(expected,fee)=>{
        const n=count(),left=stock(item)
        await p.waitForSelector('[data-checkout-submit]:enabled')
        const shown=Number((await p.innerText('.checkout-dialog-total strong')).replace(/\D/g,''))
        assert.equal(shown,expected)
        assert.equal(Number(await p.inputValue('[name=QuotedFee]')),fee)
        await p.click('[data-checkout-submit]')
        await p.waitForURL('**/Orders**')
        assert.equal(count(),n+1)
        assert.equal(stock(item),left-1)
        const saved=latest()
        assert.equal(saved.TotalAmount,expected)
        assert.equal(saved.DeliveryFee,fee)
        return saved.Id
    }
    await test('19 lower-case voucher preview and persisted discount',async()=>{
        await checkout(p,item)
        await p.fill('#Voucher','sale')
        await p.click('[data-preview]')
        assert.equal(Number(await p.inputValue('[name=QuotedVoucher]')),price/10)
        await finish(price-price/10+17000,17000)
    })
    await test('20 free product still pays delivery',async()=>{
        sql("UPDATE OnlineSettings SET Coupons='FREE=100'")
        await checkout(p,item)
        await p.fill('#Voucher','FREE')
        await p.click('[data-preview]')
        assert.equal(Number(await p.inputValue('[name=QuotedVoucher]')),price)
        await finish(17000,17000)
    })
    sql("UPDATE OnlineSettings SET FreeKm=2,Coupons=NULL")
    await test('30 free distance boundary with three separate orders',async()=>{
        for(const [meters,fee] of [[1999,0],[2000,0],[2001,5]]){
            await checkout(p,item,1,'Test distance '+meters)
            await finish(price+fee,fee)
        }
    })
    const path=(from,to=from)=>'/AdminOrders/Revenue?from='+from+'&to='+to
    const readDay=async(day,total,n)=>{
        const res=await go(a,path(day))
        assert.equal(res.status(),200)
        assert.equal(await a.inputValue('[name=from]'),day)
        const cards=await a.locator('.rev-metrics strong').allInnerTexts()
        assert.equal(Number(cards[0].replace(/\D/g,'')),total)
        assert.equal(Number(cards[1].replace(/\D/g,'')),n)
    }
    const id=latest().Id,amount=latest().TotalAmount
    sql("UPDATE Orders SET Status=2, CreatedAt='2025-01-31 23:55:00',DeliveredAtUtc='2025-01-31 17:10:00',UpdatedAt='2025-02-01 00:10:00' WHERE Id=?",id)
    await test('49 Vietnam 23:55 placement 00:10 delivery',async()=>{
        await readDay('2025-01-31',0,0)
        await readDay('2025-02-01',amount,1)
    })
    await test('50 month rollover recorded exactly once',async()=>{
        for(const [from,to,n] of [['2025-01-01','2025-01-31',0],['2025-02-01','2025-02-28',1],['2025-01-01','2025-02-28',1]]){
            await go(a,path(from,to))
            assert.equal(await a.inputValue('[name=to]'),to)
            const cards=await a.locator('.rev-metrics strong').allInnerTexts()
            assert.equal(Number(cards[0].replace(/\D/g,'')),amount*n)
            assert.equal(Number(cards[1].replace(/\D/g,'')),n)
        }
    })
    await test('54 empty workbook via admin download',async()=>{
        await readDay('2024-12-01',0,0)
        await a.click('.rev-export summary')
        const download=a.waitForEvent('download')
        await a.click('.rev-export a')
        const file=await download
        assert.match(file.suggestedFilename(),/20241201-20241201\.xlsx$/)
        const buf=fs.readFileSync(await file.path())
        // Read the small fixture workbook in memory. No files are extracted.
        const end=buf.lastIndexOf(Buffer.from([80,75,5,6]))
        assert(end>0)
        let offset=buf.readUInt32LE(end+16)
        const sheets=[]
        for(let i=0;i<buf.readUInt16LE(end+10);i++){
            assert.equal(buf.readUInt32LE(offset),0x02014b50)
            const nameSize=buf.readUInt16LE(offset+28)
            const name=buf.toString('utf8',offset+46,offset+46+nameSize)
            if(/^xl\/worksheets\/sheet[123]\.xml$/.test(name)){
                const head=buf.readUInt32LE(offset+42)
                const start=head+30+buf.readUInt16LE(head+26)+buf.readUInt16LE(head+28)
                const data=buf.subarray(start,start+buf.readUInt32LE(offset+20))
                sheets[Number(name.match(/\d/)[0])-1]=(buf.readUInt16LE(offset+10)===8?zlib.inflateRawSync(data):data).toString('utf8')
            }
            offset+=46+nameSize+buf.readUInt16LE(offset+30)+buf.readUInt16LE(offset+32)
        }
        assert.deepEqual(sheets.map(xml=>(xml.match(/<(?:\w+:)?row\b/g)||[]).length),[3,1,1])
        assert.match(sheets[0],/r="E3"[^>]*><(?:\w+:)?v>0<\/(?:\w+:)?v>/)
    })
})
