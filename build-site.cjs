// Only stage the public site and the documented Windows release.
const fs = require('node:fs');
const {createHash} = require('node:crypto');
const assert = require('node:assert/strict');
process.chdir(__dirname);
const binary = fs.readFileSync('downloads/ControlPad.exe');
const hash = createHash('sha256').update(binary).digest('hex');
const documented = fs.readFileSync('README.md','utf8').split('## Download verification').pop().match(/\b[a-f0-9]{64}\b/i);
assert.equal(hash, documented?.[0].toLowerCase(), 'Release does not match README checksum');
const html = fs.readFileSync('site/index.html','utf8');
const paths = ['index.html', 'style.css', 'demo.js', '_headers'];
for (const asset of ['style.css', 'demo.js', 'ControlPad.exe']) {
  assert(html.includes('="/' + asset + '"'), 'Missing public link to ' + asset);
}
fs.mkdirSync('dist', { recursive: true });
for (const existing of fs.readdirSync('dist', {withFileTypes:true})) {
  assert(existing.isFile() && [...paths, 'ControlPad.exe'].includes(existing.name), 'Unexpected output in dist');
}
for (const path of paths) fs.copyFileSync('site/' + path, 'dist/' + path);
fs.writeFileSync('dist/ControlPad.exe', binary);
console.log('ControlPad website ready. Verified Windows download ' + hash);
