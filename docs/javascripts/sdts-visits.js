// The button on the page "What we count". Umami does not count a browser that has the key umami.disabled.
(function () {
  const KEY = 'umami.disabled';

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
