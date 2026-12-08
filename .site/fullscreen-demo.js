const fullscreenDemo = document.querySelector('[data-fullscreen-demo]');
const fullscreenStage = fullscreenDemo.querySelector('[data-fullscreen-stage]');
const fullscreenWindow = fullscreenDemo.querySelector('[data-fullscreen-window]');
const fullscreenTrigger = fullscreenDemo.querySelector('[data-fullscreen-trigger]');
const fullscreenStatus = fullscreenDemo.querySelector('[data-fullscreen-status]');
const fullscreenMotion = matchMedia('(prefers-reduced-motion: reduce)');
const fullscreenInterval = 3000;
const fullscreenSwitchDelay = 755;
let fullscreenTimers = [];
let fullscreenRotation;
let fullscreenVisible = !('IntersectionObserver' in window);

function clearFullscreenSimulation() {
  fullscreenTimers.forEach(timer => window.clearTimeout(timer));
  fullscreenTimers = [];
  if (!fullscreenStage.hasAttribute('data-phase')) return;
  delete fullscreenStage.dataset.phase;
  const caption = fullscreenStage.hasAttribute('data-expanded') ? 'Tela cheia' : 'Miniatura';
  if (fullscreenStatus.textContent !== caption) fullscreenStatus.textContent = caption;
}

function showFullscreen(expanded) {
  fullscreenStage.toggleAttribute('data-expanded', expanded);
  fullscreenStatus.textContent = expanded ? 'Tela cheia' : 'Miniatura';
  scheduleFullscreen();
}

function canRotateFullscreen() {
  return fullscreenVisible && !fullscreenStage.contains(document.activeElement) && !fullscreenMotion.matches && !document.hidden;
}

function scheduleFullscreen() {
  window.clearTimeout(fullscreenRotation);
  if (!canRotateFullscreen()) return;
  fullscreenRotation = window.setTimeout(() => {
    if (canRotateFullscreen()) simulateDoubleClick(true);
  }, fullscreenInterval - fullscreenSwitchDelay);
}

function refreshFullscreen() {
  if (!canRotateFullscreen()) clearFullscreenSimulation();
  scheduleFullscreen();
}

function simulateDoubleClick(automatic = false) {
  window.clearTimeout(fullscreenRotation);
  clearFullscreenSimulation();
  const expanded = !fullscreenStage.hasAttribute('data-expanded');
  fullscreenStatus.setAttribute('aria-live', automatic ? 'off' : 'polite');
  if (fullscreenMotion.matches) {
    showFullscreen(expanded);
    return;
  }

  fullscreenStage.dataset.phase = 'approach';
  fullscreenTimers = [
    window.setTimeout(() => {
      fullscreenStage.dataset.phase = 'first';
      fullscreenStatus.textContent = 'Primeiro clique';
    }, 410),
    window.setTimeout(() => {
      fullscreenStage.dataset.phase = 'second';
      fullscreenStatus.textContent = 'Segundo clique';
    }, 595),
    window.setTimeout(() => showFullscreen(expanded), fullscreenSwitchDelay),
    window.setTimeout(clearFullscreenSimulation, 1050)
  ];
}

fullscreenTrigger.addEventListener('click', () => simulateDoubleClick());
fullscreenWindow.addEventListener('dblclick', () => {
  clearFullscreenSimulation();
  fullscreenStatus.setAttribute('aria-live', 'polite');
  fullscreenStage.focus({ preventScroll: true });
  showFullscreen(!fullscreenStage.hasAttribute('data-expanded'));
});
fullscreenStage.addEventListener('focusin', refreshFullscreen);
fullscreenStage.addEventListener('focusout', () => queueMicrotask(refreshFullscreen));
fullscreenStage.addEventListener('keydown', event => {
  if (event.key !== 'Escape') return;
  clearFullscreenSimulation();
  fullscreenStatus.setAttribute('aria-live', 'polite');
  showFullscreen(false);
});
document.addEventListener('visibilitychange', refreshFullscreen);
fullscreenMotion.addEventListener('change', refreshFullscreen);

if ('IntersectionObserver' in window) {
  const fullscreenObserver = new IntersectionObserver(([entry]) => {
    fullscreenVisible = entry.intersectionRatio >= .45;
    refreshFullscreen();
  }, { threshold: .45 });
  fullscreenObserver.observe(fullscreenStage);
}

fullscreenTrigger.hidden = false;
scheduleFullscreen();
