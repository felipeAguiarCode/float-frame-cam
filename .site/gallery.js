const gallery = document.getElementById('em-uso');
const toolbar = document.querySelector('[data-gallery-toolbar]');
const tabList = document.querySelector('[data-gallery-tabs]');
const stage = document.querySelector('[data-gallery-stage]');
const tabs = Array.from(tabList.querySelectorAll('[role="tab"]'));
const panels = tabs.map(tab => document.getElementById(tab.getAttribute('aria-controls')));
const galleryMotion = matchMedia('(prefers-reduced-motion: reduce)');
const galleryInterval = 3000;
let currentIndex = 0;
let swipeStart;
let hoveredTab;
let rotationTimer;
let galleryVisible = !('IntersectionObserver' in window);
let galleryHovered = false;
let galleryFocused = false;

function positionHighlight() {
  const tab = hoveredTab ?? tabs[currentIndex];
  tabList.style.setProperty('--tab-offset', tab.offsetLeft + 'px');
  tabList.style.setProperty('--tab-top', tab.offsetTop + 'px');
  tabList.style.setProperty('--tab-width', tab.offsetWidth + 'px');
  tabList.style.setProperty('--tab-height', tab.offsetHeight + 'px');
  tabs.forEach(item => item.toggleAttribute('data-highlighted', item === tab));
}

function selectTab(index) {
  currentIndex = (index + tabs.length) % tabs.length;
  tabs.forEach((tab, position) => {
    const selected = position === currentIndex;
    tab.setAttribute('aria-selected', String(selected));
    tab.tabIndex = selected ? 0 : -1;
    panels[position].toggleAttribute('data-active', selected);
    panels[position].inert = !selected;
    panels[position].setAttribute('aria-hidden', String(!selected));
  });
  positionHighlight();
  scheduleRotation();
}

function scheduleRotation() {
  window.clearTimeout(rotationTimer);
  if (!galleryVisible || galleryMotion.matches || document.hidden || galleryHovered || galleryFocused || swipeStart) return;
  rotationTimer = window.setTimeout(() => selectTab(currentIndex + 1), galleryInterval);
}

panels.forEach((panel, index) => {
  panel.setAttribute('role', 'tabpanel');
  panel.setAttribute('aria-labelledby', tabs[index].id);
  panel.tabIndex = 0;
  tabs[index].addEventListener('click', () => selectTab(index));
});

tabList.addEventListener('pointerover', event => {
  const tab = event.target.closest('[role="tab"]');
  if (!tab || event.pointerType !== 'mouse') return;
  hoveredTab = tab;
  positionHighlight();
});
tabList.addEventListener('pointerleave', () => {
  hoveredTab = undefined;
  positionHighlight();
});
tabList.addEventListener('keydown', event => {
  const current = tabs.indexOf(event.target);
  const positions = {
    ArrowLeft: (current - 1 + tabs.length) % tabs.length,
    ArrowRight: (current + 1) % tabs.length,
    Home: 0,
    End: tabs.length - 1,
  };

  const next = positions[event.key];
  if (current === -1 || typeof next !== 'number') return;

  event.preventDefault();
  selectTab(next);
  tabs[next].focus();
});

gallery.addEventListener('pointerenter', event => {
  if (event.pointerType !== 'mouse') return;
  galleryHovered = true;
  scheduleRotation();
});
gallery.addEventListener('pointerleave', event => {
  if (event.pointerType !== 'mouse') return;
  galleryHovered = false;
  scheduleRotation();
});
gallery.addEventListener('focusin', () => {
  galleryFocused = true;
  scheduleRotation();
});
gallery.addEventListener('focusout', event => {
  if (gallery.contains(event.relatedTarget)) return;
  galleryFocused = false;
  scheduleRotation();
});

gallery.addEventListener('pointerdown', event => {
  if (event.pointerType !== 'touch' || !event.isPrimary || !event.target.closest('.scene')) return;
  swipeStart = { id: event.pointerId, x: event.clientX, y: event.clientY };
  scheduleRotation();
});

gallery.addEventListener('pointerup', event => {
  if (swipeStart?.id !== event.pointerId) return;
  const distanceX = event.clientX - swipeStart.x;
  const distanceY = event.clientY - swipeStart.y;
  swipeStart = undefined;
  if (Math.abs(distanceX) < 45 || Math.abs(distanceX) <= Math.abs(distanceY)) {
    scheduleRotation();
    return;
  }
  selectTab(currentIndex + (distanceX < 0 ? 1 : -1));
});

gallery.addEventListener('pointercancel', () => {
  swipeStart = undefined;
  scheduleRotation();
});
document.addEventListener('visibilitychange', scheduleRotation);
galleryMotion.addEventListener('change', scheduleRotation);

toolbar.hidden = false;
selectTab(0);
stage.dataset.enhanced = '';
tabList.dataset.highlightReady = '';
new ResizeObserver(positionHighlight).observe(tabList);

if ('IntersectionObserver' in window) {
  const galleryObserver = new IntersectionObserver(([entry]) => {
    galleryVisible = entry.intersectionRatio >= .25;
    scheduleRotation();
  }, { threshold: .25 });
  galleryObserver.observe(stage);
}
