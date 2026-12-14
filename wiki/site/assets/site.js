(function(){
var ROOT=(document.currentScript&&document.currentScript.dataset.root)||'';
function fold(s){return s.normalize('NFD').replace(/[̀-ͯ]/g,'').replace(/đ/g,'d').replace(/Đ/g,'D').toLowerCase()}
function esc(s){return s.replace(/[&<>"]/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]})}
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
  var P1=fetch(ROOT+'assets/pages.json').then(function(r){return r.json()}).then(function(j){pages=j.map(function(p){p.f=fold(p.t+(p.e?" "+p.e:""));return p})});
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
    var byTitle=[];
    function calcTitle(){byTitle=(pages||[]).filter(function(p){return words.every(function(w){return p.f.indexOf(w)>=0})}).sort(function(a,b){return (a.f===f?-1:0)-(b.f===f?-1:0)||a.t.length-b.t.length}).slice(0,12)}
    function render(content){
      if(mine!==seq)return;var h='';
      if(byTitle.length){h+='<div class="sg">Trang khớp tên</div>'+byTitle.map(function(p){return '<a class="res" href="'+ROOT+p.u+'"><b>'+esc(p.t)+'</b><span>'+esc(p.x)+'</span></a>'}).join('')}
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
  q.addEventListener('input',function(){clearTimeout(timer);timer=setTimeout(run,180)});
  run();
}
})();
