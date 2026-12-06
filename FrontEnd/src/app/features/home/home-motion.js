export function startHomeMotion() {
  const stop = new AbortController();
  const film = document.querySelector('#film');
  const reduced = matchMedia('(prefers-reduced-motion: reduce)'),
    ease = 'cubic-bezier(.22,1,.36,1)';
  function group(name) {
    return document.querySelector('[data-purpose="' + name + '"]');
  }
  let animations = [],
    userPlayback = null;
  function playback() {
    const shouldPlay = userPlayback ?? !reduced.matches;
    if (document.hidden || !shouldPlay) {
      film.pause();
      return;
    }

    film.muted = true;
    film.play().catch(() => {});
  }
  film.addEventListener('loadeddata', playback, { signal: stop.signal });
  function enter() {
    animations.forEach((a) => a.cancel());
    animations = [];
    document.querySelectorAll('.skel').forEach((e) => e.remove());
    if (reduced.matches) return;

    function show(el, delay, duration, kind = 'rise', travel = 14) {
      if (!el) return;

      const from =
        kind === 'wipe'
          ? { clipPath: 'inset(0 100% 0 0 round 24px)' }
          : kind === 'tile'
            ? { clipPath: 'inset(16% 0 0 0 round 24px)', transform: 'translateY(10px)' }
            : { transform: 'translateY(' + travel + 'px)' };
      const to =
        kind === 'wipe' || kind === 'tile'
          ? { clipPath: 'inset(0 0 0 0 round 24px)', transform: 'none' }
          : { transform: 'none' };
      animations.push(
        el.animate(
          [
            { ...from, opacity: 0 },
            { ...to, opacity: 1 },
          ],
          { delay, duration, easing: ease, fill: 'backwards' },
        ),
      );
    }
    const header = [
      group('brand-logo'),
      ...group('nav-links').querySelectorAll('a'),
      ...group('nav-actions').children,
    ];
    header.forEach((e, i) => show(e, i * 44, 390, i > 4 ? 'wipe' : 'rise', 6));
    const frontPreview = group('front-preview-card'),
      quote = group('testimonial-card'),
      halo = group('halo-promo-card'),
      community = group('discord-community-invite'),
      spec = group('trigger-specs-card'),
      footer = group('hero-purchase-footer');
    for (const [card, start] of [
      [frontPreview, 160],
      [quote, 320],
      [halo, 920],
      [spec, 1420],
    ]) {
      if (!card) continue;

      card.style.position = 'relative';
      const skeleton = document.createElement('i');
      skeleton.className = 'skel pointer-events-none absolute inset-0 z-5 rounded-[inherit]';
      skeleton.ariaHidden = 'true';
      card.append(skeleton);
      const fade = skeleton.animate([{ opacity: 1 }, { opacity: 0 }], {
        delay: start,
        duration: 180,
        fill: 'both',
      });
      animations.push(fade);
      fade.onfinish = () => skeleton.remove();
      [...card.children]
        .filter((e) => e !== skeleton)
        .forEach((e, i) =>
          show(
            e,
            start + i * 70,
            card === spec ? 560 : 470,
            'rise',
            card === frontPreview ? 18 : 10,
          ),
        );
    }
    show(footer.querySelector('p'), 550, 250);
    footer.querySelectorAll('h1>span').forEach((e, i) => show(e, 620 + i * 70, 430, 'rise', 18));
    footer.querySelectorAll('button').forEach((e, i) => show(e, 830 + i * 95, 370, 'wipe'));
    [...community.children].forEach((e, i) =>
      show(e, 1130 + i * 85, 360, i === 2 ? 'wipe' : 'rise', 8),
    );
  }
  reduced.addEventListener(
    'change',
    () => {
      userPlayback = null;
      enter();
      playback();
    },
    { signal: stop.signal },
  );
  document.addEventListener('visibilitychange', playback, { signal: stop.signal });
  const promo = group('hero-purchase-footer').querySelectorAll('button')[1];
  promo.onclick = () => {
    userPlayback = true;
    playback();
    if (film.requestFullscreen) film.requestFullscreen().catch(() => {});
    else if (film.webkitEnterFullscreen) film.webkitEnterFullscreen();
  };
  document.addEventListener(
    'fullscreenchange',
    () => {
      film.controls = !!document.fullscreenElement;
      if (!film.controls) playback();
    },
    { signal: stop.signal },
  );
  playback();
  const entryFrame = requestAnimationFrame(enter);

  return () => {
    cancelAnimationFrame(entryFrame);
    stop.abort();
    animations.forEach((a) => a.cancel());
    film.pause();
  };
}
