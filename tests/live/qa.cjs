const {chromium}=require('playwright-core'), assert=require('node:assert/strict'),path=require('path')
const base=process.env.ASPNETCORE_URLS,file=process.env.QA_DB
assert(base==='http://127.0.0.1:39571'&&path.dirname(path.resolve(file))===__dirname&&/^run\d+\.db$/.test(path.basename(file)))
const db=new(require("node:sqlite").DatabaseSync)(file)
db.exec('PRAGMA busy_timeout=5000')
// The server has finished creating its isolated database before qa.cjs opens it.
// Verify that browser-driven writes can coexist with the harness's reads.
const journal = db.prepare('PRAGMA journal_mode').get().journal_mode
if (journal !== 'wal') assert.equal(db.prepare('PRAGMA journal_mode=WAL').get().journal_mode, 'wal')
const sql=(q,...args)=>db.prepare(q).run(...args),one=(q,...args)=>db.prepare(q).get(...args),val=(q,...args)=>Object.values(one(q,...args))[0]
const browsers=[],go=(p,url)=>p.goto(base+url,{waitUntil:'domcontentloaded'})
async function tab(context){
 const p=await context.newPage()
 p.setDefaultTimeout(7000)
 await p.route(/^https?:\/\/(?!127\.0\.0\.1:39571)/,r=>r.abort())
 p.on('dialog',d=>d.accept())
 p.on('response',r=>{if(r.status()>=500)console.log('HTTP',r.status(),new URL(r.url()).pathname)})
 p.on('pageerror',e=>console.log('JS ERROR',e.message.slice(0,90)))
 return p
}
async function page(width=390){
 const b=await chromium.launch(require('./opts.cjs'));browsers.push(b)
 return tab(await b.newContext({viewport:{width,height:844}}))
}
async function login(p,name='admin',reg=false){
 let action=reg?'Register':'Login'
 await go(p,'/Account/'+action)
 const pw=process.env.COFFEE_TEST_PASSWORD
 for(let [k,v] of Object.entries({UserName:name,Password:pw,...(reg?{PhoneNumber:'0900000008',ConfirmPassword:pw}:{})}))await p.fill('[name='+k+']',v)
 await p.click('form[action*="'+action+'"] button.btn-primary')
 await p.waitForSelector('#account-logout',{state:'attached'})
}
const token=async p=>p.locator('input[name=__RequestVerificationToken]').first().inputValue()
async function post(p,path,data={}){
 const res=await p.request.post(base+path,{form:{...data,__RequestVerificationToken:await token(p)},maxRedirects:0})
 if(res.status()>=400)throw Error(path+' HTTP '+res.status())
 return res
}
async function init(p){
 await go(p,'/Menu')
 let id=await p.locator('[data-mode=buyNow]').first().getAttribute('data-id')
 sql('UPDATE MenuItems SET StockQuantity=60,IsSoldOut=0 WHERE Id=?',id)
 return id
}
const count=()=>val('select count(*) from Orders')
const latest=()=>one('select * from Orders order by rowid desc limit 1')
const order=id=>one('select * from Orders where Id=?',id)
const stock=id=>val('select StockQuantity from MenuItems where Id=?',id)
const add=(p,itemId,quantity=1,size='M',note='')=>post(p,'/Cart/Add',{itemId,size,quantity,note})
async function fill(p,addr='Test nearby'){
 await p.fill('#RecipientName','QA Receiver')
 await p.fill('#RecipientPhone','0900000003')
 await p.fill('#Address',addr)
 await p.waitForFunction(()=>!!document.querySelector('[name=RouteToken]')?.value)
}
async function checkout(p,id,qty=1,addr){
 if(qty)await add(p,id,qty)
 await go(p,'/Cart/Checkout')
 await fill(p,addr)
}
const form=p=>p.locator('.checkout-dialog-form').evaluate(f=>Object.fromEntries(new FormData(f)))
async function place(p,id,qty=1,transfer=false){
 await checkout(p,id,qty)
 if(transfer)await p.selectOption('#PaymentMethod','transfer')
 const n=count()
 await p.click('[data-checkout-submit]')
 await p.waitForURL('**/Orders**')
 assert.equal(count(),n+1)
 return latest().Id
}
const balance = async p => {
    const response = await p.request.get(base+'/Account/Profile')
    assert.equal(response.status(), 200)
    return p.evaluate(html => new DOMParser().parseFromString(html, "text/html")
        .querySelector(".points-value").textContent, await response.text())
}
async function status(p,id,status,expectedStatus='Pending',extra={}){
 return post(p,'/AdminOrders/SetStatus',{id,status,expectedStatus,...extra})
}
async function test(name,fn){
 try{await fn();console.log('PASS',name)}
 catch(e){console.log('FAIL',name,e.message.slice(0,220),e.stack.split('\n').find(l=>l.includes('.cjs:')));process.exitCode=1}
}
module.exports=async fn=>{
 try{await fn({page,go,tab,login,token,post,init,add,checkout,fill,form,place,stock,balance,status,count,order,latest,db,sql,one,val,base,test,assert})}
 catch(e){console.log('STOP',e.message.slice(0,220),e.stack.split('\n').find(l=>l.includes('.cjs:')));process.exitCode=1}
 finally{await Promise.all(browsers.map(b=>b.close()));db.close();process.disconnect()}
}
