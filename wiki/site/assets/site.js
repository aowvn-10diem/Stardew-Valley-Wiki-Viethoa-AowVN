(function(){
var ROOT=(document.currentScript&&document.currentScript.dataset.root)||'';
function fold(s){return s.normalize('NFD').replace(/[̀-ͯ]/g,'').replace(/đ/g,'d').replace(/Đ/g,'D').toLowerCase()}
function esc(s){return s.replace(/[&<>"]/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]})}
var VER=(document.currentScript&&document.currentScript.dataset.ver)||'';
/* [GD 15/12] service worker: cache trang/anh da xem -> mo lai gan nhu tuc thi, mang yeu van doc duoc */
if('serviceWorker' in navigator&&location.protocol==='https:'){window.addEventListener('load',function(){navigator.serviceWorker.register(ROOT+'sw.js').catch(function(){})})}
/* [GD 15/12] instant click: re chuot ~65ms (hoac cham tren dien thoai) vao lien ket trong site thi tai truoc trang.
   Chrome/Edge da co speculationrules trong <head>; doan nay cho Firefox/Safari. */
(function(){
  if(HTMLScriptElement.supports&&HTMLScriptElement.supports('speculationrules'))return;
  var done={},t=null,c=navigator.connection;if(c&&(c.saveData||/2g/.test(c.effectiveType||'')))return;
  function ok(a){if(!a||!a.href||a.target==='_blank'||a.hasAttribute('download'))return false;var u=new URL(a.href,location.href);
    return u.origin===location.origin&&!(u.pathname===location.pathname&&u.hash)&&/(\.html|\/)$/.test(u.pathname)&&!done[u.href]}
  function go(a){var u=new URL(a.href,location.href);u.hash='';if(done[u.href])return;done[u.href]=1;var l=document.createElement('link');l.rel='prefetch';l.href=u.href;document.head.appendChild(l)}
  document.addEventListener('mouseover',function(e){var a=e.target.closest&&e.target.closest('a');if(!ok(a))return;clearTimeout(t);t=setTimeout(function(){go(a)},65)},{passive:true});
  document.addEventListener('mouseout',function(){clearTimeout(t)},{passive:true});
  document.addEventListener('touchstart',function(e){var a=e.target.closest&&e.target.closest('a');if(ok(a))go(a)},{passive:true});
})();
/* [GD 15/12] chi muc tieu de cho goi y khi go + chiu go sai chinh ta (khoang cach Damerau-Levenshtein tren chu da bo dau) */
function lev(a,b,max){var m=a.length,n=b.length;if(Math.abs(m-n)>max)return max+1;var d=[],i,j;for(i=0;i<=m;i++){d[i]=[i]}for(j=0;j<=n;j++)d[0][j]=j;
  for(i=1;i<=m;i++){var lo=max+1;for(j=1;j<=n;j++){var c=a[i-1]===b[j-1]?0:1;var v=Math.min(d[i-1][j]+1,d[i][j-1]+1,d[i-1][j-1]+c);
    if(i>1&&j>1&&a[i-1]===b[j-2]&&a[i-2]===b[j-1])v=Math.min(v,d[i-2][j-2]+1);d[i][j]=v;if(v<lo)lo=v}if(lo>max)return max+1}return d[m][n]}
function tol(w){return w.length<3?0:w.length<8?1:2}
function mkIndex(list){return list.map(function(p){var f=fold(p.t),fe=p.e?fold(p.e):'';
  var ws=(f+' '+fe).split(/[^a-z0-9]+/).filter(Boolean);return {p:p,f:f,fe:fe,ws:ws}})}
function rank(idx,q,lim){
  var f=fold(q).trim().replace(/\s+/g,' ');if(!f)return [];var qw=f.split(/[^a-z0-9]+/).filter(Boolean);if(!qw.length)return [];
  var out=[];
  idx.forEach(function(it){var sc=0;
    if(it.f===f||it.fe===f)sc=1000;
    else if(it.f.indexOf(f)===0||it.fe.indexOf(f)===0)sc=800;
    else{var pre=0,sub=0,dist=0,miss=0;
      qw.forEach(function(w,k){var last=k===qw.length-1;
        if(it.ws.some(function(x){return x.indexOf(w)===0}))pre++;
        else if(it.f.indexOf(w)>=0||it.fe.indexOf(w)>=0)sub++;
        else{var t=tol(w),best=t+1;if(t)it.ws.forEach(function(x){if(best===0)return;
            var d=lev(w,x,t);if(last&&x.length>w.length)d=Math.min(d,lev(w,x.slice(0,w.length),t));if(d<best)best=d});
          if(best<=t)dist+=best;else miss++}});
      if(!miss){sc=pre===qw.length?600:(dist?260-dist*40:400)}}
    if(sc>0)out.push({it:it,sc:sc-Math.min(it.p.t.length,80)/100})});
  out.sort(function(a,b){return b.sc-a.sc});return out.slice(0,lim||8)}
function hl(t,q){var f=fold(t),k=fold(q).trim();var i=k?f.indexOf(k):-1;if(i<0)return esc(t);
  return esc(t.slice(0,i))+'<mark>'+esc(t.slice(i,i+k.length))+'</mark>'+esc(t.slice(i+k.length))}
/* sua tung tu sai: thay bang tu gan nhat trong tu dien tieu de -> 'Co phai ban muon tim ...' */
function correct(idx,q){var dict={};idx.forEach(function(it){it.ws.forEach(function(w){dict[w]=(dict[w]||0)+1})});
  var ch=false,ws=fold(q).trim().split(/\s+/).filter(Boolean).map(function(w){if(dict[w]||w.length<3)return w;var t=tol(w),best=null,bd=t+1,bn=0;
    for(var x in dict){var d=lev(w,x,t);if(d<bd||(d===bd&&dict[x]>bn)){bd=d;best=x;bn=dict[x]}}if(best&&bd<=t){ch=true;return best}return w});
  return ch?ws.join(' '):''}
/* goi y khi go cho moi o tim kiem (header, trang chu, trang tim kiem) */
var SUG=null;
function sugIndex(){if(!SUG)SUG=fetch(ROOT+'assets/suggest.json').then(function(r){return r.json()}).then(function(a){
  return mkIndex(a.map(function(x){return {t:x[0],u:'w/'+x[1]+'.html',e:x[2]}}))});return SUG}
document.querySelectorAll('form.search').forEach(function(form){
  var inp=form.querySelector('input[name=q]');if(!inp||inp.id==='q')return;var isPage=false;
  var box=document.createElement('div');box.className='ac';box.setAttribute('role','listbox');form.appendChild(box);
  inp.setAttribute('role','combobox');inp.setAttribute('aria-autocomplete','list');inp.setAttribute('aria-expanded','false');
  var sel=-1,tm=null;
  function close(){box.classList.remove('on');inp.setAttribute('aria-expanded','false');sel=-1}
  function items(){return box.querySelectorAll('a')}
  function mark(){items().forEach(function(a,i){a.classList.toggle('sel',i===sel)})}
  function show(){var q=inp.value.trim();if(!q){close();return}
    sugIndex().then(function(idx){if(inp.value.trim()!==q)return;var r=rank(idx,q,8),h='';
      if(r.length){var fz=r[0].sc<300;h+=fz?'<div class="ac-h">Có phải bạn muốn tìm</div>':'';
        h+=r.map(function(x){var p=x.it.p;return '<a role="option" href="'+ROOT+p.u+'"><b>'+hl(p.t,q)+'</b>'+(p.e?'<small lang="en">'+hl(p.e,q)+'</small>':'')+'</a>'}).join('')}
      if(!isPage)h+='<a class="ac-all" href="'+ROOT+'tim-kiem.html?q='+encodeURIComponent(q)+'">Tìm “'+esc(q)+'” trong toàn bộ nội dung →</a>';
      box.innerHTML=h;sel=-1;if(h){box.classList.add('on');inp.setAttribute('aria-expanded','true')}else close()})}
  inp.addEventListener('focus',function(){sugIndex();if(inp.value.trim()&&!isPage)show()});
  inp.addEventListener('input',function(){clearTimeout(tm);tm=setTimeout(show,60)});
  inp.addEventListener('keydown',function(e){var n=items().length;if(!box.classList.contains('on')||!n)return;
    if(e.key==='ArrowDown'){sel=(sel+1)%n;mark();e.preventDefault()}
    else if(e.key==='ArrowUp'){sel=(sel-1+n)%n;mark();e.preventDefault()}
    else if(e.key==='Enter'&&sel>=0){e.preventDefault();location.href=items()[sel].href}
    else if(e.key==='Escape'){close()}});
  document.addEventListener('click',function(e){if(!form.contains(e.target))close()});
  form.addEventListener('submit',close);
});
/* [GD 15/12] muc luc: nut an/hien (nho lua chon), to sang muc dang doc khi cuon */
(function(){
  var tocs=document.querySelectorAll('.toc');if(!tocs.length)return;
  var shut=false;try{shut=localStorage.getItem('toc-shut')==='1'}catch(e){}
  function apply(){tocs.forEach(function(t){t.classList.toggle('shut',shut);var b=t.querySelector('.toc-tg');if(b){b.textContent=shut?'hiện':'ẩn';b.setAttribute('aria-expanded',String(!shut))}})}
  document.addEventListener('click',function(e){var b=e.target.closest&&e.target.closest('.toc-tg');if(!b)return;shut=!shut;try{localStorage.setItem('toc-shut',shut?'1':'0')}catch(_){}apply()});
  apply();
  if(!('IntersectionObserver' in window))return;
  var links={},heads=[];document.querySelectorAll('.side .toc a[href^="#"]').forEach(function(a){var id=decodeURIComponent(a.getAttribute('href').slice(1));var h=document.getElementById(id);if(h){(links[id]=links[id]||[]).push(a);heads.push(h)}});
  document.querySelectorAll('.sheet .toc a[href^="#"]').forEach(function(a){var id=decodeURIComponent(a.getAttribute('href').slice(1));if(links[id])links[id].push(a)});
  var vis={},cur=null;
  function setCur(id){if(id===cur)return;if(cur&&links[cur])links[cur].forEach(function(a){a.classList.remove('on')});cur=id;
    if(id&&links[id])links[id].forEach(function(a){a.classList.add('on');var ol=a.closest('.side .toc>ol');if(ol&&ol.contains(a)){var r=a.getBoundingClientRect(),o=ol.getBoundingClientRect();if(r.top<o.top||r.bottom>o.bottom)ol.scrollTop+=r.top-o.top-o.height/3}})}
  var io=new IntersectionObserver(function(es){es.forEach(function(e){vis[e.target.id]=e.isIntersecting});
    var top=null;for(var i=0;i<heads.length;i++){if(vis[heads[i].id]){top=heads[i].id;break}}
    if(!top){for(var j=heads.length-1;j>=0;j--){if(heads[j].getBoundingClientRect().top<120){top=heads[j].id;break}}}
    setCur(top)},{rootMargin:'-80px 0px -55% 0px'});
  heads.forEach(function(h){io.observe(h)});
})();
/* khung tải: link lấy từ site.config.json (sửa file là cập nhật, không cần dựng lại) */
fetch(ROOT+'site.config.json').then(function(r){return r.json()}).then(function(c){
  var d=c.download||{};
  if(c.image_base){var base=c.image_base.replace(/\/$/,'');document.querySelectorAll('img[data-img]').forEach(function(i){i.src=base+'/'+i.dataset.img})}
  document.querySelectorAll('[data-dl-note]').forEach(function(n){if(d.note)n.textContent=d.note});
  if(d.url){document.querySelectorAll('[data-dl-btn]').forEach(function(b){b.href=d.url;b.textContent='Tải về';b.removeAttribute('aria-disabled');b.target='_blank';b.rel='noopener'});
    if(d.note_ready)document.querySelectorAll('[data-dl-note]').forEach(function(n){n.textContent=d.note_ready})}
}).catch(function(){});
/* ảnh không có thì ẩn, không để chữ tên file lòi ra */
document.addEventListener('error',function(e){var t=e.target;if(t&&t.tagName==='IMG'){t.classList.add('gone')}},true);
/* mục h2 gập trên điện thoại */
var art=document.querySelector('article.content');
var mobile=window.matchMedia('(max-width:700px)');
function openFor(h){if(!h)return;var el=document.getElementById(decodeURIComponent(h.replace(/^#/,'')));
  while(el&&el!==document.body){if(el.tagName==='DETAILS')el.open=true;el=el.parentElement}}
/* [sửa GD 12/2026 #9] trước đây chỉ gập mục khi trang MỞ ở màn hẹp; xoay ngang/đổi cỡ cửa sổ qua mốc 700px thì
   bố cục lệch. Nay gập khi vào màn hẹp và trả lại tiêu đề h2 khi ra màn rộng. */
var box=art&&(art.querySelector('.mw-parser-output')||art),hashOn=false;
function jump(){var e=document.getElementById(decodeURIComponent(location.hash.slice(1)));if(e)e.scrollIntoView()}
function fold2(){
  var kids=Array.prototype.slice.call(box.children),cur=null,body=null;
  kids.forEach(function(k){
    if(k.tagName==='H2'){
      cur=document.createElement('details');cur.className='acc';
      var s=document.createElement('summary');s.innerHTML=k.innerHTML;if(k.id)cur.id=k.id;
      body=document.createElement('div');body.className='acc-body';
      cur.appendChild(s);cur.appendChild(body);box.replaceChild(cur,k);
      if(k.id)s.id='';
    }else if(cur){body.appendChild(k)}
  });
  var first=art.querySelector('details.acc');if(first&&!location.hash)first.open=true;
  openFor(location.hash);
  if(!hashOn){hashOn=true;window.addEventListener('hashchange',function(){openFor(location.hash);jump()})}
}
function unfold(){
  Array.prototype.slice.call(box.querySelectorAll(':scope>details.acc')).forEach(function(d){
    var h=document.createElement('h2'),s=d.querySelector(':scope>summary'),b=d.querySelector(':scope>.acc-body');
    h.innerHTML=s?s.innerHTML:'';if(d.id)h.id=d.id;
    box.insertBefore(h,d);
    if(b)while(b.firstChild)box.insertBefore(b.firstChild,d);
    box.removeChild(d);
  });
}
if(box&&document.body.classList.contains('k-article')){
  if(mobile.matches){fold2();if(location.hash)setTimeout(jump,50)}
  var onMq=function(e){if(e.matches)fold2();else unfold()};
  if(mobile.addEventListener)mobile.addEventListener('change',onMq);else if(mobile.addListener)mobile.addListener(onMq);
}
/* mục lục dạng bottom sheet trên điện thoại */
var toc=document.querySelector('.side .toc'),open=document.querySelector('.toc-open');
if(toc&&open){open.hidden=false;
  var sh=document.createElement('div');sh.className='sheet';sh.innerHTML='<div class="box"></div>';
  sh.firstChild.appendChild(toc.cloneNode(true));document.body.appendChild(sh);
  open.addEventListener('click',function(){sh.classList.add('on')});
  sh.addEventListener('click',function(e){if(e.target===sh||e.target.closest('a'))sh.classList.remove('on')});
}
/* trang tìm kiếm */
var q=document.getElementById('q');
if(q){
  var pages=null,pf=null,params=new URLSearchParams(location.search),timer=null,seq=0;
  q.value=params.get('q')||'';
  var pidx=[],P1=fetch(ROOT+'assets/pages.json').then(function(r){return r.json()}).then(function(j){pages=j;pidx=mkIndex(j)});
  var vocab=null,PV=fetch(ROOT+'assets/vocab.json').then(function(r){return r.json()}).then(function(v){vocab=v}).catch(function(){vocab={}});
  function expand(term){return PV.then(function(){
    var ws=term.toLowerCase().split(/\s+/).filter(Boolean);
    var opts=ws.map(function(w){return (w===fold(w)&&vocab[w])?vocab[w].slice(0,4).concat(w).filter(function(x,i,a){return a.indexOf(x)===i}):[w]});
    var combos=[[]];opts.forEach(function(o){var n=[];combos.forEach(function(c){o.forEach(function(x){if(n.length<36)n.push(c.concat(x))})});combos=n});
    var strs=combos.map(function(c){return c.join(' ')});
    return {phrase:ws.length>1?strs.map(function(s){return '"'+s+'"'}):strs,and:strs}})}
  var P2=import(new URL((ROOT||'./')+'pagefind/pagefind.js',location.href).href).then(function(m){pf=m;return m.options&&m.options({baseUrl:new URL(ROOT||'./',location.href).pathname})}).catch(function(){pf=null});
  function run(){
    var term=q.value.trim(),mine=++seq,out=document.getElementById('sres'),st=document.getElementById('sstat');
    if(!term){out.innerHTML='';st.textContent='Gõ từ khóa để tìm trong toàn bộ wiki.';return}
    history.replaceState(null,'','?q='+encodeURIComponent(term));
    var f=fold(term),words=f.split(/\s+/).filter(Boolean);
    var byTitle=[],fuzzy=false,fix='';
    function calcTitle(){var r=rank(pidx,term,12);fuzzy=r.length>0&&r[0].sc<300;byTitle=r.map(function(x){return x.it.p});fix=correct(pidx,term)}
    function render(content){
      if(mine!==seq)return;var h='';
      if(fix&&fix!==f)h+='<p class="dym">Có phải bạn muốn tìm: <a href="?q='+encodeURIComponent(fix)+'">'+esc(fix)+'</a>?</p>';
      if(byTitle.length){h+='<div class="sg">'+(fuzzy?'Trang có tên gần giống (có thể bạn gõ sai chính tả)':'Trang khớp tên')+'</div>'+byTitle.map(function(p){return '<a class="res" href="'+ROOT+p.u+'"><b>'+esc(p.t)+'</b><span>'+esc(p.x)+'</span></a>'}).join('')}
      if(content.length){h+='<div class="sg">Khớp trong nội dung</div>'+content.map(function(r){return '<a class="res" href="'+ROOT+r.u.replace(/^\//,'')+'"><b>'+esc(r.t)+'</b><span>'+r.ex+'</span></a>'}).join('')}
      out.innerHTML=h;st.textContent=(byTitle.length+content.length)?('Tìm thấy '+(byTitle.length+content.length)+' kết quả cho “'+term+'”.'):('Không có kết quả cho “'+term+'”. Thử bỏ bớt từ hoặc gõ không dấu.');
    }
    Promise.all([P1,P2]).then(function(){
      calcTitle();
      if(!pf){render([]);return}
      return expand(term).then(function(qs){
        var seenU={},all=[];
        function runQ(list){return Promise.all(list.map(function(x){return pf.search(x).then(function(s){return s.results.slice(0,8)})})).then(function(rs){
          rs.forEach(function(r){r.forEach(function(it){if(!seenU[it.id]){seenU[it.id]=1;all.push(it)}})})})}
        return runQ(qs.phrase).then(function(){return all.length<3?runQ(qs.and):0}).then(function(){
          return Promise.all(all.slice(0,15).map(function(r){return r.data()}))}).then(function(ds){
          render(ds.map(function(d){return {u:d.url,t:d.meta&&d.meta.title||d.url,ex:d.excerpt}}).filter(function(r){return !byTitle.some(function(b){return ROOT+b.u===ROOT+r.u.replace(/^\//,'')})}))})
      })
    });
  }
  q.addEventListener('input',function(){clearTimeout(timer);if(pf&&pf.preload&&q.value.trim().length>1)pf.preload(q.value.trim());timer=setTimeout(run,140)});
  run();
}
})();
