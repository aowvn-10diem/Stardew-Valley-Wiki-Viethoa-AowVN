/* Kho mod: lọc ngay trên máy người xem, không cần máy chủ. Dữ liệu: api/v1/ (định dạng ở kho-mod/README.md). */
(function () {
  'use strict';
  var API = 'api/v1/', MOI_LAN = 60;
  var $ = function (i) { return document.getElementById(i) };
  // cột trong muc-luc.json
  var K = 0, TEN = 1, TG = 2, LOAI = 3, DM = 4, NGAY = 5, CAN = 6, PC = 7, AN = 8, DICH = 9, TENVI = 10, MOTA = 11, AOW = 12, TIMK = 13;
  var NHAN = {
    pc: {
      chay: ['tot', 'Chạy được', 'Danh sách SMAPI ghi mod hợp với bản game mới.'],
      ban_va: ['vua', 'Cần bản vá', 'Bản gốc hỏng, có người khác vá lại. Xem liên kết bản vá bên dưới.'],
      thay_the: ['xau', 'Nên thay mod khác', 'Danh sách SMAPI ghi mod đã hỏng và có mod khác thay thế.'],
      loi: ['xau', 'Đang hỏng', 'Danh sách SMAPI ghi mod không chạy trên bản game mới.'],
      bo: ['xau', 'Đã ngừng', 'Tác giả ngừng làm hoặc game đã có sẵn tính năng này.'],
      xnb: ['xau', 'Thay tệp game', 'Mod kiểu cũ, ghi đè tệp game nên có thể làm mất phần Việt hóa.'],
      cu: ['kho', 'Quá cũ', 'Chưa cập nhật từ trước game 1.6 (tháng 3/2024), dễ lỗi.'],
      chua_ro: ['vua', 'Chưa có đánh giá', 'Mod cập nhật sau game 1.6 nhưng không có trong danh sách SMAPI. Gói nội dung thường chạy được.']
    },
    android: {
      co_tep: ['tot', 'Có nhắc Android', 'Tác giả nhắc tới Android ở mục tải về. Nhớ chọn đúng tệp ghi Android nếu có.'],
      de_chay: ['tot', 'Dễ chạy', 'Gói nội dung, yêu cầu không vượt quá SMAPI Android. Chưa ai ở AowVN chạy thử.'],
      can_thu: ['vua', 'Cần thử', 'Mod có mã riêng, phiên bản SMAPI đủ nhưng chưa chắc hợp với điện thoại.'],
      chua_duoc: ['xau', 'Chưa chạy được', 'Đòi SMAPI hoặc mod nền mới hơn cả bản AowVN đang gắn. Bản cũ của mod có thể vẫn dùng được.'],
      xnb: ['xau', 'Thay tệp game', 'Mod kiểu cũ, ghi đè tệp game nên có thể làm mất phần Việt hóa.'],
      cu: ['kho', 'Quá cũ', 'Chưa cập nhật từ trước game 1.6, dễ lỗi.'],
      chua_ro: ['kho', 'Chưa rõ', 'Không đọc được yêu cầu của mod.']
    }
  };
  var TEN_LOAI = { smapi: 'Mod có mã', goi: 'Gói nội dung', xnb: 'Thay tệp game', khac: 'Loại khác', ban_dich: 'Bản dịch lẻ', dich_game: 'Dịch cả game' };
  var XAU = { loi: 1, bo: 1, thay_the: 1, xnb: 1, cu: 1, chua_duoc: 1 };
  var ds = [], dm = [], theoK = {}, loc = [], hien = 0, kho = {}, moTuDanhSach = false;

  function bo(s) { return (s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd') }
  function so(n) { return n.toLocaleString('vi-VN') }
  function ngay(d) { return d ? d.split('-').reverse().join('/') : '' }
  function E(t, cls, chu) { var e = document.createElement(t); if (cls) e.className = cls; if (chu != null) e.textContent = chu; return e }
  function A(chu, href, cls) {
    var a = E('a', cls, chu);
    if (/^(https?:\/\/|#)/.test(href || '')) a.href = href;
    if (/^http/.test(href || '')) a.rel = 'noopener';
    return a;
  }
  function lay(u) { return fetch(u).then(function (r) { if (!r.ok) throw new Error(r.status); return r.json() }) }
  function chon(n) { return document.querySelector('input[name=' + n + ']:checked').value }
  function nhan(may, ma) { var x = NHAN[may][ma] || NHAN[may].chua_ro; var e = E('span', 'n ' + x[0], x[1]); e.title = x[2]; return e }
  function nho(k, v) { try { if (v === undefined) return localStorage.getItem(k); localStorage.setItem(k, v) } catch (e) { return null } }

  function dong(r, may) {
    var li = E('li'), a = A('', '#' + r[K], 'm'), b = E('b', '', r[TEN]);
    if (r[TENVI]) { b.append(' '); b.append(E('small', '', r[TENVI])) }
    a.append(b);
    if (r[MOTA]) a.append(E('p', '', r[MOTA]));
    a.append(E('span', 'phu', [r[TG], dm[r[DM]], TEN_LOAI[r[LOAI]], ngay(r[NGAY])].filter(Boolean).join(' · ')));
    var n = E('span', 'nh');
    if (r[LOAI] !== 'ban_dich' && r[LOAI] !== 'dich_game') n.append(nhan(may, r[may === 'pc' ? PC : AN]));
    if (r[AOW]) n.append(E('span', 'n vi aow', 'AowVN việt hóa'));
    else if (r[DICH] || r[LOAI] === 'ban_dich' || r[LOAI] === 'dich_game') n.append(E('span', 'n vi', 'Có tiếng Việt'));
    a.append(n); li.append(a);
    return li;
  }
  function themDong() {
    var f = document.createDocumentFragment(), may = chon('may');
    loc.slice(hien, hien + MOI_LAN).forEach(function (r) { f.append(dong(r, may)) });
    $('ds').append(f); hien = Math.min(hien + MOI_LAN, loc.length);
    $('them').hidden = hien >= loc.length;
  }
  function bacViet(r) { return r[AOW] ? 2 : r[DICH] || r[LOAI] === 'ban_dich' || r[LOAI] === 'dich_game' ? 1 : 0 }
  function ve() {
    var tu = bo($('q').value).split(/\s+/).filter(Boolean), xem = chon('xem'), may = chon('may'), d = $('dm').value, an = $('an').checked, sx = $('sx').value;
    var cot = may === 'pc' ? PC : AN, bi = 0;
    loc = ds.filter(function (r) {
      if (xem === 'viet' && !bacViet(r)) return false;
      if (xem === 'gioi' && !r[MOTA]) return false;
      if (d && dm[r[DM]] !== d) return false;
      for (var i = 0; i < tu.length; i++) if (r[TIMK].indexOf(tu[i]) < 0) return false;
      if (an && XAU[r[cot]]) { bi++; return false }
      return true;
    });
    if (sx === 'moi') loc.sort(function (a, b) { return a[NGAY] < b[NGAY] ? 1 : a[NGAY] > b[NGAY] ? -1 : 0 });
    else if (sx === 'ten') loc.sort(function (a, b) { return a[TEN].localeCompare(b[TEN], 'vi') });
    else { // gợi ý: tên khớp từ khóa, rồi mod có giới thiệu mà không phải mod nền, rồi số mod khác cần tới
      var diem = function (r) { var t = tu.length ? bo(r[TEN] + ' | ' + r[TENVI]) : ''; return (tu.length && tu.every(function (w) { return t.indexOf(w) >= 0 }) ? 4 : 0) + (sx === 'goi' ? (r[MOTA] && dm[r[DM]] !== 'Công cụ làm mod' ? 2 : 0) + (r[MOTA] ? 1 : 0) : 0) };
      loc = loc.map(function (r, i) { return [diem(r), i, r] }).sort(function (a, b) { return b[0] - a[0] || a[1] - b[1] }).map(function (x) { return x[2] });
    }
    // cách sắp xếp nào thì mod có tiếng Việt vẫn đứng đầu, bản AowVN việt hóa trước nhất
    loc = [2, 1, 0].flatMap(function (b) { return loc.filter(function (r) { return bacViet(r) === b }) });
    hien = 0; $('ds').textContent = '';
    $('dem').textContent = so(loc.length) + ' mod' + (bi ? ', đang ẩn ' + so(bi) + ' mod hỏng hoặc quá cũ' : '');
    if (!loc.length) {
      var li = E('li', 'trong', tu.length && xem !== 'het' ? 'Không có mod nào khớp ở mục này. ' : 'Không có mod nào khớp. Thử từ khóa ngắn hơn hoặc bỏ bớt bộ lọc.');
      if (tu.length && xem !== 'het') {
        var b = E('button', 'nut phu', 'Tìm trong tất cả mod'); b.type = 'button';
        b.onclick = function () { document.querySelector('input[name=xem][value=het]').checked = true; ve() }; li.append(b);
      }
      $('ds').append(li);
    }
    themDong();
  }

  function tepChiTiet(k) { var i = k.lastIndexOf('-'), s = k.slice(0, i); return s + '-' + Math.floor(+k.slice(i + 1) / (s === 'nexus' ? 500 : 200000)) }
  function chiTiet(k) {
    var t = tepChiTiet(k);
    kho[t] = kho[t] || lay(API + 'trang/' + t + '.json').catch(function (e) { delete kho[t]; throw e });
    return kho[t].then(function (j) { return j[k] });
  }
  function muc(cha, ten) { var h = E('h3', '', ten), u = E('ul'); cha.append(h, u); return u }
  function veChiTiet(k, m) {
    var t = $('ct-than'); t.textContent = '';
    var dau = E('div', 'dau'), h = E('h2', '', m ? m.ten : 'Không tìm thấy mod này'); h.id = 'ct-ten';
    var x = E('button', 'dong', '×'); x.type = 'button'; x.setAttribute('aria-label', 'Đóng'); x.onclick = dongHop;
    dau.append(h, x); t.append(dau);
    if (!m) { t.append(E('p', '', 'Mod có thể đã bị gỡ khỏi trang gốc hoặc liên kết bị sai.')); return }
    t.append(E('p', 'goc', (m.ten_vi ? m.ten_vi + ', ' : '') + 'tác giả ' + (m.tac_gia || 'không rõ')));
    if (m.mo_ta_vi) t.append(E('p', '', m.mo_ta_vi));
    else if (m.mo_ta_goc) { var g = E('p', 'lgoc', '“' + m.mo_ta_goc + '”'); g.lang = 'en'; t.append(g) }
    if (m.ghi_chu_vi) t.append(E('p', 'luu', m.ghi_chu_vi));
    var dl = E('dl', 'hai');
    function hang(a, b) { var d = E('dd'); d.append(b); dl.append(E('dt', '', a), d); return d }
    if (m.loai !== 'ban_dich' && m.loai !== 'dich_game') {
      ['pc', 'android'].forEach(function (p) { var d = hang(p === 'pc' ? 'PC' : 'Android', nhan(p, m[p])); d.append((NHAN[p][m[p]] || NHAN[p].chua_ro)[2]) });
      if (m.android_can_smapi_moi) hang('Lưu ý Android', 'Mod đòi SMAPI mới hơn bản Android trên Nexus. Chỉ thử với bản game AowVN gắn sẵn SMAPI.');
      if (m.hong_tu) hang('Hỏng từ', m.hong_tu);
      if (m.ban_va) hang('Bản vá', A('Tải bản vá không chính thức', m.ban_va));
    }
    hang('Loại', TEN_LOAI[m.loai] + (m.danh_muc ? ', ' + m.danh_muc.toLowerCase() : ''));
    hang('Phiên bản', (m.ban || 'không ghi') + (m.ngay ? ', cập nhật ' + ngay(m.ngay) : ''));
    if (m.smapi_toi_thieu) hang('Cần SMAPI', 'từ ' + m.smapi_toi_thieu);
    if (m.game_toi_thieu) hang('Cần game', 'từ ' + m.game_toi_thieu);
    if (m.duoc_can) hang('Được dùng bởi', so(m.duoc_can) + ' mod khác');
    if (m.id) hang('Mã mod', E('code', '', m.id));
    t.append(dl);
    if (m.ban_dich || m.aowvn || m.nhac_viet) {
      var u = muc(t, 'Bản dịch tiếng Việt');
      if (m.aowvn) u.append(E('li', 'aow', 'Bản việt hóa của AowVN' + (m.aowvn.phien_ban_goc ? ' (theo bản ' + m.aowvn.phien_ban_goc + ')' : '')));
      (m.ban_dich || []).forEach(function (b) { var li = E('li'); li.append(A(b.ten, b.link), ' của ' + b.tac_gia + (b.ngay > '0002' ? ', ' + ngay(b.ngay) : '')); u.append(li) });
      if (m.nhac_viet) u.append(E('li', '', 'Trang mod gốc có nhắc tới tiếng Việt, xem thêm ở đó.'));
    }
    if (m.can) {
      var c = muc(t, 'Cần cài kèm');
      m.can.forEach(function (d) { var li = E('li'); li.append(d.k ? A(d.ten, '#' + d.k) : d.link ? A(d.ten, d.link) : E('code', '', d.id)); c.append(li) });
    }
    var n = E('div', 'cum'); n.append(A('Tới trang tải mod', m.link, 'nut'));
    (m.noi_khac || []).forEach(function (o) { n.append(A('Xem trên ' + o.noi, o.link, 'nut phu')) });
    t.append(n);
  }
  function theoHash() {
    var k = decodeURIComponent(location.hash.slice(1)), h = $('ct');
    if (!/^(nexus|curseforge|moddrop)-\d+$/.test(k)) { if (h.open) h.close(); return }
    chiTiet(k).then(function (m) { veChiTiet(k, m) }, function () { veChiTiet(k, null) }).then(function () { if (!h.open) h.showModal(); h.scrollTop = 0 });
  }
  function dongHop() { // mở từ danh sách thì lùi lại để nút Quay lại của trình duyệt vẫn đúng
    if (moTuDanhSach) { moTuDanhSach = false; history.back() } else { history.replaceState(null, '', location.pathname + location.search); theoHash() }
  }
  $('ct').addEventListener('cancel', function (e) { e.preventDefault(); dongHop() });
  $('ct').addEventListener('click', function (e) {
    if (e.target === this) return dongHop();
    var a = e.target.closest('a[href^="#"]');
    if (a) { e.preventDefault(); history.replaceState(null, '', a.getAttribute('href')); theoHash() }
  });
  $('ds').addEventListener('click', function (e) { if (e.target.closest('a')) moTuDanhSach = true });
  window.addEventListener('hashchange', theoHash);

  var cho;
  $('q').addEventListener('input', function () { clearTimeout(cho); cho = setTimeout(ve, 120) });
  document.querySelector('.loc').addEventListener('change', function (e) { if (e.target.name === 'may') nho('kho-may', e.target.value); ve() });
  $('them').addEventListener('click', themDong);
  var may = nho('kho-may') || (/Android/i.test(navigator.userAgent) ? 'android' : 'pc');
  var o = document.querySelector('input[name=may][value="' + (may === 'android' ? 'android' : 'pc') + '"]'); o.checked = true;
  $('ngay').textContent = ngay($('ngay').dateTime);

  lay(API + 'tom-tat.json').then(function (t) {
    var k = t.thong_ke;
    $('dan').textContent = 'Có ' + so(k.tong) + ' mod, trong đó ' + so(k.co_ban_dich) + ' mod đã có người dịch sang tiếng Việt. Xem mod nào chạy được trên máy của bạn và cần cài kèm gì.';
    $('b-pc').textContent = 'SMAPI ' + t.smapi_pc; $('b-an').textContent = 'SMAPI ' + t.smapi_android + ' trên Nexus. Bản game AowVN gắn sẵn ' + t.smapi_android_aowvn + ' (đang thử)';
  }).catch(function () {});
  lay(API + 'muc-luc.json').then(function (j) {
    ds = j.mod; dm = j.danh_muc;
    ds.forEach(function (r) { r[TIMK] = bo([r[TEN], r[TENVI], r[TG], r[MOTA]].join(' ')) });
    dm.filter(Boolean).sort(function (a, b) { return a.localeCompare(b, 'vi') }).forEach(function (d) { var e = E('option', '', d); e.value = d; $('dm').append(e) });
    var q = new URLSearchParams(location.search).get('q');
    if (q) { $('q').value = q; document.querySelector('input[name=xem][value=het]').checked = true }
    ve();
  }).catch(function () { $('dem').textContent = 'Không tải được danh sách mod. Kiểm tra mạng rồi tải lại trang.' });
  theoHash();
})();
