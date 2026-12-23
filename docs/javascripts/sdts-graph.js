// Draws the tags that are connected with the tag of a page: <div class="sdts-graph" data-tag="dances:lindy-hop"></div>.
// The connections come from sdts-relations.json, which scripts/_relations.py writes.
(function () {
  const SCRIPT = document.currentScript.src;
  const SITE = new URL('..', SCRIPT);
  const SVG = 'http://www.w3.org/2000/svg';
  const GROUPS = {
    dances: 'Dances', genre: 'Music', rhythmic_feel: 'Rhythm', song_form: 'Form', instrumentation: 'Line-up', instrument: 'Instruments',
  };
  const STRENGTH = {
    'core rhythm': 5, origin: 4, group: 4, 'typical music': 3, 'typical rhythm': 3, 'typical form': 3, 'typical line-up': 3, 'not the same': 2, tempo: 1,
  };
  const HELP = 'Point at a tag to see how it is connected. Select it to move there. An arrow goes from a source to what came of it.';
  const UNLIKE_HELP = ' The sign ≠ marks a similar rhythm that is not the same.';
  const still = matchMedia('(prefers-reduced-motion: reduce)').matches;

  function report(event, from, to) {
    if (window.sdtsCount) window.sdtsCount(event, { from: from.id, to: to.id });
  }

  let request = null;
  function relations() {
    request = request || fetch(new URL('sdts-relations.json', SCRIPT), { signal: AbortSignal.timeout(20000) }).then(function (answer) {
      if (!answer.ok) throw new Error('sdts-relations.json: ' + answer.status);
      return answer.json();
    }).then(function (data) {
      const tags = data.tags.map(function (row) {
        return { id: row[0], dimension: row[0].split(':')[0], name: row[1], facts: row[2], url: new URL(row[3], SITE).href, near: new Map() };
      });
      data.links.forEach(function (row) {
        const why = row[2].map(function (w) { return { kind: w[0], text: w[1], from: tags[w[2]] || null }; });
        tags[row[0]].near.set(tags[row[1]], why);
        tags[row[1]].near.set(tags[row[0]], why);
      });
      return new Map(tags.map(function (tag) { return [tag.id, tag]; }));
    });
    return request;
  }

  function element(parent, name, className, text) {
    const made = document.createElement(name);
    made.className = className;
    if (text) made.textContent = text;
    parent.append(made);
    return made;
  }

  function isUnlike(why) {
    return why.every(function (w) { return w.kind === 'not the same'; });
  }

  function neighbours(tag) {
    const strength = function (why) { return Math.max.apply(null, why.map(function (w) { return STRENGTH[w.kind] || 0; })); };
    const shared = function (other) { return Array.from(other.near.keys()).filter(function (t) { return tag.near.has(t); }).length; };
    return Array.from(tag.near, function (pair) { return { tag: pair[0], why: pair[1], strength: strength(pair[1]), shared: shared(pair[0]) }; })
      .sort(function (a, b) { return b.strength - a.strength || b.shared - a.shared || a.tag.name.localeCompare(b.tag.name); });
  }

  // Dances stand on the left, music on the right and the rest below. A lone group takes both sides.
  function arrange(tag) {
    const all = neighbours(tag);
    const of = function (dimension) { return all.filter(function (n) { return n.tag.dimension === dimension; }); };
    const rest = Object.keys(GROUPS).slice(2).map(of).filter(function (list) { return list.length; });
    let left = of('dances'), right = of('genre'), below = [];
    const total = new Map(Object.keys(GROUPS).map(function (d) { return [d, of(d).length]; }));
    if (!left.length && !right.length) {
      left = rest.shift() || [];
    }
    for (let row = 0; rest.some(function (list) { return row < list.length; }); row++) {
      rest.forEach(function (list) { if (row < list.length) below.push(list[row]); });
    }
    below = below.slice(0, 5).sort(function (a, b) { return Object.keys(GROUPS).indexOf(a.tag.dimension) - Object.keys(GROUPS).indexOf(b.tag.dimension); });
    if (!left.length || !right.length) {
      const lone = (left.length ? left : right).slice(0, 12);
      const isSplit = lone.length > 1;
      const first = lone.filter(function (_, i) { return !isSplit || i % 2 === 0; });
      const second = isSplit ? lone.filter(function (_, i) { return i % 2 === 1; }) : [];
      if (left.length) { left = first; right = second; } else { right = first; left = second; }
    }
    return { left: left.slice(0, 6), right: right.slice(0, 6), below: below, total: total };
  }

  function build(root, own) {
    const box = element(root, 'div', 'sdts-graph__box');
    const hint = element(root, 'div', 'sdts-graph__hint');
    hint.setAttribute('aria-live', 'polite');
    let items = [], lines = [], labels = [], relation = null, shown = null, frame = 0, isVisible = false;

    function addItem(tag, why, side, index, count, old) {
      const isLink = !why && tag !== own;
      const el = element(box, isLink ? 'a' : 'button', 'sdts-graph__tag sdts-graph--' + tag.dimension + (why ? '' : ' sdts-graph__centre'), tag.name);
      if (why && isUnlike(why)) {
        el.classList.add('sdts-graph__unlike');
        el.prepend('≠ ');
      }
      if (isLink) {
        el.href = tag.url;
        el.onclick = function () { report('graph: open page', own, tag); };
      } else {
        el.type = 'button';
      }
      el.title = tag.name;
      if (!why && tag.facts) element(el, 'small', '', tag.facts);
      if (isLink) element(el, 'small', 'sdts-graph__open', 'Open page →');
      const from = old.get(tag) || { x: box.clientWidth / 2, y: box.clientHeight / 2 };
      const item = { tag: tag, why: why, side: side, index: index, count: count, el: el, x: from.x, y: from.y, vx: 0, vy: 0, phase: index + count };
      items.push(item);
      if (why) listen(item);
      return item;
    }

    function listen(item) {
      const el = item.el;
      // A finger cannot point, so its first touch explains the tag and the second one moves there.
      let isFirstTouch = false;
      el.onpointerenter = function (e) { if (e.pointerType !== 'touch') focus(item); };
      el.onpointerleave = function (e) { if (e.pointerType !== 'touch') focus(null); };
      el.onfocus = function () { if (el.matches(':focus-visible')) focus(item); };
      el.onblur = function () { focus(null); };
      el.onclick = function () {
        const wasMoved = item.moved, onlyExplain = isFirstTouch;
        item.moved = isFirstTouch = false;
        if (wasMoved) return;
        if (onlyExplain) {
          focus(item);
          return;
        }
        report('graph: move', items[0].tag, item.tag);
        show(item.tag);
      };
      el.onpointerdown = function (e) {
        const dx = item.x - e.clientX, dy = item.y - e.clientY, startX = e.clientX, startY = e.clientY;
        isFirstTouch = e.pointerType === 'touch' && shown !== item;
        item.moved = false;
        el.setPointerCapture(e.pointerId);
        el.onpointermove = function (m) {
          if (!item.moved && Math.hypot(m.clientX - startX, m.clientY - startY) < 5) return;
          item.moved = item.held = true;
          item.x = m.clientX + dx;
          item.y = m.clientY + dy;
          if (still) draw(0);
        };
        el.onpointerup = el.onpointercancel = function () {
          el.onpointermove = el.onpointerup = el.onpointercancel = null;
          item.held = false;
          if (still) settle();
        };
      };
    }

    function addLine(svg, a, b, why, isSide) {
      const path = svg.appendChild(document.createElementNS(SVG, 'path'));
      const origin = why.find(function (w) { return w.from; });
      path.setAttribute('class', 'sdts-graph--' + b.tag.dimension + (isSide ? ' sdts-graph__side' : '') + (isUnlike(why) ? ' sdts-graph__unlike' : ''));
      // The arrow points at the end of the line, so a line starts at the source.
      const isTurned = origin && origin.from === b.tag;
      lines.push({ a: isTurned ? b : a, b: isTurned ? a : b, path: path, isSide: isSide, hasArrow: Boolean(origin) });
    }

    function show(tag) {
      const old = new Map(items.map(function (i) { return [i.tag, i]; }));
      const hadFocus = box.contains(document.activeElement);
      const plan = arrange(tag);
      box.replaceChildren();
      items = []; lines = []; labels = []; shown = null;
      const svg = box.appendChild(document.createElementNS(SVG, 'svg'));
      const centre = addItem(tag, null, null, 0, 1, old);
      const named = new Set();
      ['left', 'right', 'below'].forEach(function (side) {
        plan[side].forEach(function (n, i) {
          const item = addItem(n.tag, n.why, side, i, plan[side].length, old);
          addLine(svg, centre, item, n.why, false);
          const dimension = n.tag.dimension;
          if (named.has(dimension)) return;
          named.add(dimension);
          const drawn = plan.left.concat(plan.right, plan.below).filter(function (m) { return m.tag.dimension === dimension; }).length;
          const of = plan.total.get(dimension) > drawn ? ' (' + drawn + ' of ' + plan.total.get(dimension) + ')' : '';
          labels.push({ item: item, el: element(box, 'div', 'sdts-graph__label sdts-graph--' + dimension, GROUPS[dimension] + of) });
        });
      });
      items.slice(1).forEach(function (a, i) {
        items.slice(i + 2).forEach(function (b) {
          if (a.tag.near.has(b.tag)) addLine(svg, a, b, a.tag.near.get(b.tag), true);
        });
      });
      relation = element(box, 'div', 'sdts-graph__relation');
      place();
      focus(null);
      if (hadFocus) centre.el.focus({ preventScroll: true });
      if (still) settle();
    }

    function place() {
      const w = box.clientWidth, h = box.clientHeight, isNarrow = w < 600;
      const perRow = isNarrow ? 2 : 5;
      const belowCount = items.filter(function (i) { return i.side === 'below'; }).length;
      const rows = Math.ceil(belowCount / perRow);
      const low = h - 20 - Math.max(rows - 1, 0) * 44;
      const middle = rows ? (isNarrow ? 200 : 92) : h / 2 - (isNarrow ? 0 : 8);
      items.forEach(function (i) {
        i.w = i.el.offsetWidth;
        i.h = i.el.offsetHeight;
        const sign = i.side === 'left' ? -1 : 1;
        const edge = w / 2 - 12 - i.w / 2;
        if (!i.side) {
          i.tx = w / 2;
          i.ty = middle;
        } else if (i.side === 'below') {
          const row = Math.floor(i.index / perRow), inRow = Math.min(perRow, i.count - row * perRow);
          i.tx = w / 2 + (i.index % perRow - (inRow - 1) / 2) * (isNarrow ? 130 : Math.min(160, w / 5 - 6));
          i.ty = low + row * 44;
        } else if (isNarrow) {
          // A phone has no room beside the centre, so the tags stand above and below it.
          const above = Math.ceil(i.count / 2), isAbove = i.index < above, gap = Math.max(54, items[0].h / 2 + 22);
          i.tx = w / 2 + sign * edge;
          i.ty = isAbove ? middle - gap - (above - 1 - i.index) * 40 : middle + gap + (i.index - above) * 40;
        } else {
          // The closest tags stand in the inner column; the outer one is half a row lower, so lines pass between the tags.
          const inner = i.count > 3 ? Math.ceil(i.count / 2) : i.count, isInner = i.index < inner;
          const row = isInner ? i.index : i.index - inner;
          i.tx = w / 2 + sign * (isInner ? Math.min(Math.max(w * 0.235, items[0].w / 2 + i.w / 2 + 28), edge) : edge);
          i.ty = middle + (row - (inner - 1) / 2) * 48 + (isInner ? 0 : 24);
        }
      });
      labels.forEach(function (l) {
        const isBelow = l.item.side === 'below';
        l.el.dataset.side = l.item.side;
        l.el.style.top = isBelow ? l.item.ty - 31 + 'px' : '6px';
        l.el.style.left = isBelow ? l.item.tx - l.el.offsetWidth / 2 + 'px' : '';
      });
    }

    // The point where the line from (x, y) to the middle of a tag meets its edge.
    function edgeOf(item, x, y, gap) {
      const dx = x - item.sx, dy = y - item.sy;
      const t = Math.min((item.w / 2 + gap) / (Math.abs(dx) || 1e-6), (item.h / 2 + gap) / (Math.abs(dy) || 1e-6), 1);
      return [item.sx + dx * t, item.sy + dy * t];
    }

    function draw(time) {
      items.forEach(function (i) {
        const sway = still || i.held ? 0 : 2;
        i.sx = i.x + Math.sin(time / 1500 + i.phase) * sway;
        i.sy = i.y + Math.cos(time / 1800 + i.phase) * sway;
        i.el.style.transform = 'translate(' + (i.sx - i.w / 2) + 'px,' + (i.sy - i.h / 2) + 'px)';
      });
      lines.forEach(function (l) {
        const mx = (l.a.sx + l.b.sx) / 2, my = (l.a.sy + l.b.sy) / 2 + (l.isSide ? 26 : 0);
        const end = edgeOf(l.b, mx, my, l.hasArrow ? (l.b.why ? 3 : 9) : 0);
        let d = 'M' + l.a.sx + ' ' + l.a.sy + 'Q' + mx + ' ' + my + ' ' + end[0] + ' ' + end[1];
        if (l.hasArrow) {
          const angle = Math.atan2(end[1] - my, end[0] - mx);
          [2.6, -2.6].forEach(function (turn) {
            d += 'M' + end[0] + ' ' + end[1] + 'L' + (end[0] + 9 * Math.cos(angle + turn)) + ' ' + (end[1] + 9 * Math.sin(angle + turn));
          });
        }
        l.path.setAttribute('d', d);
      });
      if (shown) {
        const half = relation.offsetWidth / 2, x = Math.min(Math.max(shown.sx, half + 4), box.clientWidth - half - 4);
        relation.style.transform = 'translate(' + (x - half) + 'px,' + (shown.sy - shown.h / 2 - 25) + 'px)';
      }
    }

    function settle() {
      items.forEach(function (i) { i.x = i.tx; i.y = i.ty; });
      draw(0);
    }

    function tick(time) {
      items.forEach(function (i) {
        if (i.held) return;
        i.vx = (i.vx + (i.tx - i.x) * 0.035) * 0.8;
        i.vy = (i.vy + (i.ty - i.y) * 0.035) * 0.8;
        i.x += i.vx;
        i.y += i.vy;
      });
      draw(time);
      frame = isVisible ? requestAnimationFrame(tick) : 0;
    }

    function focus(item) {
      shown = item;
      relation.style.visibility = item ? 'visible' : 'hidden';
      items.forEach(function (i) { i.el.classList.toggle('sdts-graph__dim', Boolean(item && i !== item && i.why && !item.tag.near.has(i.tag))); });
      lines.forEach(function (l) { l.path.classList.toggle('sdts-graph__on', Boolean(item && (l.a === item || l.b === item))); });
      hint.replaceChildren();
      if (!item) {
        explainCentre();
        return;
      }
      relation.textContent = item.why.map(function (w) { return w.kind; }).join(' + ');
      const head = element(hint, 'div', '');
      element(head, 'strong', '', item.tag.name);
      if (item.tag.facts) head.append(': ' + item.tag.facts);
      item.why.forEach(function (w) { element(hint, 'div', '', w.text); });
      if (still) draw(0);
    }

    function explainCentre() {
      const tag = items[0].tag;
      if (tag !== own) {
        const row = element(hint, 'div', '');
        const back = element(row, 'button', 'sdts-graph__back', 'Back to ' + own.name);
        back.type = 'button';
        back.onclick = function () { show(own); };
      }
      const hasUnlike = items.some(function (i) { return i.why && isUnlike(i.why); });
      element(hint, 'div', '', HELP + (hasUnlike ? UNLIKE_HELP : ''));
    }

    show(own);
    settle();
    new ResizeObserver(function () { place(); if (still) settle(); }).observe(box);
    new IntersectionObserver(function (entries) {
      isVisible = entries[entries.length - 1].isIntersecting;
      if (isVisible && !still && !frame) frame = requestAnimationFrame(tick);
    }).observe(box);
  }

  // A graph in a closed description is built when the reader opens it.
  document.addEventListener('DOMContentLoaded', function () {
    const waiting = new IntersectionObserver(function (entries) {
      entries.filter(function (e) { return e.isIntersecting; }).forEach(function (e) {
        waiting.unobserve(e.target);
        relations().then(function (tags) {
          const tag = tags.get(e.target.dataset.tag);
          if (!tag) throw new Error('no connections for ' + e.target.dataset.tag);
          build(e.target, tag);
        }).catch(function (error) {
          // The page itself names the same tags, so it stays complete without the graph.
          e.target.remove();
          console.error(error);
        });
      });
    }, { rootMargin: '200px' });
    document.querySelectorAll('.sdts-graph').forEach(function (root) {
      // On a phone the graph fills the screen and hides that the page goes on: the description comes first.
      const words = matchMedia('(max-width: 44rem)').matches && root.nextElementSibling;
      if (words && words.tagName === 'P') words.after(root);
      waiting.observe(root);
    });
  });
})();
