const revealTargets = document.querySelectorAll('[data-reveal]');
const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');

if ('IntersectionObserver' in window && !reducedMotion.matches) {
  const observer = new IntersectionObserver(entries => {
    entries.forEach(entry => {
      if (entry.intersectionRatio < .08) return;
      entry.target.dataset.reveal = 'visible';
      observer.unobserve(entry.target);
    });
  }, { rootMargin: '0px 0px -6% 0px', threshold: .08 });

  revealTargets.forEach(target => {
    if (target.getBoundingClientRect().top < window.innerHeight * .9) return;
    if (target.hasAttribute('data-reveal-group')) {
      Array.from(target.children).forEach((item, index) => {
        item.style.setProperty('--reveal-delay', Math.min(index * 78, 390) + 'ms');
      });
    }
    target.dataset.reveal = 'pending';
    observer.observe(target);
  });

  reducedMotion.addEventListener('change', event => {
    if (!event.matches) return;
    observer.disconnect();
    revealTargets.forEach(target => { target.dataset.reveal = 'visible'; });
  });
}
