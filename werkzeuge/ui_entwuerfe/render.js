const { chromium } = require('playwright');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1600, height: 900 }, deviceScaleFactor: +process.argv[2] || 1 });
  for (const f of process.argv.slice(3)) { await p.goto('file:///tmp/ui/' + f + '.html'); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(150); await p.screenshot({ path: '/tmp/ui/out/' + f + '.png' }); }
  await b.close();
})();
