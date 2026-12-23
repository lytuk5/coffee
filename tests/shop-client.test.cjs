const test = require("node:test")
const assert = require("node:assert/strict")
const vm = require("node:vm")
const source = file => require("node:fs").readFileSync(__dirname+"/../coffee/wwwroot/js/"+file+".js","utf8")
const online = source("online"), guest = source("guest-visit")
function storage() {
    const data = new Map()
    return {getItem:k=>data.get(k), setItem:(k,v)=>data.set(k,v), removeItem:k=>data.delete(k)}
}
for (const [type,marked,other,resets] of [
    ["navigate",true,false,0], ["navigate",false,false,1], ["navigate",false,true,0],
    ["reload",true,false,0], ["back_forward",true,false,1]
]) test("guest "+[type,marked,other], async () => {
    const dataset = {}
    let posts = 0
    const env = {sessionStorage:storage(), location:{replace(){}}, history:{replaceState(){}},
        document:{currentScript:{dataset}},window:{addEventListener(){}},
        performance:{getEntriesByType:()=>[{type}]},navigator:{},
        fetch:async()=>{posts++;return {ok:true}}}
    if(marked) vm.runInNewContext(guest,env)
    dataset.reset="/Cart/NewGuestVisit"
    env.navigator.locks={request:async(k,opt,fn)=>fn(!other)}
    vm.runInNewContext(guest,env)
    await new Promise(setImmediate)
    assert.equal(posts,resets)
})
function page(sessionStorage, version="cart1", statuses=[200], address="Default address",postNavigation=null) {
    const timers = new Map(), requests = [], nodes = {}
    const node = key => nodes[key] ??= {value:"", parentElement:{firstChild:{textContent:""},querySelector:()=>null}, toggleAttribute(name, enabled){this[name]=enabled}, dataset:{base:"100"}, classList:{remove(){},toggle(){}},
        addEventListener(k,fn){this[k]=fn}, replaceChildren(){this.childElementCount=0}, dispatchEvent(){}, setAttribute(){}, querySelector:node}
    const form=node("form")
    if(postNavigation){
        form.dataset.postback="yes"
        node("window").performance={getEntriesByType:()=>[{type:postNavigation}]}
        node("RouteToken").value="server"
    }
    form.elements=Object.fromEntries("RecipientName RecipientPhone Address Note PointsUserName Voucher RouteToken CheckoutToken DeliveryPin QuotedFee PaymentMethod __RequestVerificationToken".split(" ").map(k=>[k,node(k)]))
    node("PaymentMethod").options=[{},{}]
    node("Address").value=address
    node("CheckoutToken").value=version
    const env={sessionStorage,location:{pathname:"/Cart/Checkout"},window:node("window"),
        document:{querySelector:k=>k===".checkout-dialog-form"?form:null},
        AbortController,URLSearchParams,Event,
        setTimeout:(fn,ms)=>{timers.set(ms,fn);return ms},clearTimeout:k=>timers.delete(k),
        fetch:async(_,opts)=>{
            requests.push(opts.body.get("address"))
            const status=statuses.shift()
            if(status==="offline") throw new TypeError("offline")
            if(status==="slow") return new Promise((_,reject)=>opts.signal.addEventListener("abort",()=>reject(opts.signal.reason)))
            return {status,ok:status===200,headers:{get:()=>null},
                json:async()=>({token:"fresh",fee:17000,meters:1200,remainingMs:90000})}
        }}
    vm.runInNewContext(online,env)
    return {node,timers,requests,env}
}
for(const type of ["navigate","reload"]) test("checkout POST "+type,async()=>{
    const store=storage(),first=page(store)
    first.node("PointsUserName").value="new_member"
    first.node("window").pagehide()
    const next=page(store,"cart1",[200],"Default address",type)
    await new Promise(setImmediate)
    assert.equal(next.node("PointsUserName").value,type==="reload"?"new_member":"")
    assert.equal(next.node("RouteToken").value,type==="reload"?"fresh":"server")
    assert.equal(next.requests.length,type==="reload"?1:0)
})
for(const address of ["Hem 123 duong A",""]) test("reload recipient "+address,async()=>{
    const store=storage(), first=page(store)
    for(const key of ["RecipientName","RecipientPhone","Note"]) first.node(key).value="test-"+key
    first.node("PaymentMethod").value="transfer"
    first.node("Address").value=address
    first.node("RouteToken").value="obsolete"
    first.node("window").pagehide()
    const next=page(store)
    assert.equal(next.node("Address").value,address)
    for(const key of ["RecipientName","RecipientPhone","Note"]) assert.equal(next.node(key).value,"test-"+key)
    assert.equal(next.node("RouteToken").value,"")
    assert.equal(next.node("[data-checkout-submit]").disabled,true)
    await new Promise(setImmediate)
    if(address) assert.equal(next.node("PaymentMethod").value,"transfer")
    assert.deepEqual(next.requests,address?[address]:[])
    assert.equal(next.node("RouteToken").value,address?"fresh":"")
    assert.equal(next.node("[data-checkout-submit]").disabled,!address)
})
test("different cart cannot restore draft",()=>{
    const store=storage()
    page(store,"previous",[200],"Old recipient").node("window").pagehide()
    assert.equal(page(store).node("Address").value,"Default address")
})
for(const status of [200,429]) test("429 retry once then "+status,async()=>{
    const p=page(storage(),"cart",[429,status])
    await new Promise(setImmediate)
    assert.equal(p.node("[data-checkout-submit]").disabled,true)
    await p.timers.get(60000)()
    assert.equal(p.timers.has(60000),false)
    assert.equal(p.requests.length,2)
    assert.equal(p.node("[data-checkout-submit]").disabled,status!==200)
})
test("address change cancels delayed retry",async()=>{
    const p=page(storage(),"cart",[429,200])
    await new Promise(setImmediate)
    p.node("Address").value="New address"
    p.node("Address").input()
    assert(!p.timers.has(60000))
    await p.timers.get(800)()
    assert.deepEqual(p.requests,["Default address","New address"])
})
test("cancel action disappears after remaining 1s at 4:59",()=>{
    const {env,node,timers}=page(storage())
    const form=node("cancel")
    form.dataset.directMs="1000"
    let removed=false
    form.remove=()=>{removed=true}
    env.document.querySelector=k=>k==="[data-stages]"?{querySelectorAll:()=>[form]}:null
    vm.runInNewContext(online,env)
    assert.equal(removed,false)
    timers.get(1000)()
    assert.equal(removed,true)
})

for(const failure of ["offline","slow"]) test("shipping recovery without retyping: "+failure,async()=>{
    const p=page(storage(),"cart",[failure,200])
    if(failure==="slow") p.timers.get(15000)()
    await new Promise(setImmediate)
    const retry=p.node("[data-retry-shipping]")
    assert.equal(retry.hidden,false)
    assert.equal(p.node("[data-checkout-submit]").disabled,true)
    await retry.click()
    assert.equal(retry.hidden,true)
    assert.equal(p.node("[data-checkout-submit]").disabled,false)
    assert.deepEqual(p.requests,["Default address","Default address"])
})
test("voucher change blocks stale total even when shipping succeeds", async()=>{
    const p=page(storage())
    p.node("Voucher").value="SALE"
    p.node("Voucher").input()
    await new Promise(setImmediate)
    assert.equal(p.node("[data-checkout-submit]").disabled,true)
    assert.equal(p.node("form").dataset.quoteDirty,"true")
})
test("reconnect once for the latest address, never for an existing quote", async()=>{
    const p=page(storage(),"cart",["offline",200])
    await new Promise(setImmediate)
    p.node("window").online()
    p.node("window").online()
    await new Promise(setImmediate)
    assert.equal(p.requests.length,2)
    assert.equal(p.node("[data-checkout-submit]").disabled,false)
    p.node("window").online()
    assert.equal(p.requests.length,2)
})
test("online never bypasses shipping rate limit",async()=>{
    const p=page(storage(),"cart",[429,200])
    await new Promise(setImmediate)
    p.node("window").online()
    assert.equal(p.requests.length,1)
    assert(p.timers.has(60000))
})
test("undo voucher edit reuses quote, address edit invalidates it",async()=>{
    const p=page(storage())
    await new Promise(setImmediate)
    const voucher=p.node("Voucher"),submit=p.node("[data-checkout-submit]")
    voucher.value="SALE";voucher.input()
    assert(submit.disabled)
    voucher.value=" ";voucher.input()
    assert.equal(submit.disabled,false)
    assert.equal(p.requests.length,1)
    voucher.value="SALE";voucher.input()
    p.node("Address").value="X"
    p.node("Address").input()
    voucher.value="";voucher.input()
    assert(submit.disabled)
    assert.equal(p.node("RouteToken").value,"")
})
function payment(responses) {
    let wall=0
    const nodes={}, intervals={}, events={}, redirects=[]
    const sheet={dataset:{seconds:"900",back:"/Orders"},querySelector:k=>nodes[k]??={textContent:"waiting",hidden:false}}
    vm.runInNewContext(source("customer-orders"),{
        document:{querySelector:()=>sheet,addEventListener:(k,f)=>events[k]=f},
        window:{location:{replace:url=>redirects.push(url)},addEventListener:(k,f)=>events[k]=f},
        Date:{now:()=>wall},performance:{now:()=>0},AbortSignal,
        setInterval:(fn,ms)=>{intervals[ms]=fn;return ms},clearInterval:id=>delete intervals[id],
        fetch:async()=>{
            const response=responses.shift()
            if(!response) throw Error("offline")
            return {ok:true,status:response.status||200,json:async()=>response}
        }
    })
    return {nodes,redirects,check:intervals[4000],resume:ms=>{wall=ms;return events.visibilitychange()}}
}
for(const state of [{awaiting:false},{awaiting:true,expired:true},{status:404}])
    test("stop displaying transfer details "+JSON.stringify(state),async()=>{
        const p=payment([state])
        await p.check()
        await p.check()
        assert.equal(p.nodes[".pay-columns"].hidden,true)
        assert.deepEqual(p.redirects,["/Orders"])
    })
test("return from banking app at 14:59 and 15:00 with suspended tab",async()=>{
    const p=payment([{awaiting:true}])
    await p.resume(899000)
    assert.equal(p.nodes.time.textContent,"00:01")
    assert.equal(p.redirects.length,0)
    await p.resume(900000)
    assert.equal(p.nodes.time.textContent,"00:00")
    assert.equal(p.nodes[".pay-columns"].hidden,true)
    assert.deepEqual(p.redirects,["/Orders"])
})
test("payment polling restores status after network failure",async()=>{
    const p=payment([null,{awaiting:true}])
    await p.check()
    assert.match(p.nodes[".pay-check"].textContent,/thử lại/)
    await p.check()
    assert.equal(p.nodes[".pay-check"].textContent,"waiting")
    assert.equal(p.redirects.length,0)
})

test("F5 restores assisted account and voucher but requires a new quote",async()=>{
    const store=storage(), first=page(store)
    first.node("Voucher").value="SALE"
    first.node("PointsUserName").value="demo"
    first.node("window").pagehide()
    const next=page(store)
    await new Promise(setImmediate)
    assert.equal(next.node("Voucher").value,"SALE")
    assert.equal(next.node("PointsUserName").value,"demo")
    assert.equal(next.node("[data-checkout-submit]").disabled,true)
    assert.equal(next.node("form").dataset.quoteDirty,"true")
    next.node("window").pagehide()
    const other=page(store,"different")
    assert.equal(other.node("PointsUserName").value,"")
    assert.equal(other.node("Voucher").value,"")
})

test("silent admin reconnect shows pending orders and cancellation requests",async()=>{
    const alert={dataset:{latest:"/Store/Latest"}}
    let retry, result, reconnect, arrived, delay, requests=0
    vm.runInNewContext(online,{window:{addEventListener(name,fn){if(name==="online") reconnect=fn; if(name==="order-arrived") arrived=fn}},
        sessionStorage:storage(),AbortController,clearTimeout(){},
        document:{querySelector:k=>k==="[data-latest]"?alert:null},
        setTimeout:(fn,ms)=>{retry=fn;delay=ms},fetch:async()=>{
            requests++
            if(!result) throw Error("offline")
            return {ok:true,json:async()=>result}
        }})
    await new Promise(setImmediate)
    result={latest:"test-123456",pending:3,cancellations:1}
    reconnect()
    for(const detail of ["one","two","test-123456"]) arrived({detail})
    assert.equal(delay,250)
    await retry()
    assert.equal(requests,2)
    assert.equal(alert.hidden,false)
    assert.match(alert.textContent,/3 đơn chờ xử lý · 1 yêu cầu hủy/)
    result={...result,pending:0,cancellations:0}
    await retry()
    assert.equal(alert.hidden,true)
})

for (const key of ["reported","confirmed"]) test("history refresh on "+key+" alone",async()=>{
    let replaced=false, tick
    const card={dataset:{live:"demo",stage:"0",review:"",reported:"0",confirmed:"0"},replaceWith(){replaced=true}}
    const list={dataset:{stages:"/Orders/Stages"},querySelectorAll:k=>k==="[data-live]"?[card]:[]}
    const env={sessionStorage:storage(),document:{querySelector:k=>k==="[data-stages]"?list:null},
        setTimeout:fn=>{tick=fn},URL,location:{href:"https://example.test/Orders"},
        DOMParser:class {parseFromString(){return {getElementById:()=>({querySelectorAll:()=>[]})}}},
        fetch:async()=>({ok:true,json:async()=>({demo:{status:0,review:"",reported:false,confirmed:false,[key]:true}}),text:async()=>""})}
    vm.runInNewContext(online,env)
    await tick()
    assert.equal(replaced,true)
})
