// A link to a closed term (#big-band) opens it. Without this the browser only scrolls to its name.
(function () {
  function openTarget() {
    var target = document.getElementById(decodeURIComponent(location.hash.slice(1)));
    var details = target && target.closest('details');
    if (!details) return;
    details.open = true;
    details.scrollIntoView();
  }
  window.addEventListener('hashchange', openTarget);
  document.addEventListener('DOMContentLoaded', openTarget);
})();
