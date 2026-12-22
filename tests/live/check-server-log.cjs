const fs = require('node:fs')
const path = require('node:path')

// The isolated runner writes ASP.NET console output at Error level. Keep the
// raw log and require the matching business assertions for expected failures.
function inspect(suite, output, log, options = {}) {
    const lines = output.replaceAll('\r','').split('\n')
    const passed = title => lines.includes('PASS ' + title)
    const issues = []
    const known = []
    if (!lines.some(line => line.startsWith('PASS ')) ||
        lines.some(line => /^(FAIL|STOP|HTTP 5|JS ERROR)/.test(line))) issues.push('case output')

    const events = log.replace(/^\uFEFF/, '').replaceAll('\r','').trim()
        .split(/(?=^(?:fail|crit|warn|info|dbug|trce): )/m).filter(Boolean)
    const command = 'fail: Microsoft.EntityFrameworkCore.Database.Command[20102]'
    const update = 'fail: Microsoft.EntityFrameworkCore.Update[10000]'
    const antiforgery = 'fail: Microsoft.AspNetCore.Antiforgery.DefaultAntiforgery[7]'
    const hub = 'fail: Microsoft.AspNetCore.SignalR.Internal.DefaultHubDispatcher[8]'
    const title = block => block?.split('\n',1)[0]
    const unexpected = (block, allowed) => block.split('\n').some(line =>
        /Unhandled exception|(?:Exception|Error)(?: \([^)]*\))?:/i.test(line) &&
        !allowed.some(text => line.includes(text)))
    for (let i=0; i<events.length; i++) {
        const block = events[i]
        const head = title(block)
        const next = events[i+1]
        if (suite === 'accountflows' && passed('case-insensitive concurrent registration and logout on both devices') &&
            head === command && title(next) === update && !known.length &&
            /INSERT INTO "CustomerAccounts"/.test(block) && !unexpected(block, []) &&
            next.includes("SQLite Error 19: 'UNIQUE constraint failed: CustomerAccounts.NormalizedUserName'") &&
            !unexpected(next, ['Microsoft.EntityFrameworkCore.DbUpdateException: An error occurred while saving',
                "SQLite Error 19: 'UNIQUE constraint failed: CustomerAccounts.NormalizedUserName'"])) {
            known.push('concurrent registration, duplicate normalized name')
            i++
        } else if (suite === 'cart3' && passed('59 restart after commit before client follows redirect') &&
            head === antiforgery && !known.length &&
            block.includes('AntiforgeryValidationException: The antiforgery token could not be decrypted.') &&
            block.includes('CryptographicException: Error occurred during a cryptographic operation.') &&
            !unexpected(block, ['AntiforgeryValidationException: The antiforgery token could not be decrypted.',
                'CryptographicException: Error occurred during a cryptographic operation.'])) {
            known.push('restart with ephemeral keys, stale antiforgery token')
        } else if (suite === 'review38' && options.synthetic &&
            passed('38 distinct reviewers, conflicting decisions and stale retries') &&
            head === hub && known.length < 4 &&
            /Failed to invoke hub method '(GetConversations|IncomingSince|GetMessages|ExistingIncomingMessages)'/i.test(block) &&
            block.includes('Microsoft.AspNetCore.SignalR.HubException: Phiên đã hết hiệu lực.') &&
            block.includes('ChatGuard.InvokeMethodAsync') &&
            !unexpected(block, ['Microsoft.AspNetCore.SignalR.HubException: Phiên đã hết hiệu lực.'])) {
            known.push('synthetic reviewer, chat read rejected')
        } else {
            // Never echo exception bodies, SQL parameters or request values into the summary.
            const category = /^(fail|crit): [\w.]+\[\d+\]$/.test(head) ? head : 'unclassified output'
            issues.push('event ' + (i+1) + ' ' + category)
        }
    }
    return {known, issues}
}

if (require.main === module) {
    const [suite, mode] = process.argv.slice(2)
    if (!/^[a-z0-9]+$/.test(suite)) throw Error('Invalid suite')
    const read = suffix => fs.readFileSync(path.resolve(suite + suffix),'utf8')
    const {known, issues} = inspect(suite, read('.log'), read('-server.log'), {synthetic:mode === 'synthetic'})
    for (const item of new Set(known)) console.log('QA NOTE',suite,known.filter(v=>v===item).length,item)
    for (const issue of issues) console.error('QA ERROR',suite,issue)
    if (issues.length) process.exitCode = 1
}
module.exports = inspect
