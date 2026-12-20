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
function page(sessionStorage, version="cart1", statuses=[200], address="Default address") {
    const timers = new Map(), requests = [], nodes = {}
    const node = key => nodes[key] ??= {value:"", dataset:{base:"100"}, classList:{remove(){},toggle(){}},
        addEventListener(k,fn){this[k]=fn}, dispatchEvent(){}, setAttribute(){}, querySelector:node}
    const form=node("form")
    form.elements=Object.fromEntries("RecipientName RecipientPhone Address Note Voucher RouteToken CheckoutToken DeliveryPin QuotedFee PaymentMethod __RequestVerificationToken".split(" ").map(k=>[k,node(k)]))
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
            return {status,ok:status===200,headers:{get:()=>null},
                json:async()=>({token:"fresh",fee:17000,meters:1200,remainingMs:90000})}
        }}
    vm.runInNewContext(online,env)
    return {node,timers,requests,env}
}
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
test("whole order switches to approval after remaining 1s at 4:59",()=>{
    const {env,node,timers}=page(storage())
    const form=node("cancel")
    form.dataset.directMs="1000"
    form.elements={requestApproval:{value:"false"}}
    env.document.querySelector=k=>k==="[data-stages]"?{querySelectorAll:()=>[form]}:null
    vm.runInNewContext(online,env)
    assert.equal(form.elements.requestApproval.value,"false")
    timers.get(1000)()
    assert.equal(form.elements.requestApproval.value,"true")
    assert.equal(node("button").textContent,"Yêu cầu hủy đơn")
})
