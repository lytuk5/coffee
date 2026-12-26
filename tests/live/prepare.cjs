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
    ["builder.Services.AddHostedService<TransferExpiry>();",'if (Environment.GetEnvironmentVariable("QA_PERSIST_KEYS") is string keys) builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keys)).SetApplicationName("Coffee-QA-Continuity"); else builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();'],
    ["if (setupAdmin)", "using (var scope = app.Services.CreateScope()) {\n    var database = scope.ServiceProvider.GetRequiredService<CafeDbContext>();\n" +
        fs.readFileSync(path.join(__dirname,"seed.cs.txt"),"utf8") + "\n}\nif (setupAdmin)"]
])
for (const file of ["SqliteMenu.cs","SqliteFixture.cs"])
    fs.copyFileSync(path.join(root,"tests",file),path.join("app","Data",file))
adapt("Data/CafeDbContext.cs",[["OnModelCreatingPartial(modelBuilder);", "OnModelCreatingPartial(modelBuilder); SqliteFixture.Configure(modelBuilder);"]])
// SQLite has neither SQL Server collations nor accent-insensitive instr.
// Compare only the small fixture catalog in memory, then retain SQL paging.
adapt("Controllers/MenuController.cs",[
    ["MenuReviews WITH (UPDLOCK,HOLDLOCK)","MenuReviews"],
    ["Latin1_General_100_BIN2","BINARY"],
    ['items = items.Where(item => EF.Functions.Collate(item.Name.Replace("đ", "d").Replace("Đ", "D"), "Latin1_General_100_CI_AI").Contains(search));',
     `var compare = System.Globalization.CultureInfo.GetCultureInfo("en-US").CompareInfo;
            var catalog = await items.Select(i => new { i.Id, i.Name }).ToListAsync(cancellationToken);
            var matchingIds = catalog.Where(i => compare.IndexOf(i.Name.Replace('đ','d').Replace('Đ','D'), search,
                System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0)
                .Select(i => i.Id).ToArray();
            items = items.Where(i => matchingIds.Contains(i.Id));`]
])
adapt("Services/OrderRepository.cs",[
    [/var resource = [\s\S]*?if \(Exists\(order.Id/,"if (Exists(order.Id"],
    [/ WITH \(HOLDLOCK(, ROWLOCK)?\)/g,""],
    ["database.Orders.Add(order);",'database.Orders.Add(order); int seq=0; foreach(var line in database.ChangeTracker.Entries<OrderItem>()) line.Property<int>("Id").CurrentValue=++seq;']
])
adapt("Services/OrderOperations.cs",[
    [/ WITH \(UPDLOCK(,HOLDLOCK)?\)/g,""],
    ["DATEADD(hour,-7,CreatedAt)","datetime(CreatedAt,'-7 hours')"],
    [/IF NOT EXISTS \(SELECT 1 FROM TransferReviews WHERE TransactionId=\{transactionId\}\)/,""],
    ["N'transfer'","'transfer'"],["SYSUTCDATETIME()","CURRENT_TIMESTAMP"],
    ["SAVE TRANSACTION BeforeExpiry","SAVEPOINT BeforeExpiry"],
    ["ROLLBACK TRANSACTION BeforeExpiry","ROLLBACK TO BeforeExpiry"]
])

// Enable the second synthetic reviewer only in the isolated case 38 process.
if(process.argv.includes("--synthetic-reviewer")) adapt("Controllers/AccountController.cs",[
    ["if (normalized == AdminSetup.UserName.ToUpperInvariant())",
     'var secondReviewer = normalized == "REVIEWER_QA" && Environment.GetEnvironmentVariable("QA_SECOND_REVIEWER") == "1";\n        if (secondReviewer || normalized == AdminSetup.UserName.ToUpperInvariant())'],
    ["a.UserName == AdminSetup.UserName", 'a.UserName == (secondReviewer ? "reviewer_qa" : AdminSetup.UserName)'],
    ['SignIn(admin.UserName, "admin",', 'SignIn(admin.UserName, secondReviewer ? "reviewer_qa" : "admin",']
])
// Only the isolated copy gets a test clock and deterministic distances.
adapt("Models/Settings/OnlineSettings.cs",[
    ["IsOpen(TimeOnly.FromDateTime(DateTime.UtcNow.AddHours(7)))",
     'IsOpen(Environment.GetEnvironmentVariable("QA_CLOCK") is string clock ? TimeOnly.ParseExact(File.ReadAllText(clock), "HH:mm", System.Globalization.CultureInfo.InvariantCulture) : TimeOnly.FromDateTime(DateTime.UtcNow.AddHours(7)))']
])
for(const meters of [1999,2000,2001])
    fs.appendFileSync("addresses-test.tsv","\n106.70"+meters+",10.772500\tTest distance "+meters+"\t\t\tTest area")
const mockSource=fs.readFileSync("mock-route.cjs","utf8")
const mockDistances=mockSource.replace("const distance=shop===pin", 'const distance=pin.endsWith("106.701999")?1999:pin.endsWith("106.702")||pin.endsWith("106.702000")?2000:pin.endsWith("106.702001")?2001:shop===pin')
assert.notEqual(mockDistances,mockSource)
fs.writeFileSync("mock-route.cjs",mockDistances)
