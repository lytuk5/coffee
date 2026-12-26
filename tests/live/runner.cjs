const {spawn}=require("node:child_process")
const fs=require("node:fs"),crypto=require("node:crypto"),assert=require("node:assert/strict")
const suite=process.argv[2]
assert(["cart3","roles","cancel4","delivery","native","payments","resilience","ux3","extra","review38","shop","survey","preview","checkoutreview","reloadreview","voucherreview","voucherrace","conversations","accountflows","adminaccounts","sessionlock","uiaccess","continuity","boundaries","limits","statement","freeship","historyshift","shopper","foodmenu","foodprogress","cartedit","foodcheckout","foodroute","loyaltychoice","registrationbonus","storehours","mergeflow","billdetails","motion","protections"].includes(suite))
assert(/^D:\\coffee-qa\\live\\suite-[a-f0-9]{32}$/i.test(__dirname))
const base="http://127.0.0.1:39571"
const env={QA_CAPTURE:process.env.QA_CAPTURE==='1'?'1':'0'}
for(const key of ["PATH","SYSTEMROOT","WINDIR","COMSPEC","TEMP","TMP","APPDATA","LOCALAPPDATA","USERPROFILE","HOME","DOTNET_ROOT","DOTNET_CLI_HOME","PLAYWRIGHT_BROWSERS_PATH"])
    if(process.env[key])env[key]=process.env[key]
Object.assign(env,{
    QA_SECOND_REVIEWER:suite==="review38"?"1":"0",ASPNETCORE_URLS:base,ASPNETCORE_ENVIRONMENT:"Development",QA_DB:__dirname+"/run"+Date.now()+".db",
    COFFEE_TEST_PASSWORD:"Aa9!"+crypto.randomBytes(12).toString("hex"),
    ConnectionStrings__CafeDatabase:"Database=CafeDuaHauTest_live",
    Geoapify__ApiKey:"local-fixture",Delivery__Provider:"Geoapify",
    BankTransfer__BankName:"Test",BankTransfer__AccountNumber:"0000000000",
    BankTransfer__AccountName:"TEST ONLY",BankTransfer__BankCode:"MB",
    BankTransfer__WebhookApiKey:suite==="payments"?crypto.randomUUID():"",
    Logging__LogLevel__Default:"Error"
})
if(suite==="continuity") {
    const keys=__dirname+"/isolated-keys-"+crypto.randomUUID()
    fs.mkdirSync(keys)
    env.QA_PERSIST_KEYS=keys
}
if(suite==="boundaries"){
    env.QA_CLOCK=__dirname+"/clock-"+crypto.randomUUID()+".txt"
    fs.writeFileSync(env.QA_CLOCK,"12:00")
}
const log=fs.openSync(suite+"-server.log","w")
const start=(prog,args,cwd=".")=>spawn(prog,args,{cwd,env,windowsHide:true,stdio:["ignore",log,log]})
const server=()=>start(env.DOTNET_ROOT+"/dotnet.exe",["bin/Release/net10.0/do_an_1.dll"],"app")
const mock=start(process.execPath,["mock-route.cjs"])
let app=server()
async function ready(){
    for(let n=0;n<120;n++){
        await new Promise(r=>setTimeout(r,250))
        if(app.exitCode!==null||mock.exitCode!==null)throw Error("Local fixture startup failed")
        if((await fetch(base+"/Menu",{signal:AbortSignal.timeout(4000)}).catch(()=>null))?.ok)return
    }
    throw Error("Local fixture timed out")
}
async function stop(child){
    if(child.exitCode!==null||child.signalCode!==null)return
    await new Promise(done=>{child.once("exit",done);child.kill()})
}
async function run(){
    await ready()
    const test=spawn(process.execPath,[suite+".cjs"],{env,windowsHide:true,stdio:["ignore","inherit","inherit","ipc"]})
    test.on("message",async message=>{
        if(message!=="restart")return
        try{await stop(app);app=server();await ready();test.send("ready")}
        catch{if(test.connected)test.send("failed")}
    })
    const timeout=setTimeout(()=>test.kill(),180000)
    process.exitCode=(await new Promise(r=>test.on("exit",r)))??1
    clearTimeout(timeout)
}
run().finally(async()=>{await Promise.all([stop(app),stop(mock)]);fs.closeSync(log)})
