// The map of a recording under the description of its song form: one row per chorus, one cell per section, and a
// marker that follows the video. With ?mark in the address the reader takes the starts of the choruses by ear.
(function () {
  var marking = new URLSearchParams(window.location.search).has('mark');
  var apiLoading = null;

  function api() {
    apiLoading = apiLoading || new Promise(function (resolve, reject) {
      var script = document.createElement('script');
      window.onYouTubeIframeAPIReady = function () { resolve(window.YT); };
      script.src = 'https://www.youtube.com/iframe_api';
      script.onerror = function () { apiLoading = null; script.remove(); reject(new Error('YouTube did not load')); };
      document.head.appendChild(script);
    });
    return apiLoading;
  }

  function element(tag, name, text) {
    var made = document.createElement(tag);
    if (name) made.className = name;
    if (text) made.textContent = text;
    return made;
  }

  function button(name, text, act) {
    var made = element('button', name, text);
    made.type = 'button';
    made.addEventListener('click', act);
    return made;
  }

  function clock(seconds) {
    var whole = Math.floor(seconds);
    return Math.floor(whole / 60) + ':' + ('0' + (whole % 60)).slice(-2);
  }

  // The parts of the recording in order. A chorus is divided into its sections by their bars.
  function parts(map, marks, end) {
    var out = [];
    var chorus = 0;
    if (marks.length && marks[0].at > 0.5) out.push({ name: 'Intro', from: 0, to: marks[0].at, cells: [] });
    marks.forEach(function (mark, i) {
      var to = i + 1 < marks.length ? marks[i + 1].at : end || mark.at;
      var part = { name: mark.part || 'Chorus ' + (++chorus), from: mark.at, to: to, cells: [] };
      var sections = mark.part ? [] : map.sections;
      var bars = sections.reduce(function (sum, s) { return sum + s[1]; }, 0);
      var done = 0;
      sections.forEach(function (s) {
        var from = mark.at + (to - mark.at) * done / bars;
        done += s[1];
        part.cells.push({ letter: s[0], bars: s[1], from: from, to: mark.at + (to - mark.at) * done / bars });
      });
      out.push(part);
    });
    return out;
  }

  function SongMap(root) {
    var map = JSON.parse(root.getAttribute('data-map'));
    var key = 'sdts.map.' + map.form;
    var marks = marking ? stored() : map.marks;
    var cells = [];
    var player = null;
    var timer = 0;

    function stored() {
      try {
        return JSON.parse(window.localStorage.getItem(key)) || map.marks.slice();
      } catch (e) {
        return map.marks.slice();
      }
    }

    function store() {
      try {
        window.localStorage.setItem(key, JSON.stringify(marks));
      } catch (e) {
        // Private browsing: the marks last as long as the page.
      }
    }

    var head = element('p', 'sdts-map__head');
    head.appendChild(element('strong', '', 'Example: '));
    head.appendChild(document.createTextNode(map.label));
    var video = element('div', 'sdts-map__video');
    var show = button('md-button sdts-map__show', '▶ Show the video', load);
    var rows = element('ol', 'sdts-map__rows');
    var now = element('p', 'sdts-map__now');
    now.setAttribute('aria-live', 'polite');
    var tools = marking ? markTools() : null;
    [head, show, video, rows, now, tools && tools.root].forEach(function (child) {
      if (child) root.appendChild(child);
    });
    root.hidden = !marking && !marks.length;
    draw();

    function load() {
      show.disabled = true;
      api().then(function (YT) {
        var target = element('div');
        video.appendChild(target);
        show.hidden = true;
        player = new YT.Player(target, {
          host: 'https://www.youtube-nocookie.com',
          videoId: map.youtube,
          playerVars: { rel: 0, playsinline: 1 },
          events: {
            onReady: function () {
              draw();
              timer = window.setInterval(follow, 200);
            }
          }
        });
      }, function () {
        show.disabled = false;
        now.textContent = 'The video did not load. Try again.';
      });
    }

    function time() { return player && player.getCurrentTime ? player.getCurrentTime() : 0; }

    function end() { return map.end || (player && player.getDuration ? player.getDuration() : 0); }

    function seek(seconds) {
      if (!player || !player.seekTo) return;
      player.seekTo(seconds, true);
      player.playVideo();
    }

    function cell(box, from, to, text) {
      var made = button('sdts-map__cell', text, function () { seek(from); });
      made.title = clock(from);
      box.appendChild(made);
      cells.push({ node: made, from: from, to: to });
      return made;
    }

    function draw() {
      rows.textContent = '';
      cells = [];
      var all = parts(map, marks, end());
      var longest = all.reduce(function (most, part) { return Math.max(most, part.to - part.from); }, 0);
      all.forEach(function (part) {
        var row = element('li', 'sdts-map__row');
        row.appendChild(element('span', 'sdts-map__name', part.name));
        var box = element('span', 'sdts-map__cells');
        part.cells.forEach(function (c) {
          var made = cell(box, c.from, c.to, c.letter);
          made.style.flexGrow = c.bars;
          made.setAttribute('data-letter', c.letter);
        });
        if (!part.cells.length) {
          var whole = cell(box, part.from, part.to, clock(part.from));
          whole.style.flexGrow = 1;
          whole.classList.add('sdts-map__cell--time');
        }
        row.appendChild(box);
        // The rest of the row stays empty, so the length of the cells follows the time.
        var share = longest ? (part.to - part.from) / longest : 1;
        var rest = element('span');
        box.style.flexGrow = share;
        rest.style.flexGrow = 1 - share;
        row.appendChild(rest);
        rows.appendChild(row);
      });
      follow();
    }

    function follow() {
      var at = time();
      cells.forEach(function (c) {
        var on = at >= c.from && at < c.to;
        c.node.classList.toggle('sdts-map__cell--on', on);
        c.node.style.setProperty('--sdts-done', on ? ((at - c.from) / (c.to - c.from) * 100) + '%' : '0%');
      });
    }

    function add(part) {
      if (!player) return;
      var mark = { at: Math.round(time() * 10) / 10 };
      if (part) mark.part = part;
      marks = marks.filter(function (m) { return Math.abs(m.at - mark.at) >= 1; }).concat(mark);
      marks.sort(function (a, b) { return a.at - b.at; });
      changed();
    }

    function undo() {
      marks.pop();
      changed();
    }

    function changed() {
      store();
      draw();
      tools.out.value = 'form: ' + map.form + '\n  marks: ' + JSON.stringify(marks);
    }

    function toggle() {
      if (!player || !player.getPlayerState) return load();
      if (player.getPlayerState() === 1) player.pauseVideo();
      else player.playVideo();
    }

    function markTools() {
      var box = element('div', 'sdts-map__tools');
      var out = element('textarea', 'sdts-map__out');
      out.readOnly = true;
      out.rows = 4;
      out.value = 'form: ' + map.form + '\n  marks: ' + JSON.stringify(marks);
      box.appendChild(element('p', '', 'Play, then press Space where a chorus starts and X where something else ' +
        'starts (verse, break, ending). Backspace removes the last mark. Do not click into the video: it takes the keys.'));
      box.appendChild(button('md-button', 'Play / pause (P)', toggle));
      box.appendChild(button('md-button', 'Chorus starts (Space)', function () { add(''); }));
      box.appendChild(button('md-button', 'Something else (X)', function () { add('Other'); }));
      box.appendChild(button('md-button', 'Remove last (Backspace)', undo));
      box.appendChild(out);
      return { root: box, out: out, add: add, undo: undo, toggle: toggle };
    }

    // The keys go to the map whose entry is open and whose video is on the page.
    this.key = function (name) {
      if (!tools || !player || !root.offsetParent) return false;
      if (name === ' ') add('');
      else if (name === 'x') add('Other');
      else if (name === 'Backspace') undo();
      else if (name === 'p') toggle();
      else return false;
      return true;
    };
    this.stop = function () { window.clearInterval(timer); };
  }

  var maps = [].map.call(document.querySelectorAll('.sdts-map'), function (root) { return new SongMap(root); });

  if (marking && maps.length) {
    var taken = '';
    document.addEventListener('keydown', function (event) {
      if (event.ctrlKey || event.metaKey || event.altKey || /^(INPUT|SELECT)$/.test(event.target.tagName)) return;
      var name = event.key.length === 1 ? event.key.toLowerCase() : event.key;
      var used = !event.repeat && maps.some(function (m) { return m.key(name); });
      if (!used) return;
      taken = event.key;
      event.preventDefault();
      event.stopPropagation();
    }, true);
    // A focused button clicks on the release of Space.
    document.addEventListener('keyup', function (event) {
      if (event.key !== taken) return;
      taken = '';
      event.preventDefault();
    }, true);
  }
})();
