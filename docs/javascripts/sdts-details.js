// A link to a closed term (#big-band) opens it. Without this the browser only scrolls to its name.
// The genres once stood on one page: an old link to one of them goes on to the page that has it now.
(function () {
  function openTarget() {
    var id = decodeURIComponent(location.hash.slice(1));
    var target = document.getElementById(id);
    var moved = id && !target && document.querySelector('.sdts-index a[href$="#' + CSS.escape(id) + '"]');
    if (moved) location.replace(moved.href);
    var details = target && target.closest('details');
    if (!details) return;
    details.open = true;
    details.scrollIntoView();
  }
  window.addEventListener('hashchange', openTarget);
  document.addEventListener('DOMContentLoaded', openTarget);
})();
