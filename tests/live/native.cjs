require('./qa.cjs')(async({page,go,tab,login,token,post,init,add,checkout,fill,form,place,stock,status,count,order,latest,db,sql,one,val,base,test,assert})=>{

const {chromium}=require('playwright-core'),opts=require('./opts.cjs')
const dir=require('fs').mkdtempSync(__dirname+'/restore-')
async function launch(){
 let c=await chromium.launchPersistentContext(dir,{...opts,channel:'chromium',ignoreDefaultArgs:['about:blank'],args:[...opts.args,'--restore-last-session']})
 await c.route(/^https?:\/\/(?!127\.0\.0\.1:39571)/,r=>r.abort())
 return c
}
await test('11 restore previous Chrome tabs natively',async()=>{
 let c=await launch()
 try{
 let p=c.pages()[0];p.setDefaultTimeout(8500)
 const item=await init(p)
 await add(p,item)
 await p.evaluate(()=>location.assign('/Cart/Checkout'));await p.waitForSelector('#Address')
 await fill(p);await p.click('[data-checkout-submit]');await p.waitForURL('**/Orders**')
 await add(p,item)
 const cookies=await c.cookies()
 assert.equal(await p.locator('.history-card').count(),1)
 assert.equal((await (await c.request.get(base+'/Cart/Summary')).json()).count,1)
 await c.close()
 c=await launch()
 await new Promise(r=>setTimeout(r,1900));console.log('autosaved routes',c.pages().map(t=>new URL(t.url()).pathname))
 p=c.pages().find(t=>t.url().includes('/Orders'));assert(p,'actual tab not restored');console.log('nav',await p.evaluate(()=>performance.getEntriesByType('navigation')[0]?.type))
 await p.waitForSelector('.order-lookup',{timeout:10000})
 assert.equal(await p.locator('.history-card').count(),0)
 assert.equal((await (await c.request.get(base+'/Cart/Summary')).json()).count,0)
 }finally{await c.close()}
})
})
