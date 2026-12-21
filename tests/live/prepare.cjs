/* Run only from a new directory made by run.ps1. Adapt SQL dialect in that copy only. */
const fs = require("node:fs")
const path = require("node:path")
const assert = require("node:assert/strict")
const root = path.resolve(__dirname, "../..")
const dir = process.cwd()
assert(/^D:\\coffee-qa\\live\\suite-[a-f0-9]{32}$/i.test(dir))
assert(!fs.existsSync("app"))
fs.mkdirSync("app")
for (const name of ["Controllers","Data","Helpers","Hubs","Models","Services","Views","wwwroot","Program.cs","do_an_1.csproj"])
    fs.cpSync(path.join(root,"coffee",name),path.join("app",name),{recursive:true})
for (const name of fs.readdirSync(__dirname).filter(n => n.endsWith(".cjs") && n !== "prepare.cjs"))
    fs.copyFileSync(path.join(__dirname,name),name)
fs.copyFileSync(path.join(root,"tests","mock-route.cjs"),"mock-route.cjs")
const addresses=fs.readFileSync(path.join(root,"tests","addresses-test.tsv"),"utf8").trimEnd()
fs.writeFileSync("addresses-test.tsv",addresses+"\n106.698200,10.772500\tTest street, Apt 8, Floor 3, Gate B\t\t\tTest area\n")
function adapt(file, pairs) {
    const dest=path.join("app",file)
    let text=fs.readFileSync(dest,"utf8").replaceAll("\r\n","\n")
    for(const [match,replacement] of pairs) {
        const changed=text.replace(match,replacement)
        assert.notEqual(changed===text,true,"Unexpected application source in "+file)
        text=changed
    }
    fs.writeFileSync(dest,text)
}
adapt("do_an_1.csproj",[
    [/<UserSecretsId>.*<\/UserSecretsId>/,""],
    ["</ItemGroup>",'<PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="10.0.16" /></ItemGroup>']
])
adapt("Program.cs",[
    ['options.UseSqlServer(builder.Configuration.GetConnectionString("CafeDatabase"))','options.UseSqlite("Data Source="+Environment.GetEnvironmentVariable("QA_DB")+";Pooling=False")'],
    ["builder.Services.AddHostedService<TransferExpiry>();","builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();"],
    ["    database.Database.Migrate();",fs.readFileSync(path.join(__dirname,"seed.cs.txt"),"utf8")]
])
adapt("Data/CafeDbContext.cs",[[/Latin1_General_100_CI_AS/g,"NOCASE"]])
adapt("Services/OrderRepository.cs",[
    [/var resource = [\s\S]*?if \(Exists\(order.Id/,"if (Exists(order.Id"],
    [" WITH (HOLDLOCK)",""],
    ["database.Orders.Add(order);",'database.Orders.Add(order); int seq=0; foreach(var line in database.ChangeTracker.Entries<OrderItem>()) line.Property<int>("Id").CurrentValue=++seq;']
])
adapt("Services/OrderOperations.cs",[
    [/var key = \$"SePay:[\s\S]*?if \(database.Orders.Any/,"if (database.Orders.Any"],
    [/ WITH \(UPDLOCK(,HOLDLOCK)?\)/g,""],
    ["DATEADD(hour,-7,CreatedAt)","datetime(CreatedAt,'-7 hours')"],
    [/IF NOT EXISTS \(SELECT 1 FROM TransferReviews WHERE TransactionId=\{transactionId\}\)/,""],
    ["N'transfer'","'transfer'"],["SYSUTCDATETIME()","CURRENT_TIMESTAMP"],
    ["SAVE TRANSACTION BeforeExpiry","SAVEPOINT BeforeExpiry"],
    ["ROLLBACK TRANSACTION BeforeExpiry","ROLLBACK TO BeforeExpiry"]
])
