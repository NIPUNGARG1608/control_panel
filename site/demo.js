const pieces = document.querySelectorAll('.piece');
const buttons = document.querySelectorAll('[data-align]');
const gap = document.querySelector('#gap');
const statusLine = document.querySelector('#status');
const initial = [18, 55, 30];
const positions = {Top: 7, Middle: 34, Bottom: 61};
let alignment = '';
function render() {
  const spacing = Number(gap.value);
  document.querySelector('#value').textContent = spacing;
  pieces.forEach((piece, i) => {
    piece.style.left = (39 + (i - 1) * (23 + spacing / 2)) + '%';
    piece.style.top = (positions[alignment] ?? initial[i]) + '%';
  });
  buttons.forEach(button => button.setAttribute('aria-pressed', String(button.dataset.align === alignment)));
  statusLine.textContent = (alignment ? 'Aligned ' + alignment.toLowerCase() : '3 shapes selected') + ' · Spacing ' + spacing;
}
buttons.forEach(button => button.addEventListener('click', () => {
  alignment = button.dataset.align;
  render();
}));
gap.addEventListener('input', render);
document.querySelector('#reset').addEventListener('click', () => {
  alignment = '';
  gap.value = 12;
  render();
});
const security = document.querySelector('#security');
function showWarning() {
  if (location.hash === '#security') security.open = true;
}
window.addEventListener('hashchange', showWarning);
document.querySelector('.note a').addEventListener('click', () => { security.open = true; });
showWarning();
render();
