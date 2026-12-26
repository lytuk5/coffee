require('./qa.cjs')(async ({ page, go, test, assert }) => {
    const animation = (p, selector) => p.locator(selector).first().evaluate(el => getComputedStyle(el).animationName)
    await test('Menu navigation and dialogs use short visible entrance animations', async () => {
        const p = await page(1280)
        await p.emulateMedia({ reducedMotion: 'no-preference' })
        await go(p, '/Menu')
        assert.equal(await animation(p, '#app-root'), 'coffee-page')
        assert.equal(await animation(p, '.coffee-menu .menu-grid'), 'coffee-rise')
        assert.equal(await p.evaluate(() => getComputedStyle(document.documentElement).backgroundColor), 'rgb(247, 250, 248)')
        assert.equal(await animation(p, '.coffee-hero-photo'), 'coffee-photo')
        assert.equal(await animation(p, '#coffee-hero-title'), 'coffee-intro')
        assert.equal(await animation(p, '.menu-item-card'), 'coffee-intro')
        const photo = p.locator('.menu-item-card:not(.is-sold-out) .menu-item-image img').first()
        await photo.hover()
        await p.waitForFunction(() => getComputedStyle(document.querySelector('.menu-item-card:hover img')).scale === '1.05')
        // Inspect rendered compositor frames between two same-origin pages.
        const cdp = await p.context().newCDPSession(p)
        const frames = []
        cdp.on("Page.screencastFrame", async ({ data, sessionId }) => {
            frames.push(data)
            await cdp.send("Page.screencastFrameAck", { sessionId }).catch(() => {})
        })
        await cdp.send("Page.startScreencast", { format:"png", maxWidth:480, maxHeight:360, everyNthFrame:1 })
        await p.waitForTimeout(200)
        await Promise.all([p.waitForNavigation(), p.selectOption('#menu-category', 'ca-phe')])
        await p.waitForTimeout(350)
        await cdp.send("Page.stopScreencast")
        await cdp.detach()
        assert(frames.length >= 2, "need samples before and after navigation")
        const painted = await p.evaluate(async frames => {
            const canvas = document.createElement("canvas")
            const ctx = canvas.getContext("2d", {willReadFrequently:true})
            return Promise.all(frames.map(async data => {
                const image = new Image()
                image.src = "data:image/png;base64," + data
                await image.decode()
                canvas.width = image.width
                canvas.height = image.height
                ctx.drawImage(image,0,0)
                const pixels = ctx.getImageData(0,0,image.width,image.height).data
                let n = 0
                for (let i=0; i<pixels.length; i+=4) if (Math.min(pixels[i],pixels[i+1],pixels[i+2]) < 216) n++
                return n * 4 / pixels.length
            }))
        },frames)
        console.log("Sampled",painted.length,"frames, minimum visible content",Math.round(Math.min(...painted)*1000)/10,"%")
        assert(painted.every(x=>x>.005),"blank frame while choosing a category")
        assert.equal(await animation(p, '.coffee-menu .menu-grid'), 'coffee-rise')
        assert(await p.locator('#mon-ca-phe-den').isVisible())
        await p.click('[data-open-login]')
        await p.waitForSelector('#login-dialog[open]')
        assert.equal(await animation(p, '#login-dialog'), 'coffee-dialog')
        await p.keyboard.press('Escape')
        await p.waitForSelector('#login-dialog', { state: 'hidden' })
    })
    await test('Reduced motion leaves menu and navigation immediately visible', async () => {
        const p = await page(390)
        await p.emulateMedia({ reducedMotion: 'reduce' })
        await go(p, '/Menu')
        for (const selector of ['#app-root', '.coffee-menu .menu-grid', '.coffee-hero-photo', '#coffee-hero-title', '.menu-item-card']) {
            assert.equal(await animation(p, selector), 'none')
            assert(await p.locator(selector).first().isVisible())
        }
        await p.click('#mobile-menu-toggle')
        await p.waitForSelector('#main-navigation')
        assert.equal(await animation(p, '#main-navigation'), 'none')
    })
})
