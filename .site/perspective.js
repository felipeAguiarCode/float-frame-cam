const perspectiveStage = document.querySelector('[data-perspective-stage]');
const perspectiveMotion = matchMedia('(prefers-reduced-motion: reduce)');
let perspectiveVisible = !('IntersectionObserver' in window);

function updatePerspective() {
  perspectiveStage.toggleAttribute('data-playing', perspectiveVisible && !perspectiveMotion.matches && !document.hidden);
}

document.addEventListener('visibilitychange', updatePerspective);
perspectiveMotion.addEventListener('change', updatePerspective);

if ('IntersectionObserver' in window) {
  const perspectiveObserver = new IntersectionObserver(([entry]) => {
    perspectiveVisible = entry.intersectionRatio >= .2;
    updatePerspective();
  }, { threshold: .2 });
  perspectiveObserver.observe(perspectiveStage);
}

updatePerspective();
