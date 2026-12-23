// What the site counts beside the pages, and the button on the page "What we count" that turns counting off.
// Umami does not count a browser that has the key umami.disabled.
(function () {
  const KEY = 'umami.disabled';
  const VIDEO = 'iframe[src^="https://www.youtube-nocookie.com/embed/"]';

  // Umami is absent when an ad blocker stopped it.
  window.sdtsCount = function (event, data) {
    if (window.umami) window.umami.track(event, data);
  };

  // A click inside the frame of YouTube stays there. The page only sees that the frame took the focus, so a video counts once.
  const counted = new WeakSet();
  let watch = 0;
  function countVideo() {
    const frame = document.activeElement;
    if (!frame || !frame.matches(VIDEO) || counted.has(frame)) return;
    counted.add(frame);
    window.sdtsCount('youtube: video', { video: frame.title });
  }
  window.addEventListener('blur', function () {
    setTimeout(countVideo);
    // Going from one video straight to another sends no second blur.
    if (!watch && document.querySelector(VIDEO)) watch = setInterval(countVideo, 500);
  });
  window.addEventListener('focus', function () {
    clearInterval(watch);
    watch = 0;
  });

  document.addEventListener('click', function (event) {
    const link = event.target.closest('a[href^="https://www.youtube.com/"]');
    if (!link) return;
    // Every link has the same text; the name of the song stands before it on the same line.
    let song = '';
    for (let node = link.previousSibling; node && node.nodeName !== 'BR'; node = node.previousSibling) song = node.textContent + song;
    window.sdtsCount('youtube: link', { video: song.trim() || link.href });
  }, true);

  document.addEventListener('DOMContentLoaded', function () {
    const button = document.getElementById('sdts-visits-switch');
    const state = document.getElementById('sdts-visits-state');
    if (!button || !state) return;

    function show() {
      const isOff = localStorage.getItem(KEY) !== null;
      button.textContent = isOff ? 'Count me again' : 'Do not count me';
      state.textContent = isOff ? 'We do not count this browser.' : '';
    }

    // A browser can refuse to read or to write what a page keeps.
    function attempt(action) {
      try {
        action();
        show();
        return true;
      } catch (error) {
        state.textContent = 'This browser does not let the page keep your choice.';
        console.error(error);
        return false;
      }
    }

    button.hidden = !attempt(function () {});
    button.onclick = function () {
      attempt(function () {
        if (localStorage.getItem(KEY) === null) localStorage.setItem(KEY, '1'); else localStorage.removeItem(KEY);
      });
    };
  });
})();
