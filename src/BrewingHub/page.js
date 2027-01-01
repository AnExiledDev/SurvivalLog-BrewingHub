// Brewing Hub's web half. Runs in Root.html, the document every game page iframe sits in. Turns the game's brewing
// barrel screen into one with every drink, every ingredient and every barrel on it, around the game's bag, barrel and
// timer. Talks to the plugin through Exiled's Toolkit's page API (etk.send("slmod|brewinghub|", "<verb>")) and is
// driven by window.__slbrewinghub.
(function () {
  if (window.__slbrewinghub) return;

  var PREFIX = 'slmod|brewinghub|';
  // The name this mod's UI size setting has in Exiled's Toolkit.
  var UI_SIZE_NAME = 'BrewingHub';
  // The game's brewing barrel screen, by its iframe's address.
  var BREW_PAGE = /BrewPanel\.html/;
  var STYLE_ID = 'bh-style';
  // Marks everything drawn on the brewing screen, so it can all be taken off again.
  var OURS = 'bh-ours';
  var SCREEN_ON = 'bh-on';
  var BAG_BOX = 'bh-bagbox';
  var VAT_BOX = 'bh-vatbox';
  var COLUMN_ON = 'bh-column';
  var BUSY_TIMEOUT_MS = 5000;
  // Ingredient rows drawn at first, and added each time the end of the list comes near.
  var BATCH = 40;
  var STRONG = 2;
  var TIER_CLASS = ['poor', 'avg', 'strong'];
  // Barrel states as the game numbers them.
  var IDLE = 0;
  var BREWING = 1;
  var DONE = 2;

  var cat = { ings: {}, ingList: [], drinks: [], recipeDrinks: [], items: {} };
  var st = { show: false };
  // goal is the drink picked at the top: 0 to 2 for the strength drinks, a recipe drink's item id otherwise.
  var ui = { tab: 'drink', goal: null, search: '', rawOnly: true, haveOnly: false, sort: 'quality', pick: 0, limit: BATCH };
  var isBusy = false;
  var busyTimer = 0;
  // The Toolkit's page API (window.ExiledToolkit). The game can run its script after this one, so this stays null
  // until it has; the brewing screen check and the messages to the plugin start then.
  var etk = null;
  // The Toolkit's check of the game's brewing screen, which hands each one shown to patchPage.
  var brewWatch = null;
  // Bumped whenever what the screen shows may have changed: the plugin's data (dataVersion), or something the player
  // chose (uiVersion). An unchanged pair means the drawing would come out the same, so it is not done.
  var dataVersion = 0;
  var uiVersion = 0;
  var lastWords = null;
  // The brewing screen with everything drawn on it, or null while none shows.
  var page = null;
  // The best foods for each strength, worked out again only when the foods or the quality lines change.
  var best = { key: '', lists: [] };

  // The plugin hands the words over before its first call, so a missing one only shows its key. A line with a
  // count has a form for one, and the Toolkit's ExiledText picks the form that fits the count in its first slot.
  function say(key) {
    var words = window.__slbrewinghubWords || {};
    var args = Array.prototype.slice.call(arguments, 1);

    if (words[key + '.one'] !== undefined && window.ExiledText) {
      return window.ExiledText.countNamed.apply(null, [words, key, Number(args[0])].concat(args.slice(1)));
    }

    var text = words[key] || key;

    for (var i = 1; i < arguments.length; i++) text = text.split('{' + (i - 1) + '}').join(String(arguments[i]));

    return text;
  }

  // Through the Toolkit's bridge. Nothing goes before its page API is there; the page says it is ready once it is.
  function send(message) {
    if (etk) etk.send(PREFIX, message);
  }

  // One press at a time: a double click would otherwise move food twice. Every press is answered by a status line,
  // which frees the buttons; the timer frees them anyway if that answer never comes.
  function sendAction(message) {
    if (isBusy) return;

    isBusy = true;
    clearTimeout(busyTimer);
    busyTimer = setTimeout(clearBusy, BUSY_TIMEOUT_MS);
    send(message);
  }

  function clearBusy() {
    isBusy = false;
    clearTimeout(busyTimer);
  }

  // ---------- text helpers ----------

  function fmt(n) { return (Math.round(n * 100) / 100).toFixed(2); }

  function num(n) { return String(Math.round(n * 10) / 10); }

  // Hours as "2d 5h" or "17h".
  function hoursText(h) {
    h = Math.max(0, Math.ceil(h));

    var d = Math.floor(h / 24);
    var rest = h % 24;

    return d ? say('daysHours', d, rest) : say('hoursShort', rest);
  }

  function tierName(tier) { return say('tier' + tier); }

  function rules() { return st.rules || { low: 0, high: 0.5, per: 25, max: 9, min: 25, speed: 0, top: 2 }; }

  // The best drink by quality here: a stand from Brewing Expanded may stop at Common.
  function top() { var t = rules().top; return t == null ? STRONG : t; }

  function tierOf(quality) {
    var r = rules();

    if (quality < r.low) return 0;

    return quality < r.high ? 1 : top();
  }

  // How many of a food fill one bottle.
  function perBottle(sat, per) { return sat > 0 ? Math.max(1, Math.ceil((per || rules().per) / sat - 1e-9)) : 0; }

  // Icon paths are relative to Root.html's folder (WebUI), and an image made by a game page would look for them below
  // that page's own folder instead.
  function fromRoot(path) {
    var href = String(location.href || '');

    if (/^[a-z]+:|^\//i.test(path) || href.indexOf('/') < 0) return path;

    return href.slice(0, href.lastIndexOf('/') + 1) + path;
  }

  function pic(icon) { return icon ? fromRoot(icon) : ''; }

  // Anything named by id: a food first, then the other items the drinks name.
  function thing(id) { return cat.ings[id] || cat.items[id] || { name: '#' + id, icon: null }; }

  function isRecipe(goal) { return goal > STRONG; }

  function drinkOf(goal) {
    var list = isRecipe(goal) ? cat.recipeDrinks : cat.drinks;

    for (var i = 0; i < list.length; i++) if ((isRecipe(goal) ? list[i].id : list[i].tier) === goal) return list[i];

    return { id: goal, name: isRecipe(goal) ? thing(goal).name : tierName(goal), icon: thing(goal).icon, des: '', asks: 0, used: [] };
  }

  function bandText(tier) {
    var r = rules();

    if (tier > top()) return '-';
    if (tier === 0) return say('below', fmt(r.low));
    if (tier === 1) return top() === 1 ? say('orMore', fmt(r.low)) : fmt(r.low) + ' - ' + fmt(r.high);

    return say('orMore', fmt(r.high));
  }

  // ---------- API ----------

  // A press is done: the plugin shows what it did as an Exiled's Toolkit toast, so the page only frees its buttons.
  function status() {
    clearBusy();
  }

  // Names, icons and numbers of every brewable food and every drink; sent once per game and language.
  function catalog(data) {
    data = data || {};
    cat = { ings: {}, ingList: [], drinks: data.drinks || [], recipeDrinks: data.recipeDrinks || [], items: data.items || {} };
    (data.ings || []).forEach(function (i) {
      cat.ings[i.id] = i;

      if (i.sat > 0) cat.ingList.push(i);
    });
    best.key = '';
    dataVersion++;
    refreshPages();
  }

  // The open barrel and everything around it; drawn at once and kept up by the page check.
  function brew(data) {
    st = data || { show: false };
    dataVersion++;
    refreshPages();

    // The game can drop its page before the check gets to it.
    if (page && !st.show) closeScreen();
  }

  // ---------- game pages ----------

  // The brewing screen is a same-origin iframe, so its document can be reached from here. The Toolkit hands it over at
  // every check because the game creates and drops that iframe whenever it likes. While nothing changed, a check only
  // looks that everything is still in place.
  function patchPage(doc, frame) {
    var words = window.__slbrewinghubWords;

    if (page && (page.doc !== doc || words !== lastWords || !st.show || !isInPlace(page))) closeScreen();

    lastWords = words;

    if (!st.show || !window.ExiledLook) return;
    if (!page) page = openScreen(doc, frame.contentWindow);
    if (!page) return;

    keepBagColumn();

    var key = dataVersion + ':' + uiVersion;

    if (page.key !== key) {
      page.key = key;
      askForDraw();
    }

    drawBands(page);
    tintItems(page);
    extendTooltip(page.doc, page.win);
  }

  function isInPlace(p) {
    return p.main.isConnected && p.strip.isConnected && p.mix.isConnected && p.clock.isConnected && p.buttons.isConnected;
  }

  // What the page draws from changed: the brewing screen is looked at now rather than at the next check.
  function refreshPages() {
    if (brewWatch) brewWatch.refresh();
  }

  function choose(change) {
    change();
    uiVersion++;
    refreshPages();
  }

  // Many changes in one frame draw once.
  function askForDraw() {
    if (page.frame) return;

    if (typeof window.requestAnimationFrame !== 'function') {
      draw();

      return;
    }

    page.frame = window.requestAnimationFrame(draw);
  }

  var PAGE_CSS = [
    // ----- The screen: the game's bag, barrel and timer stay the page's own nodes and only get a place in the grid -----
    '.brew-system.bh-on{--bhz:1;display:grid;flex:none;grid-template-columns:auto calc(640px*var(--bhz)) auto auto;grid-template-rows:minmax(0,1fr) auto;gap:0;padding:0;width:max-content;height:max(814px,calc(814px*var(--bhz)));overflow:hidden;background:#17130f;border:1px solid #ffffff1c;border-radius:14px;box-shadow:none;color:#f4efe6;text-shadow:none}',
    '.bh-on>.col{min-height:0;border:0;border-left:1px solid #ffffff1c;border-radius:0;background:#211b16;box-shadow:none}',
    '.bh-on>.bh-bagbox{grid-column:1;grid-row:1/3;overflow-y:auto;border:0;background:#1b2024}',
    // The drinks at the top say what the game's recipe list does.
    '.bh-on #guideBtn,.bh-on #guidePop{display:none!important}',
    '.bh-on.bh-column>.bh-bagbox{display:none}',
    '.bh-on>.bh-bagcol{grid-column:1;grid-row:1/3;width:410px;box-sizing:border-box;padding:12px 10px;overflow:hidden;contain:content;background:#1b2024}',
    '.bh-on>.bh-vatbox{grid-column:3;grid-row:1}.bh-on>.ferm-col{grid-column:4;grid-row:1;border-left:0;padding-left:4px}',
    '.bh-on .col-t{color:#f4efe6;letter-spacing:0;text-shadow:none}.bh-on .col-t::before{background:#ffc933;box-shadow:none}',
    '.bh-on .grid-container,.bh-on .slot,.bh-on .item,.bh-on .bottle-stage,.bh-on .ferm-col.is-done .bottle-stage,.bh-on .timebar,.bh-on .qbar-track{box-shadow:none}',
    '.bh-on .item img,.bh-on .bottle-img img,.bh-on .bcell.full{filter:none}',
    '.bh-on .bottle-stage{background:#17130f}.bh-on .bottle-img::after{display:none}',
    '.bh-on .bh-vatbox .vat-body{flex:1;min-height:0}.bh-on .vat-wrap,.bh-on .sat-zone{flex:none}',
    '.bh-on .brew-btn{height:40px;padding:0 8px;border-radius:9px;letter-spacing:0;box-shadow:none}',
    '.bh-on .brew-btn.go:not(:disabled):not(.off){background:#ffc933;color:#17110a}.bh-on .brew-btn.harvest:not(:disabled):not(.off){background:#74d162;color:#17110a}.bh-on .brew-btn:disabled,.bh-on .brew-btn.off{background:#40372d;color:#8b8178}',
    // ----- Ours -----
    '.bh-ours{text-shadow:none}.bh-ours small,.bh-ours em{font-style:normal}',
    '.bh-ours .poor{color:#e0a17f}.bh-ours .avg{color:#ffc933}.bh-ours .strong{color:#f08ba0}.bh-ours .zero{color:#8b8178}',
    '.bh-main{grid-column:2;grid-row:1;display:flex;flex-direction:column;gap:8px;min-width:0;min-height:0;padding:12px 4px 0 12px;overflow:hidden;contain:content;border-left:1px solid #ffffff1c;background:#17130f}',
    '.bh-cards{display:grid;grid-template-columns:repeat(3,1fr);gap:6px;flex:none;padding-right:8px}',
    '.bh-card{display:flex;align-items:center;gap:8px;height:64px;min-width:0;padding:0 6px;border:2px solid #3a3128;border-radius:10px;background:#2c251e;color:#f4efe6;font:inherit;text-align:left;cursor:pointer}',
    '.bh-card:hover{background:#352d25}.bh-card.can{border-color:#4d7f41}.bh-card.on{border-color:#fff}',
    '.bh-card>img{width:46px;height:46px;flex:none;object-fit:contain}.bh-card:not(.can)>img{opacity:.5}',
    '.bh-ctext{flex:1;min-width:0}.bh-ctext b{display:-webkit-box;overflow:hidden;-webkit-box-orient:vertical;-webkit-line-clamp:2;font-size:13px;line-height:16px}',
    '.bh-ctext small{display:flex;flex-wrap:wrap;gap:0 8px;height:16px;margin-top:2px;overflow:hidden;color:#a9a196;font-size:12px;line-height:16px;white-space:nowrap}.bh-card.can .bh-ctext small span:first-child{color:#74d162;font-weight:700}',
    '.bh-main .ex-tabs{margin-right:8px}',
    '.bh-main .ex-scroll{padding-bottom:10px}',
    '.bh-drink{display:flex;flex-direction:column;gap:10px}.bh-drink>*{flex:none}',
    '.bh-dtext{flex:1;min-width:0;display:flex;flex-direction:column;gap:5px}.bh-pills{display:flex;flex-wrap:wrap;gap:5px}.bh-pills .ex-pill{background:#40372d;color:#f4efe6}.bh-pills .ex-pill.warn{background:#ffb02e;color:#17110a}.bh-pills .ex-pill:empty{display:none}',
    '.bh-acts{display:flex;align-items:center;gap:8px}.bh-acts .ex-soft{flex:1;min-width:0}',
    '.bh-foods{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:4px}.bh-foods .ex-row{contain:content}.bh-foods .ex-row>b{flex:none;font-size:14px}',
    '.bh-foods .ex-two b,.bh-foods .ex-two small{white-space:normal}.bh-foods .ex-two b{font-weight:700}.bh-foods .soon{color:#ffb02e}',
    '.bh-sec{display:flex;flex-direction:column;gap:5px}',
    '.bh-notes{display:flex;flex-direction:column;gap:4px}',
    '.bh-ask{color:#ffc933}',
    // ----- Ingredients -----
    '.bh-ings{display:flex;flex-direction:column;flex:1;gap:6px;min-height:0}',
    '.bh-tools{display:flex;flex:none;align-items:center;gap:6px;margin-right:8px}.bh-tools .ex-find{flex:1;margin:0}',
    '.bh-line{display:grid;grid-template-columns:32px minmax(0,1fr) 56px 56px 56px 64px 52px 92px;align-items:center;gap:6px}',
    '.bh-line>*{text-align:right}.bh-line>:nth-child(2){text-align:left}',
    '.bh-thead{flex:none;min-height:28px;margin-right:14px;padding:0 8px;border-bottom:1px solid #ffffff1c;color:#a9a196;font-size:12px;line-height:14px}',
    '.bh-thead button{padding:4px 0;border:0;background:transparent;color:#d9cfc0;font:inherit;text-decoration:underline;cursor:pointer}.bh-thead button.on{color:#ffc933;font-weight:700}',
    '.bh-ing .ex-two b{font-size:12.5px;line-height:14px;white-space:normal}.bh-ing{height:44px;margin-bottom:4px;padding:0 8px;border-radius:8px;background:#211b16;contain:strict;cursor:pointer;font-variant-numeric:tabular-nums}.bh-ing:hover{background:#352d25}',
    '.bh-ing img{width:32px;height:32px;object-fit:contain}',
    '.bh-ing .ex-two small{color:#ffb02e;font-size:11px;line-height:13px}.bh-ing .ex-two small:empty{display:none}',
    // ----- In the columns the game draws -----
    '.bh-mix{display:flex;flex-direction:column;flex:1;gap:6px;min-height:0;width:0;min-width:100%;margin-top:10px;overflow-y:auto}',
    '.bh-mix::-webkit-scrollbar,.bh-clock::-webkit-scrollbar,.bh-bagbox::-webkit-scrollbar{width:6px}.bh-mix::-webkit-scrollbar-thumb,.bh-bagbox::-webkit-scrollbar-thumb,.bh-clock::-webkit-scrollbar-thumb,.bh-vats::-webkit-scrollbar-thumb{background:#5a4d3e;border-radius:3px}',
    '.bh-mix>*{flex:none}.bh-stats{display:flex;flex-direction:column;gap:3px;padding:8px 10px;border-radius:10px;background:#17130f}',
    '.bh-stats .big{font-size:20px;line-height:24px}',
    '.bh-warnline{padding:6px 10px;border-radius:8px;background:#3a2c16;color:#ffc56b;font-size:12px}',
    '.bh-nudges{display:flex;flex-direction:column;gap:4px}.bh-nudges .ex-row{background:#17130f}.bh-nudges .ex-row:hover{background:#352d25}.bh-nudges .ex-two>*{white-space:normal}',
    '.bh-clock{max-height:120px;margin-bottom:8px;overflow-y:auto}.bh-clock b{display:block;font-size:14px;color:#ffc933}',
    '.bh-buttons{display:flex;flex-direction:column;gap:8px;margin-top:8px}.bh-buttons .ex-go{white-space:normal;line-height:16px}',
    '.bh-again{display:flex;align-items:center;gap:8px;font-size:12px}.bh-again span{flex:1}',
    '.qlabels .bh-band{display:block;font-style:normal;font-size:9px;opacity:.8}',
    // ----- Every barrel, along the bottom -----
    '.bh-strip{grid-column:2/5;grid-row:2;display:flex;align-items:stretch;gap:12px;width:0;min-width:100%;box-sizing:border-box;height:88px;padding:10px 12px;overflow:hidden;contain:content;border-top:1px solid #ffffff1c;border-left:1px solid #ffffff1c;background:#14100d;zoom:var(--bhz)}',
    '.bh-count{display:flex;flex:none;flex-direction:column;justify-content:center;gap:2px;max-width:110px}.bh-count small{color:#74d162}.bh-count small:empty{display:none}',
    '.bh-vats{display:flex;flex:1;gap:8px;min-width:0;overflow-x:auto;overflow-y:hidden}.bh-vats::-webkit-scrollbar{height:5px}',
    '.bh-vat{display:flex;flex:none;align-items:center;gap:8px;width:384px;height:60px;padding:0 10px 0 6px;border:2px solid transparent;border-radius:10px;background:#2c251e;contain:strict}.bh-vat.open{border-color:#ffc933}.bh-vat.done{border-color:#4d7f41}',
    '.bh-vatpic{position:relative;flex:none;width:46px;height:46px}.bh-vatpic img{width:46px;height:46px;object-fit:contain}.bh-vatpic em{position:absolute;right:-2px;bottom:-3px;padding:0 4px;border-radius:5px;background:#17130f;color:#fff;font-size:12px;font-weight:700;line-height:16px}.bh-vatpic em:empty{display:none}',
    '.bh-vat .ex-bar{margin-top:4px}.bh-vat .ex-go{display:flex;align-items:center;gap:5px;height:34px;padding:0 10px;font-size:13px}.bh-vat .ex-go img{width:24px;height:24px;object-fit:contain}',
    '.bh-keep{display:flex;flex:none;flex-direction:column;align-items:center;gap:2px;width:64px;color:#a9a196;font-size:10px;line-height:11px;text-align:center}',
    // ----- The dot on each item, and the item tip -----
    '.item.bh-poor::before{background:#c98a6a!important}.item.bh-avg::before{background:#ffc933!important}.item.bh-strong::before{background:#e07a8e!important}',
    '#itemTooltip{white-space:pre-line}'
  ].join('\n');

  // ---------- building the screen ----------

  function look() { return window.ExiledLook; }

  function el(doc, tag, className, content) { return look().el(doc, tag, className, content); }

  function put(parent) {
    for (var i = 1; i < arguments.length; i++) parent.appendChild(arguments[i]);

    return parent;
  }

  // The game only passes a click to a button, or to a part marked as interactive.
  function act(node, name, arg) {
    look().attr(node, 'data-act', name);
    look().attr(node, 'data-arg', arg == null ? null : arg);

    if (node.tagName !== 'BUTTON') look().attr(node, 'data-interactive', name == null ? null : '');

    return node;
  }

  function button(doc, className, name, arg, content) {
    return act(el(doc, 'button', className, content), name, arg);
  }

  // The child of the screen that holds node: the game's columns have no ids of their own.
  function childHolding(screen, node) {
    var children = screen.children;

    for (var i = 0; node && i < children.length; i++) if (children[i].contains(node)) return children[i];

    return null;
  }

  function openScreen(doc, win) {
    var system = doc.querySelector('.brew-system');
    var vat = doc.querySelector('.vat-body');
    var tsec = doc.querySelector('.ferm-col .tsec');

    if (!system || !vat || !tsec) return null;

    look().dress(doc);
    etk.addStyle(doc, STYLE_ID, PAGE_CSS);

    var p = {
      doc: doc, win: win, system: system, key: '', frame: 0, zoom: '1', fitKey: '', column: null, isTyping: false, nodes: {}, off: [],
      bagBox: childHolding(system, doc.getElementById('bagGrid')), vatBox: childHolding(system, vat),
      main: el(doc, 'div', 'bh-main ex-ui ' + OURS), strip: el(doc, 'div', 'bh-strip ex-ui ' + OURS),
      mix: el(doc, 'div', 'bh-mix ex-ui ' + OURS), clock: el(doc, 'div', 'bh-clock ex-ui ' + OURS), buttons: el(doc, 'div', 'bh-buttons ex-ui ' + OURS),
      bands: [null, null, null], bandData: -1, tint: {}, grow: null
    };

    buildMain(p);
    buildDrink(p);
    buildIngredients(p);
    buildMix(p);
    buildClock(p);
    buildStrip(p);
    put(system, p.main, p.strip);
    put(vat, p.mix);
    tsec.insertBefore(p.clock, tsec.firstChild);
    put(tsec, p.buttons);
    system.classList.add(SCREEN_ON);

    if (p.bagBox) p.bagBox.classList.add(BAG_BOX);
    if (p.vatBox) p.vatBox.classList.add(VAT_BOX);

    [p.main, p.strip, p.mix, p.clock, p.buttons].forEach(function (part) { part.addEventListener('click', onClick); });
    [p.nodes.drink, p.nodes.list, p.mix, p.clock, p.nodes.vats].forEach(function (part) {
      part.addEventListener('scroll', function () { tell(win, 'scroll'); });
    });

    ui.goal = null;
    ui.tab = 'drink';
    ui.pick = 0;
    ui.limit = BATCH;

    // Drawn at the player's UI size (Exiled's Toolkit), as big as the whole brewing screen still fits. The parts inside
    // the columns the game draws keep the size the text around them has.
    etk.size(p.main, {
      mod: UI_SIZE_NAME,
      fit: system,
      pageFits: true,
      onZoom: function (zoom) {
        var value = String(zoom || 1);

        if (p.zoom === value) return;

        p.zoom = value;
        system.style.setProperty('--bhz', value);

        if (page === p) askForDraw();
      }
    });
    window.addEventListener('slbagcolumn', onBagColumnChange);

    return p;
  }

  function buildMain(p) {
    var doc = p.doc;
    var n = p.nodes;

    n.cards = el(doc, 'div', 'bh-cards');
    n.tabs = el(doc, 'div', 'ex-tabs');
    n.tabDrink = button(doc, 'ex-tab', 'tab', 'drink');
    n.tabIngs = button(doc, 'ex-tab', 'tab', 'ings', say('tabIngs'));
    put(p.main, n.cards, put(n.tabs, n.tabDrink, n.tabIngs));
  }

  function section(p, name, title) {
    var box = p.nodes[name] = el(p.doc, 'div', 'bh-sec');
    var head = p.nodes[name + 'Head'] = el(p.doc, 'div', 'ex-h', title);
    var list = p.nodes[name + 'List'] = el(p.doc, 'div', 'bh-foods');

    return put(box, head, list);
  }

  function buildDrink(p) {
    var doc = p.doc;
    var n = p.nodes;
    var plate = el(doc, 'div', 'ex-plate');

    n.drink = el(doc, 'div', 'ex-scroll bh-drink');
    n.pic = el(doc, 'img');
    n.name = el(doc, 'div', 'ex-name');
    n.des = el(doc, 'div', 'ex-soft');
    n.pills = ['bottles', 'quality', 'hours', 'wasted', 'owned'].map(function () { return el(doc, 'span', 'ex-pill'); });
    n.start = button(doc, 'ex-go', 'start', null, say('loadStart'));
    n.load = button(doc, 'ex-go alt', 'load', null, say('load'));
    n.why = el(doc, 'span', 'ex-soft');
    n.none = el(doc, 'div', 'ex-soft', say('noPlan'));
    n.notes = el(doc, 'div', 'bh-notes ex-soft');
    n.noteList = ['order', 'load', 'rule', 'speed', 'per', 'lines'].map(function () { return n.notes.appendChild(el(doc, 'div')); });
    n.asks = el(doc, 'div', 'bh-ask');

    var pills = el(doc, 'div', 'bh-pills');

    n.pills.forEach(function (pill) { pills.appendChild(pill); });
    put(n.drink,
      put(el(doc, 'div', 'ex-dtop'), put(plate, n.pic), put(el(doc, 'div', 'bh-dtext'), n.name, n.des, pills)),
      put(el(doc, 'div', 'bh-acts'), n.start, n.load, n.why),
      put(section(p, 'takes', say('goesIn')), n.none),
      section(p, 'foods', ''),
      put(section(p, 'uses', say('usedIn')), n.asks),
      n.notes);
    p.main.appendChild(n.drink);
  }

  function buildIngredients(p) {
    var doc = p.doc;
    var n = p.nodes;
    var head = el(doc, 'div', 'bh-line bh-thead');

    n.ings = el(doc, 'div', 'bh-ings');
    n.search = el(doc, 'input');
    n.search.placeholder = say('search');
    n.search.value = ui.search;
    n.search.addEventListener('input', function () { choose(function () { ui.search = n.search.value; ui.limit = BATCH; }); });
    // The Toolkit pauses the game's keys for a box in Root.html; this one sits in the game's page, so the plugin is told.
    n.search.addEventListener('focusin', function () { p.isTyping = true; send('focus|1'); });
    n.search.addEventListener('focusout', function () { p.isTyping = false; send('focus|0'); });
    n.raw = button(doc, 'ex-chip', 'filter', 'rawOnly', say('rawOnly'));
    n.mine = button(doc, 'ex-chip', 'filter', 'haveOnly', say('haveOnly'));
    n.pick = button(doc, 'ex-chip on', 'unpick', null);
    n.sorts = {};
    put(head, el(doc, 'span'), el(doc, 'span', '', say('colIng')));
    [['sat', 'satiety'], [null, 'morale'], ['quality', 'quality'], [null, 'colPer'], ['have', 'colHave']].forEach(function (column) {
      var node = column[0] ? button(doc, '', 'sort', column[0], say(column[1])) : el(doc, 'span', '', say(column[1]));

      if (column[0]) n.sorts[column[0]] = node;

      head.appendChild(node);
    });
    n.reachHead = head.appendChild(el(doc, 'span'));
    n.list = el(doc, 'div', 'ex-scroll');
    n.note = el(doc, 'div', 'ex-soft');
    p.grow = look().grow(n.list, function () {
      if (page !== p || !p.hasMore) return;

      choose(function () { ui.limit += BATCH; });
    });
    put(n.ings, put(el(doc, 'div', 'bh-tools'), put(el(doc, 'div', 'ex-find'), n.search), n.pick, n.raw, n.mine), n.note, head, n.list);
    p.main.appendChild(n.ings);
  }

  function buildMix(p) {
    var doc = p.doc;
    var n = p.nodes;
    var line = function (label, value) { return put(el(doc, 'div', 'ex-line'), el(doc, 'span', '', label), value); };

    n.quality = el(doc, 'b', 'big');
    n.next = el(doc, 'div', 'ex-soft');
    n.morale = el(doc, 'b');
    n.over = el(doc, 'div', 'ex-soft');
    n.moraleLine = line(say('morale'), n.morale);
    n.fillsNow = el(doc, 'div');
    n.fillsMore = el(doc, 'div');
    n.fills = put(el(doc, 'div', 'bh-warnline'), n.fillsNow, n.fillsMore);
    n.nudgeHead = el(doc, 'div', 'ex-h', say('better'));
    n.nudges = el(doc, 'div', 'bh-nudges');
    put(p.mix, put(el(doc, 'div', 'bh-stats'), line(say('quality'), n.quality), n.next, n.moraleLine, n.over), n.fills, n.nudgeHead, n.nudges);
  }

  function buildClock(p) {
    var doc = p.doc;
    var n = p.nodes;

    n.readyIn = el(doc, 'b');
    n.inside = el(doc, 'div', 'ex-soft');
    n.againNow = button(doc, 'ex-go', 'again', null, say('again'));
    n.keep = el(doc, 'div', 'bh-again');
    n.keepSwitch = button(doc, 'ex-sw', 'rebrew', null);
    n.empty = button(doc, 'ex-go alt', 'empty', null, say('empty'));
    put(p.clock, n.readyIn, n.inside);
    put(p.buttons, n.againNow, put(n.keep, el(doc, 'span', '', say('againWhen')), n.keepSwitch), n.empty);
  }

  function buildStrip(p) {
    var doc = p.doc;
    var n = p.nodes;

    n.ready = el(doc, 'small');
    n.vats = el(doc, 'div', 'bh-vats');
    // The wheel moves the row sideways, since it has nowhere else to go.
    n.vats.addEventListener('wheel', function (e) { if (e.deltaY) n.vats.scrollLeft += e.deltaY; }, { passive: true });
    put(p.strip, put(el(doc, 'div', 'bh-count'), el(doc, 'b', '', say('tabBarrels')), n.ready), n.vats);
  }

  // The game fits its page to the window on a resize, and learns where the buttons are on a scroll of the window, so
  // it is told of both when something of ours moved.
  function tell(win, type) {
    try {
      win.dispatchEvent(new win.Event(type));
    } catch (e) {}
  }

  function closeScreen() {
    var p = page;

    page = null;

    if (p.frame && typeof window.cancelAnimationFrame === 'function') window.cancelAnimationFrame(p.frame);
    if (p.grow) p.grow.stop();
    if (p.isTyping) send('focus|0');

    dropBagColumn(p);
    window.removeEventListener('slbagcolumn', onBagColumnChange);
    p.doc.querySelectorAll('.' + OURS).forEach(function (node) { node.remove(); });
    p.doc.querySelectorAll('.bh-poor,.bh-avg,.bh-strong').forEach(function (node) { node.classList.remove('bh-poor', 'bh-avg', 'bh-strong'); });
    p.system.classList.remove(SCREEN_ON);
    p.system.style.removeProperty('--bhz');

    if (p.bagBox) p.bagBox.classList.remove(BAG_BOX);
    if (p.vatBox) p.vatBox.classList.remove(VAT_BOX);

    tell(p.win, 'resize');
  }

  // ---------- Storage Hub's bag column ----------

  // Storage Hub sets window.__slbagcolumn while its bag column is on. It may load before or after this script, and
  // come and go, so this runs at every page check and on its event. Without it the game's bag stays.
  function keepBagColumn() {
    var api = window.__slbagcolumn;
    var usable = api && api.v === 1 && typeof api.mount === 'function' ? api : null;
    var column = page.column;

    if (column && column.api === usable && (!column.handle || column.host.isConnected)) return;
    if (column) dropBagColumn(page);
    if (usable) mountBagColumn(page, usable);
  }

  function onBagColumnChange() {
    if (page) keepBagColumn();
  }

  function mountBagColumn(p, api) {
    var host = el(p.doc, 'div', 'bh-bagcol ' + OURS);
    var handle = null;

    p.system.insertBefore(host, p.system.firstChild);

    try {
      handle = api.mount(host, {
        kind: 'brew',
        onPick: function (configId) {
          choose(function () {
            ui.pick = Number(configId) || 0;
            ui.limit = BATCH;

            if (ui.pick) ui.tab = 'ings';
          });
        },
        dropTarget: function () { return p.doc.getElementById('vatGrid'); }
      });
    } catch (e) {
      send('diag|bag column mount failed: ' + e);
    }

    p.column = { api: api, handle: handle, host: host, need: '' };

    // Refused: no new try until Storage Hub hands over a new one.
    if (handle) p.system.classList.add(COLUMN_ON);
    else host.remove();

    askForDraw();
  }

  function dropBagColumn(p) {
    var column = p.column;

    if (!column) return;

    p.column = null;

    if (column.handle) {
      try {
        column.handle.unmount();
      } catch (e) {
        // Storage Hub went away first; its host goes below either way.
      }
    }

    column.host.remove();
    p.system.classList.remove(COLUMN_ON);
  }

  // The food the picked drink takes lights up in the column; told only when that list changes.
  function tellColumnNeed(goal) {
    var column = page.column;

    if (!column || !column.handle) return;

    var plan = planOf(goal);
    var ids = plan ? plan.takes.map(function (take) { return take.id; }) : isRecipe(goal) ? foodsOf(recipeOf(goal)) : [];
    var key = ids.join(',');

    if (column.need === key) return;

    column.need = key;

    try {
      column.handle.need(ids);
    } catch (e) {
      send('diag|bag column need failed: ' + e);
    }
  }

  // ---------- clicks ----------

  function onClick(e) {
    var node = e.target && e.target.closest ? e.target.closest('[data-act]') : null;

    if (!node || node.disabled) return;

    e.stopPropagation();

    var arg = node.getAttribute('data-arg');

    switch (node.getAttribute('data-act')) {
      case 'goal': choose(function () { ui.goal = Number(arg); ui.tab = 'drink'; if (page) page.nodes.drink.scrollTop = 0; }); return;
      case 'tab': choose(function () { ui.tab = arg; }); return;
      case 'filter': choose(function () { ui[arg] = !ui[arg]; ui.limit = BATCH; }); return;
      case 'unpick': choose(function () { ui.pick = 0; ui.limit = BATCH; }); return;
      case 'sort': choose(function () { ui.sort = arg; ui.limit = BATCH; if (page) page.nodes.list.scrollTop = 0; }); return;
      case 'load': sendAction('load|' + goalNow()); return;
      case 'start': sendAction('brew|' + barrel().id + '|' + goalNow()); return;
      case 'brew': sendAction('brew|' + arg + '|' + goalNow()); return;
      case 'add': sendAction('add|' + arg); return;
      case 'remove': sendAction('remove|' + arg); return;
      case 'empty': sendAction('empty'); return;
      case 'collect': sendAction('collect|' + arg); return;
      case 'again': sendAction('collectagain'); return;
      case 'rebrew': sendAction('rebrew|' + arg); return;
    }
  }

  // ---------- what is drawn ----------

  function barrel() { return st.barrel || { id: '0', state: IDLE, locked: false, again: false }; }

  function mix() { return st.mix || { count: 0, sat: 0, mood: 0, q: 0, tier: 0, bottles: 0, canStart: false, hours: 0, wasted: 0, next: 0 }; }

  function openBarrel() {
    var all = st.barrels || [];

    for (var i = 0; i < all.length; i++) if (all[i].open) return all[i];

    return null;
  }

  function have(id) { return (st.have && st.have[id]) || 0; }

  function recipes() { return st.recipes || []; }

  function recipeOf(goal) { return recipes().filter(function (r) { return r.id === goal; })[0] || null; }

  function foodsOf(recipe) { return recipe ? recipe.foods.concat(recipe['with'] || []) : []; }

  function planOf(goal) {
    var recipe = isRecipe(goal) ? recipeOf(goal) : null;

    return (recipe ? recipe.plan : isRecipe(goal) ? null : (st.plans || [])[goal]) || null;
  }

  // The strength drinks, best first, then the recipe drinks.
  function goals() { return [2, 1, 0].concat(recipes().map(function (r) { return r.id; })); }

  // What a barrel brews, as a drink the player can pick; null while it brews nothing.
  function goalOfBarrel(b) { return !b || b.state === IDLE || !(b.bottles > 0) ? null : b.tier >= 0 ? b.tier : b.result; }

  // The picked drink. Until the player picks one it is what the barrel brews, else the best one that can be brewed.
  function goalNow() {
    var all = goals();

    if (ui.goal != null && all.indexOf(ui.goal) >= 0) return ui.goal;

    var brewing = goalOfBarrel(openBarrel());
    var canBrew = [2].concat(all.slice(3), 1, 0).filter(planOf);

    ui.goal = brewing != null && all.indexOf(brewing) >= 0 ? brewing : canBrew.length ? canBrew[0] : 2;

    return ui.goal;
  }

  function canLoad() { return barrel().state === IDLE && !barrel().locked; }

  function draw() {
    var p = page;

    if (!p) return;

    p.frame = 0;

    var L = look();
    var goal = goalNow();

    drawCards(p, L, goal);
    L.text(p.nodes.tabDrink, drinkOf(goal).name);
    L.cls(p.nodes.tabDrink, 'ex-tab' + (ui.tab === 'drink' ? ' on' : ''));
    L.cls(p.nodes.tabIngs, 'ex-tab' + (ui.tab === 'ings' ? ' on' : ''));
    L.show(p.nodes.drink, ui.tab === 'drink');
    L.show(p.nodes.ings, ui.tab === 'ings');

    if (ui.tab === 'drink') drawDrink(p, L, goal);
    else drawIngredients(p, L);

    drawMix(p, L);
    drawClock(p, L);
    drawStrip(p, L, goal);
    tellColumnNeed(goal);
    fitFrame(p);
  }

  // The game fits its page to the window on a resize, which restyles the whole page, so it is only asked when the
  // screen has a new size.
  function fitFrame(p) {
    var key = p.zoom + ':' + (p.column && p.column.handle ? 1 : 0);

    if (p.fitKey === key) return;

    p.fitKey = key;
    tell(p.win, 'resize');
    tell(p.win, 'scroll');
  }

  function drawCards(p, L, picked) {
    L.list(p.nodes.cards, goals(), function (goal) { return goal; }, function (goal) {
      var card = button(p.doc, 'bh-card', 'goal', goal);

      card.bhPic = el(p.doc, 'img');
      card.bhName = el(p.doc, 'b', isRecipe(goal) ? '' : TIER_CLASS[goal]);
      card.bhBottles = el(p.doc, 'span');
      card.bhHours = el(p.doc, 'span');

      return put(card, card.bhPic, put(el(p.doc, 'div', 'bh-ctext'), card.bhName, put(el(p.doc, 'small'), card.bhBottles, card.bhHours)));
    }, function (card, goal) {
      var drink = drinkOf(goal);
      var plan = planOf(goal);

      L.cls(card, 'bh-card' + (plan ? ' can' : '') + (goal === picked ? ' on' : ''));
      L.img(card.bhPic, pic(drink.icon));
      L.text(card.bhName, drink.name);
      L.text(card.bhBottles, plan ? say('bottles', plan.bottles) : say('noneNow'));
      L.text(card.bhHours, plan ? hoursText(plan.hours) : '');
    });
  }

  // ---------- the picked drink ----------

  function drawDrink(p, L, goal) {
    var n = p.nodes;
    var drink = drinkOf(goal);
    var plan = planOf(goal);
    var recipe = isRecipe(goal) ? recipeOf(goal) : null;
    var owned = (st.owned && st.owned[drink.id]) || 0;
    var r = rules();

    L.img(n.pic, pic(drink.icon));
    L.text(n.name, drink.name);
    L.cls(n.name, 'ex-name' + (recipe ? '' : ' ' + TIER_CLASS[goal]));
    L.text(n.des, drink.des);
    L.text(n.pills[0], plan ? say('bottles', plan.bottles) : say('noneNow'));
    L.text(n.pills[1], recipe ? '' : say('band', plan ? fmt(plan.q) : bandText(goal)));
    L.text(n.pills[2], plan ? say('takesTime', hoursText(plan.hours)) : '');
    L.cls(n.pills[3], 'ex-pill warn');
    L.text(n.pills[3], plan && plan.wasted > 0 ? say('wasted', num(plan.wasted)) : '');
    L.text(n.pills[4], owned ? say('owned', owned) : '');
    L.off(n.start, !plan || !canLoad());
    L.off(n.load, !plan || !canLoad());
    L.text(n.why, canLoad() ? '' : say(barrel().state === DONE ? 'whyDone' : 'whyBrewing'));

    L.show(n.none, !plan);
    L.list(n.takesList, plan ? plan.takes : [], function (take) { return take.id + ':' + take.where; }, function () { return foodRow(p); }, function (row, take) {
      drawFood(L, row, take.id, take.where, take.urgent ? say('soon') : '', 'x' + take.n, false);
    });

    var foods = recipe ? foodsOf(recipe).map(thing) : topFor(goal);

    L.text(n.foodsHead, say(recipe ? 'recipeFoods' : 'goodFor'));
    L.show(n.foods, foods.length > 0);
    L.list(n.foodsList, foods, function (food, i) { return food.id || i; }, function () { return foodRow(p); }, function (row, food) {
      var left = st.left && st.left[food.id];
      var facts = food.sat > 0 ? say('perN', perBottle(food.sat, recipe && recipe.per)) : '';

      drawFood(L, row, food.id, facts, left != null ? say('spoilsIn', hoursText(left)) : '', say('haveN', have(food.id)), true);
    });

    var used = drink.used || [];

    L.show(n.uses, used.length > 0 || drink.asks > 0);
    L.list(n.usesList, used, function (use, i) { return use.make + ':' + i; }, function () { return foodRow(p); }, function (row, use) {
      var others = (use['with'] || []).map(function (id) { return thing(id).name; }).join(say('listComma'));

      drawFood(L, row, use.make, others ? say('withThese', others) : '', '', '', false);
    });
    L.show(n.asks, drink.asks > 0);
    L.text(n.asks, drink.asks > 0 ? say('asks', drink.asks) : '');

    [
      say(st.spoilingFirst ? 'spoilFirst' : 'freshFirst'),
      say('loadNote'),
      recipe ? say('recipeRule', num(recipe.per), recipe.max) : say('recipesNote', num(r.per), r.max),
      r.speed > 0 ? say('speedCut', Math.round(r.speed * 100)) : '',
      recipe ? '' : say('perBottle', num(r.per)),
      recipe ? '' : say('lines', fmt(r.low), fmt(r.high))
    ].forEach(function (line, i) {
      L.text(n.noteList[i], line);
      L.show(n.noteList[i], !!line);
    });
  }

  // One food, or something a drink goes into: a picture, a name with a line under it, and a count.
  function foodRow(p) {
    var row = el(p.doc, 'div', 'ex-row');
    var small = el(p.doc, 'small');

    row.bhPic = el(p.doc, 'img');
    row.bhName = el(p.doc, 'b');
    row.bhFacts = el(p.doc, 'span');
    row.bhSoon = el(p.doc, 'span', 'soon');
    row.bhCount = el(p.doc, 'b');

    return put(row, row.bhPic, put(el(p.doc, 'div', 'ex-two'), row.bhName, put(small, row.bhFacts, row.bhSoon)), row.bhCount);
  }

  function drawFood(L, row, id, facts, soon, count, canAdd) {
    var food = thing(id);
    var isAdd = canAdd && have(id) > 0 && canLoad();

    L.cls(row, 'ex-row' + (isAdd ? ' act' : ''));
    act(row, isAdd ? 'add' : null, isAdd ? id : null);
    L.img(row.bhPic, pic(food.icon));
    L.text(row.bhName, food.name);
    L.text(row.bhFacts, facts + (facts && soon ? ' \u00b7 ' : ''));
    L.text(row.bhSoon, soon);
    L.text(row.bhCount, count);
    L.cls(row.bhCount, canAdd && !have(id) ? 'zero' : '');
  }

  // The foods that make a drink best: the most satiety, and for the better drinks the most morale on top.
  function topFor(tier) {
    var r = rules();
    var key = r.low + ':' + r.high + ':' + top();

    if (best.key !== key) best = { key: key, lists: [] };
    if (best.lists[tier]) return best.lists[tier];

    var score = tier === 0 ? function (i) { return i.sat; } : function (i) { return i.sat * (1 + Math.max(0, i.mood / i.sat)); };

    best.lists[tier] = cat.ingList.filter(function (i) { return !i.dish && tierOf(i.mood / i.sat) === tier; })
      .sort(function (a, b) { return score(b) - score(a); }).slice(0, 6);

    return best.lists[tier];
  }

  // ---------- ingredients ----------

  var SORTS = {
    quality: function (a, b) { return b.mood / b.sat - a.mood / a.sat; },
    sat: function (a, b) { return b.sat - a.sat; },
    have: function (a, b) { return have(b.id) - have(a.id); }
  };

  // Every brewable food: its numbers, how many are in reach, and how many lift the barrel to the next drink.
  function drawIngredients(p, L) {
    var n = p.nodes;
    var words = ui.search.trim().toLowerCase();
    var sort = SORTS[ui.sort] || SORTS.quality;
    var foods = cat.ingList.filter(function (i) {
      if (ui.pick) return i.id === ui.pick;

      return (!ui.rawOnly || !i.dish) && (!ui.haveOnly || have(i.id) > 0) && (!words || String(i.name).toLowerCase().indexOf(words) >= 0);
    }).sort(function (a, b) { return sort(a, b) || (a.name < b.name ? -1 : a.name > b.name ? 1 : 0); });
    var shown = foods.slice(0, ui.limit);

    p.hasMore = foods.length > shown.length;
    L.show(n.pick, !!ui.pick);
    L.text(n.pick, ui.pick ? thing(ui.pick).name + ' \u00d7' : '');
    L.cls(n.raw, 'ex-chip' + (ui.rawOnly ? ' on' : ''));
    L.cls(n.mine, 'ex-chip' + (ui.haveOnly ? ' on' : ''));
    Object.keys(n.sorts).forEach(function (key) { L.cls(n.sorts[key], ui.sort === key ? 'on' : ''); });
    L.text(n.reachHead, st.reachKeeps ? say('colKeeps', tierName(top())) : say('colTo', tierName(st.reachTier == null ? top() : st.reachTier)));
    L.text(n.note, say('ingsNote', foods.length, cat.ingList.length));
    L.list(n.list, shown, function (i) { return i.id; }, function (food) { return ingredientRow(p, food); }, function (row, food) { drawIngredient(L, row, food); });

    if (p.hasMore && p.grow) p.grow.again();
  }

  function ingredientRow(p, food) {
    var row = act(el(p.doc, 'div', 'bh-line bh-ing'), 'add', food.id);

    row.bhPic = el(p.doc, 'img');
    row.bhPic.loading = 'lazy';
    row.bhName = el(p.doc, 'b');
    row.bhSoon = el(p.doc, 'small');
    put(row, row.bhPic, put(el(p.doc, 'div', 'ex-two'), row.bhName, row.bhSoon));
    row.bhCells = ['sat', 'mood', 'quality', 'per', 'have', 'reach'].map(function () { return row.appendChild(el(p.doc, 'span')); });

    return row;
  }

  function drawIngredient(L, row, food) {
    var quality = food.mood / food.sat;
    var count = have(food.id);
    var left = st.left && st.left[food.id];
    var reach = st.reach ? st.reach[food.id] : null;
    var texts = [num(food.sat), num(food.mood), fmt(quality), perBottle(food.sat), count || '-', reach == null ? '-' : st.reachKeeps ? (reach >= 9 ? '9+' : reach) : '+' + reach];
    var tones = ['', food.mood < 0 ? 'ex-bad' : '', TIER_CLASS[tierOf(quality)], '', count ? 'ex-good' : 'zero', reach == null ? 'zero' : ''];

    L.img(row.bhPic, pic(food.icon));
    L.text(row.bhName, food.name);
    L.text(row.bhSoon, left != null ? say('spoilsIn', hoursText(left)) : '');
    row.bhCells.forEach(function (cell, i) {
      L.text(cell, texts[i]);
      L.cls(cell, tones[i]);
    });
  }

  // ---------- in the columns the game draws ----------

  // Under the satiety bar: the quality, the next drink up (or the recipe drink it makes), morale over satiety, the
  // satiety no bottle takes, and what would make it better. A recipe sets its own bottle size and cap.
  function drawMix(p, L) {
    var n = p.nodes;
    var m = mix();
    var r = rules();
    var has = m.count > 0;
    var next = !has ? say('addFood') : m.recipe ? say('makes', thing(m.recipe).name) : m.tier < top() ? say('nextAt', tierName(m.tier + 1), fmt(m.tier === 0 ? r.low : r.high)) : say('best');
    var fills = '';
    var more = '';

    if (has && barrel().state === IDLE) {
      var max = m.max || r.max;

      if (!m.canStart) fills = say('tooLittle', num(m.per || r.min));
      else if (m.wasted > 0) {
        fills = say('wasted', num(m.wasted));
        more = m.bottles < max ? say('moreFills', num(m.next), m.bottles + 1) : say('full', max);
      }
    }

    L.text(n.quality, has ? fmt(m.q) : '-');
    L.cls(n.quality, 'big' + (has ? ' ' + TIER_CLASS[m.tier] : ''));
    L.text(n.next, next);
    L.show(n.moraleLine, has);
    L.text(n.morale, num(m.mood));
    L.show(n.over, has);
    L.text(n.over, has ? say('over', num(m.sat)) : '');
    L.show(n.fills, !!fills);
    L.text(n.fillsNow, fills);
    L.text(n.fillsMore, more);

    var nudges = canLoad() ? st.nudges || [] : [];

    L.show(n.nudgeHead, nudges.length > 0);
    L.list(n.nudges, nudges, function (nudge) { return nudge.kind + nudge.id; }, function () { return foodRow(p); }, function (row, nudge) {
      var isAdd = nudge.kind === 'add';
      var food = thing(nudge.id);

      L.cls(row, 'ex-row act');
      act(row, isAdd ? 'add' : 'remove', nudge.id);
      L.img(row.bhPic, pic(food.icon));
      L.text(row.bhName, say(isAdd ? 'nAdd' : 'nRemove', nudge.n, food.name, nudge.recipe ? thing(nudge.recipe).name : tierName(nudge.tier), nudge.bottles));
      L.text(row.bhFacts, isAdd ? nudge.where : say('toBag'));
    });
  }

  // The quality line each drink starts at, under the game's three drink names; put back when the game redraws them.
  // A check only looks that the three lines are still on the page; the game rewriting a label drops its line.
  function drawBands(p) {
    var bands = p.bands;

    if (p.bandData === dataVersion && bands[0] && bands[0].isConnected && bands[1] && bands[1].isConnected && bands[2] && bands[2].isConnected) return;

    p.bandData = dataVersion;

    for (var i = 0; i < 3; i++) {
      var label = p.doc.getElementById('ql' + i);

      bands[i] = null;

      if (!label) continue;

      var text = bandText(i);
      var band = label.querySelector('.bh-band');

      if (!band || band.textContent !== text) {
        if (band) band.remove();

        band = p.doc.createElement('i');
        band.className = 'bh-band ' + OURS;
        band.textContent = text;
        label.appendChild(band);
      }

      bands[i] = band;
    }
  }

  // Above the timer: when it will be ready and what is in it. Under the start button: what else can be done with it.
  function drawClock(p, L) {
    var n = p.nodes;
    var b = barrel();
    var m = mix();
    var open = openBarrel();
    var contents = st.contents || [];
    var when = b.state === BREWING && open ? say('readyIn', hoursText(open.remain)) : b.state === IDLE && m.canStart ? say('startNow', hoursText(m.hours)) : '';
    var inside = b.state === BREWING ? contents.map(function (c) { return thing(c.id).name + ' x' + c.n; }).join(say('listComma')) : '';

    L.show(n.readyIn, !!when);
    L.text(n.readyIn, when);
    L.show(n.inside, !!inside);
    L.text(n.inside, inside ? say('startedWith', inside) : '');
    L.show(n.againNow, b.state === DONE);
    L.show(n.keep, b.state !== IDLE);
    drawSwitch(L, n.keepSwitch, b);
    L.show(n.empty, canLoad() && contents.length > 0);
  }

  function drawSwitch(L, node, b) {
    L.cls(node, 'ex-sw' + (b.again ? ' on' : ''));
    act(node, 'rebrew', b.id + '|' + (b.again ? '0' : '1'));
  }

  // ---------- every barrel ----------

  // Ready ones first, then the ones that brew, the soonest first, then the empty ones.
  function barrelsInOrder() {
    var rank = function (b) { return b.state === DONE ? 0 : b.state === BREWING ? 1 : 2; };

    return (st.barrels || []).map(function (b, i) { return { b: b, i: i }; }).sort(function (x, y) {
      return rank(x.b) - rank(y.b) || (x.b.state === BREWING ? x.b.remain - y.b.remain : 0) || x.i - y.i;
    }).map(function (x) { return x.b; });
  }

  function drawStrip(p, L, goal) {
    var barrels = barrelsInOrder();
    var ready = barrels.filter(function (b) { return b.state === DONE; }).length;
    var plan = planOf(goal);

    L.text(p.nodes.ready, ready ? say('nReady', ready) : '');
    L.list(p.nodes.vats, barrels, function (b) { return b.id; }, function () { return barrelCard(p); }, function (card, b) {
      var made = goalOfBarrel(b);
      var drink = made == null ? null : drinkOf(made);
      var state = b.state === DONE ? say('ready') : b.state === BREWING ? say('hoursLeft', hoursText(b.remain)) : say('emptyBarrel');

      L.cls(card, 'bh-vat' + (b.open ? ' open' : '') + (b.state === DONE ? ' done' : ''));
      L.img(card.bhPic, drink ? pic(drink.icon) : '');
      L.text(card.bhName, drink ? drink.name : b.name);
      L.text(card.bhCount, drink ? b.bottles : '');
      L.text(card.bhWhere, b.open ? say('thisOne') : drink ? b.name : '');
      L.text(card.bhState, state);
      L.cls(card.bhState, b.state === DONE ? 'ex-good' : '');
      L.show(card.bhBar, b.state === BREWING);
      L.bar(card.bhBar, b.state === BREWING && b.total > 0 ? 1 - b.remain / b.total : 0);
      L.show(card.bhCollect, b.state === DONE);
      act(card.bhCollect, 'collect', b.id);
      L.show(card.bhBrew, b.state === IDLE);
      L.off(card.bhBrew, !plan);
      act(card.bhBrew, 'brew', b.id);
      L.img(card.bhBrewPic, pic(drinkOf(goal).icon));
      L.show(card.bhKeep, b.state !== IDLE);
      drawSwitch(L, card.bhSwitch, b);
    });
  }

  function barrelCard(p) {
    var doc = p.doc;
    var card = el(doc, 'div', 'bh-vat');

    card.bhPic = el(doc, 'img');
    card.bhCount = el(doc, 'em');
    card.bhName = el(doc, 'b');
    card.bhWhere = el(doc, 'span');
    card.bhState = el(doc, 'small');
    card.bhBar = put(el(doc, 'div', 'ex-bar'), el(doc, 'i'));
    card.bhCollect = button(doc, 'ex-go', 'collect', null, say('collect'));
    card.bhBrewPic = el(doc, 'img');
    card.bhBrew = put(button(doc, 'ex-go', 'brew', null), card.bhBrewPic, el(doc, 'span', '', say('brewHere')));
    card.bhSwitch = button(doc, 'ex-sw', 'rebrew', null);
    card.bhKeep = put(el(doc, 'div', 'bh-keep'), card.bhSwitch, el(doc, 'span', '', say('againShort')));

    return put(card, put(el(doc, 'div', 'bh-vatpic'), card.bhPic, card.bhCount), put(el(doc, 'div', 'ex-two'), card.bhName, put(el(doc, 'small'), card.bhWhere), card.bhState, card.bhBar), card.bhKeep, card.bhCollect, card.bhBrew);
  }

  // ---------- the game's items ----------

  function toggle(node, name, isOn) {
    if (node.classList.contains(name) !== isOn) node.classList.toggle(name, isOn);
  }

  var TINTS = ['bh-poor', 'bh-avg', 'bh-strong'];

  // The dot on each brewable item takes the colour of the drink it makes alone. The game draws a grid's items anew
  // whenever one changes (webui-bag.js renderItems), which gives the grid a new last item, so the items are only gone
  // over again when a grid, the page's item lists or the data changed.
  function tintItems(p) {
    var state = p.win && p.win.State;

    if (!state) return;

    var t = p.tint;
    var bag = gridOf(p, 'bagGrid');
    var vat = gridOf(p, 'vatGrid');

    if (t.data === dataVersion && t.state === state && t.bagItems === state.bagItems && t.bagCount === countOf(state.bagItems)
      && t.barrelItems === state.barrelItems && t.barrelCount === countOf(state.barrelItems) && isSameGrid(t.bag, bag) && isSameGrid(t.vat, vat)) return;

    var byId = Object.create(null);

    addItems(byId, state.bagItems);
    addItems(byId, state.barrelItems);
    tintGrid(bag, byId, true);
    tintGrid(vat, byId, false);

    t.data = dataVersion;
    t.state = state;
    t.bagItems = state.bagItems;
    t.bagCount = countOf(state.bagItems);
    t.barrelItems = state.barrelItems;
    t.barrelCount = countOf(state.barrelItems);
    t.bag = gridMark(bag);
    t.vat = gridMark(vat);
  }

  // A grid found last time while it is still on the page; else looked up again.
  function gridOf(p, id) {
    var grid = p.tint[id];

    if (grid && grid.isConnected) return grid;

    return (p.tint[id] = p.doc.getElementById(id));
  }

  function countOf(list) { return list ? list.length : 0; }

  function gridMark(grid) { return { grid: grid, count: grid ? grid.childElementCount : 0, last: grid ? grid.lastElementChild : null }; }

  function isSameGrid(mark, grid) {
    return !!mark && mark.grid === grid && (!grid || (mark.count === grid.childElementCount && mark.last === grid.lastElementChild));
  }

  // The page's items by id, the bag's first, as the page itself looks them up.
  function addItems(byId, list) {
    for (var i = 0; list && i < list.length; i++) {
      var key = String(list[i].itemId);

      if (!(key in byId)) byId[key] = list[i];
    }
  }

  // The items are the grid's own children; in the bag only the brewable ones are tinted.
  function tintGrid(grid, byId, isBrewableOnly) {
    if (!grid) return;

    var items = grid.children;

    for (var i = 0; i < items.length; i++) {
      var el = items[i];

      if (!el.classList.contains('item') || (isBrewableOnly && !el.classList.contains('brewable'))) continue;

      var item = byId[String(el.id)];
      var food = item && cat.ings[item.configId];
      var want = food && food.sat > 0 ? 'bh-' + TIER_CLASS[tierOf(food.mood / food.sat)] : null;

      for (var k = 0; k < TINTS.length; k++) toggle(el, TINTS[k], TINTS[k] === want);
    }
  }

  // The item tip gets the food's morale, its quality, and the drink it makes alone.
  function extendTooltip(doc, win) {
    if (!win || win.__bhTip || typeof win.showItemTip !== 'function') return;

    var original = win.showItemTip;

    win.__bhTip = true;
    win.showItemTip = function (it) {
      original.apply(this, arguments);

      try {
        var food = st.show && it ? cat.ings[it.configId] : null;
        var tip = doc.getElementById('itemTooltip');

        if (!food || !food.sat || !tip) return;

        var q = food.mood / food.sat;

        tip.textContent += '\n' + say('tipMorale', num(food.mood), fmt(q)) + '\n' + say('tipAlone', drinkOf(tierOf(q)).name, perBottle(food.sat));
      } catch (e) {}
    };
  }

  // Runs once the Toolkit's page API is there: at once when its script ran first, else when it runs. The plugin sends
  // everything again when the page says it is ready, so that waits until a message can reach it.
  function startWithToolkit(api) {
    etk = api;
    brewWatch = etk.watchPages(BREW_PAGE, patchPage, { everyCheck: true });
    send('ready');
  }

  window.__slbrewinghub = { status: status, catalog: catalog, brew: brew };
  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(startWithToolkit);
})();
