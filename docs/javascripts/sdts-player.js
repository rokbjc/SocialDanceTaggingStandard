// Every YouTube link plays in one shared window. YouTube's Cross-Origin-Opener-Policy makes the browser forget the
// name of a window that shows youtube.com, so the window shows our own page with the video embedded in it.
(function () {
  var playerPage = new URL('../player.html', document.currentScript.src);

  document.addEventListener('click', function (event) {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    var link = event.target.closest('a[href^="https://www.youtube.com/watch?"]');
    var video = link && new URL(link.href).searchParams.get('v');
    if (!video) return;
    var page = new URL(playerPage);
    page.searchParams.set('v', video);
    var player = window.open(page, 'sdts-youtube', 'width=960,height=600');
    if (!player) return;   // A blocked popup: the link opens YouTube as usual.
    event.preventDefault();
    player.focus();
  });
})();
