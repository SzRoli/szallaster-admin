// Szállástér social renderelő.
//   node render.mjs image  <in.html> <out.png> [w=1080] [h=1350]
//   node render.mjs video  <in.html> <out.mp4> [w=1080] [h=1920] [fps=30]
//   node render.mjs frames <in.html> <outDir>  [w=1080] [h=1920] [t1,t2,...]   (állóképek mp-ben)
//   node render.mjs shot   <url>     <out.png> [w=1440] [h=900]  [full=0]
//
// A videó determinisztikus: a CSS/Web animációkat képkockánként léptetjük (nem valós idejű felvétel),
// így szaggatásmentes és éles. A hossz: <body data-duration="16"> (mp).

import { chromium } from 'playwright';
import ffmpegPath from 'ffmpeg-static';
import { spawn } from 'node:child_process';
import { mkdirSync } from 'node:fs';
import { resolve, dirname, join } from 'node:path';
import { pathToFileURL } from 'node:url';

const [mode, input, output, ...rest] = process.argv.slice(2);
if (!mode || !input || !output) {
    console.error('Használat: node render.mjs image|video|frames|shot <bemenet> <kimenet> [w] [h] [...]');
    process.exit(1);
}

const defaults = { image: [1080, 1350], video: [1080, 1920], frames: [1080, 1920], shot: [1440, 900] };
const [dw, dh] = defaults[mode] ?? [1080, 1350];
const w = Number(rest[0] ?? dw);
const h = Number(rest[1] ?? dh);
const url = mode === 'shot' ? input : pathToFileURL(resolve(input)).href;

const browser = await chromium.launch();
try {
    const page = await browser.newPage({ viewport: { width: w, height: h }, deviceScaleFactor: 1 });
    await page.goto(url, { waitUntil: 'networkidle', timeout: 60000 });
    await page.evaluate(() => document.fonts.ready);

    if (mode === 'shot') {
        await page.waitForTimeout(1500);
        mkdirSync(dirname(resolve(output)), { recursive: true });
        await page.screenshot({ path: output, fullPage: rest[2] === '1' });
    } else if (mode === 'image') {
        // Animációk a végállapotba, hogy a statikus kép a "kész" állapotot mutassa.
        await page.evaluate(() => document.getAnimations().forEach(a => { try { a.finish(); } catch { a.pause(); } }));
        mkdirSync(dirname(resolve(output)), { recursive: true });
        await page.screenshot({ path: output });
    } else {
        await page.evaluate(() => document.getAnimations().forEach(a => a.pause()));
        const seek = t => page.evaluate(ms => {
            for (const a of document.getAnimations()) { a.pause(); a.currentTime = ms; }
        }, t * 1000);

        if (mode === 'frames') {
            const times = (rest[2] ?? '1,4,8,12').split(',').map(Number);
            mkdirSync(resolve(output), { recursive: true });
            for (const t of times) {
                await seek(t);
                await page.screenshot({ path: join(output, `t${String(t).replace('.', '_')}s.png`) });
            }
            console.log(`${times.length} állókép: ${output}`);
        } else {
            const fps = Number(rest[2] ?? 30);
            const duration = Number(await page.evaluate(() => document.body.dataset.duration || 15));
            const total = Math.round(duration * fps);
            mkdirSync(dirname(resolve(output)), { recursive: true });

            const ff = spawn(ffmpegPath, [
                '-y', '-f', 'image2pipe', '-framerate', String(fps), '-i', '-',
                '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '18', '-preset', 'medium',
                '-movflags', '+faststart', '-r', String(fps), output,
            ], { stdio: ['pipe', 'ignore', 'pipe'] });
            let ffErr = '';
            ff.stderr.on('data', d => { ffErr += d; });
            const done = new Promise((ok, fail) => ff.on('close', c => c === 0 ? ok() : fail(new Error(ffErr.slice(-2000)))));

            for (let i = 0; i < total; i++) {
                await seek(i / fps);
                const buf = await page.screenshot({ type: 'png' });
                if (!ff.stdin.write(buf)) await new Promise(r => ff.stdin.once('drain', r));
                if (i % fps === 0) process.stdout.write(`\r${Math.round(i / total * 100)}%`);
            }
            ff.stdin.end();
            await done;
            console.log(`\rKész: ${output} (${duration} mp, ${fps} fps, ${w}x${h})`);
        }
    }
    if (mode !== 'video' && mode !== 'frames') console.log(`Kész: ${output}`);
} finally {
    await browser.close();
}
