const test = require('node:test')
const assert = require('node:assert/strict')
const inspect = require('./check-server-log.cjs')
const ok = 'PASS example\n'
const cart = 'PASS 59 restart after commit before client follows redirect'
const stale = [
    'fail: Microsoft.AspNetCore.Antiforgery.DefaultAntiforgery[7]',
    '   AntiforgeryValidationException: The antiforgery token could not be decrypted.',
    '   CryptographicException: Error occurred during a cryptographic operation.'
].join('\r\n')
const hub = [
    'fail: Microsoft.AspNetCore.SignalR.Internal.DefaultHubDispatcher[8]',
    "   Failed to invoke hub method 'GetConversations'.",
    '   Microsoft.AspNetCore.SignalR.HubException: Phiên đã hết hiệu lực.',
    '   at CafeDuaHau.Hubs.ChatGuard.InvokeMethodAsync()'
].join('\n')
const reviewer = 'PASS 38 distinct reviewers, conflicting decisions and stale retries'
const synthetic = {synthetic:true}
const rejected = (...args) => assert(inspect(...args).issues.length > 0)
test('clean server requires completed cases',()=>{
    assert.deepEqual(inspect('cart3',ok,''),{known:[],issues:[]})
    for (const output of ['',ok+'FAIL sample',ok+'STOP sample',ok+'JS ERROR sample',ok+'HTTP 500'])
        rejected('cart3',output,'')
})
test('unrecognized errors cannot hide behind a passing case',()=>{
    for(const error of ['crit: Fixture[1]', 'fail: Other[2]', 'Unhandled exception.'])
        rejected('cart3',cart,stale+'\n'+error)
    rejected('cart3',cart,stale+'\n  System.InvalidOperationException: sample')
})
test('stale tokens require the matching restart scenario',()=>{
    assert.equal(inspect('cart3',cart,stale).known.length,1)
    rejected('cart3',ok,stale)
    rejected('continuity',cart,stale)
    rejected('cart3',cart,stale+'\n'+stale)
})
test('synthetic chat exception never covers another suite or a write',()=>{
    assert.equal(inspect('review38',reviewer,hub,synthetic).known.length,1)
    rejected('review38',reviewer,hub)
    rejected('conversations',reviewer,hub,synthetic)
    rejected('review38',reviewer,hub.replace('GetConversations','SendMessage'),synthetic)
    rejected('review38',reviewer,Array(5).fill(hub).join('\n'),synthetic)
})
test('duplicate account classification requires both EF events and the specific constraint',()=>{
    const output='PASS case-insensitive concurrent registration and logout on both devices'
    const insert='fail: Microsoft.EntityFrameworkCore.Database.Command[20102]\n   INSERT INTO "CustomerAccounts"'
    const update="fail: Microsoft.EntityFrameworkCore.Update[10000]\n    SQLite Error 19: 'UNIQUE constraint failed: CustomerAccounts.NormalizedUserName'"
    const pair=insert+'\n'+update
    assert.equal(inspect('accountflows',output,pair).known.length,1)
    rejected('accountflows',output,pair.replace('NormalizedUserName','Id'))
    rejected('accountflows',output,insert)
    rejected('accountflows',output,update)
    rejected('accountflows',ok,pair)
})
