/* Service worker cua wiki: tai trang nhanh, xem lai trang da mo khi mang yeu.
   {{VER}} doi moi lan dung site -> cache cu tu xoa, khong ket ban cu.
   - Trang HTML, JSON: lay tu cache ngay (neu co) va cap nhat ngam (stale-while-revalidate).
   - CSS/JS/font/anh giao dien, tep pagefind (ten co ma bam): cache truoc (cache-first).
   - Anh bai viet tren may chu anh (R2): cache truoc, giu toi da IMG_MAX anh. */
var VER = '{{VER}}';
var CORE = 'core-' + VER, PAGES = 'pages-' + VER, IMG = 'img-v1', IMG_MAX = 600, PAGES_MAX = 400;
var PRE = ['./', 'index.html', 'tim-kiem.html', 'tat-ca.html', 'assets/site.css?v=' + VER, 'assets/site.js?v=' + VER,
  'assets/fonts/StardewValley-Regular.woff2', 'assets/game/chicken.png', 'assets/game/sky.png', 'assets/game/icons.png', 'assets/suggest.json'];

self.addEventListener('install', function (e) {
  e.waitUntil(caches.open(CORE).then(function (c) { return c.addAll(PRE) }).catch(function () {}).then(function () { return self.skipWaiting() }));
});
self.addEventListener('activate', function (e) {
  e.waitUntil(caches.keys().then(function (ks) {
    return Promise.all(ks.filter(function (k) { return k !== CORE && k !== PAGES && k !== IMG }).map(function (k) { return caches.delete(k) }));
  }).then(function () { return self.clients.claim() }));
});

function trim(name, max) {
  caches.open(name).then(function (c) {
    c.keys().then(function (ks) { if (ks.length > max) { for (var i = 0; i < ks.length - max; i++) c.delete(ks[i]) } });
  });
}
function cacheFirst(req, name, max) {
  return caches.match(req).then(function (hit) {
    return hit || fetch(req).then(function (r) {
      if (r && (r.ok || r.type === 'opaque')) {
        var cp = r.clone();
        caches.open(name).then(function (c) { c.put(req, cp).then(function () { if (max) trim(name, max) }) });
      }
      return r;
    });
  });
}
function swr(req, name, ev) {
  return caches.open(name).then(function (c) {
    return c.match(req).then(function (hit) {
      var net = fetch(req).then(function (r) {
        if (r && r.ok) { var cp = r.clone(); c.put(req, cp).then(function () { trim(name, PAGES_MAX) }) }
        return r;
      });
      if (hit) { ev.waitUntil(net.catch(function () {})); return hit }
      return net.catch(function () { return caches.match('index.html') });
    });
  });
}

self.addEventListener('fetch', function (e) {
  var req = e.request;
  if (req.method !== 'GET') return;
  var u = new URL(req.url);
  if (u.origin !== location.origin) {
    if (req.destination === 'image' || /\.r2\.dev$/.test(u.hostname)) e.respondWith(cacheFirst(req, IMG, IMG_MAX));
    return;
  }
  var p = u.pathname;
  if (/\/pagefind\//.test(p)) {
    // pagefind.js va pagefind-entry.json khong co ma bam -> phai cap nhat; con lai (fragment, index, wasm) co ma bam
    if (/pagefind(-entry)?\.(js|json)$/.test(p) || /pagefind-ui/.test(p)) { e.respondWith(swr(req, PAGES, e)); return }
    e.respondWith(cacheFirst(req, CORE)); return;
  }
  if (/\/assets\//.test(p) && !/\.json$/.test(p)) { e.respondWith(cacheFirst(req, CORE)); return }
  if (req.mode === 'navigate' || /\.(html|json)$/.test(p) || p.endsWith('/')) {
    // trang tim kiem: bo ?q=... khi tra cache, trang la khung tinh
    if (req.mode === 'navigate' && /tim-kiem\.html$/.test(p)) { e.respondWith(swr(new Request(u.origin + p), PAGES, e)); return }
    e.respondWith(swr(req, PAGES, e)); return;
  }
});
