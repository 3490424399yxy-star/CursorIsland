const $=s=>document.querySelector(s),all=s=>[...document.querySelectorAll(s)]
const send=(action,opts={})=>chrome.webview.postMessage({action,...opts})
const esc=t=>String(t??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;')
const paths={
top:'M3 18l6-7 4 4 8-10m-7 0h7v7',
new:'M10 3Q9 11 2 12q7 1 8 9 1-8 8-9-7-1-8-9Zm9-2v6m-3-3h6',
star:'M12 21 3.6 12.6C-2 6.5 6.1-.6 12 5.7 17.9-.6 26 6.5 20.4 12.6Z',
lib:'M3 8v11q0 2 2 2h14q2 0 2-2V8M2 4q0-1 1-1h18q1 0 1 1v4H2Zm7 9h6',
import:'M4 15v4q0 2 2 2h12q2 0 2-2v-4M12 16V3m-5 5 5-5 5 5',
reset:'M3 4v6h6M3 10a9 9 0 1 1 1 7',
arrow:'M4 3 21 13l-8 1.5L9 22Z',
hand:'M7 12V5a2 2 0 0 1 4 0v5-2a2 2 0 0 1 4 0v2a2 2 0 0 1 4 0v1q3-1 3 2v3q0 3-3 6h-9l-7-8q-1-3 2-3l2 2',
search:'M17 10A7 7 0 1 1 3 10a7 7 0 1 1 14 0Zm-2 5 6 6',
refresh:'M20 3v6h-6M4 21v-6h6M20 9A8.5 8.5 0 0 0 4 8m0 7a8.5 8.5 0 0 0 16 1',
cat:'M4 7h16M4 17h16M9 4v6m6 4v6',down:'M6 9l6 6 6-6',prev:'m15 6-6 6 6 6',next:'m9 6 6 6-6 6',save:'M12 3v12m-5-5 5 5 5-5M4 15v4q0 2 2 2h12q2 0 2-2v-4',
ok:'M4 13l5 5L20 6',link:'M6 18 18 6M7 6h11v11',play:'M8 4v16l12-8Z',mouse:'M5 9a7 7 0 0 1 14 0v6a7 7 0 0 1-14 0Zm7-3v4',eye:'M2 12Q12-4 22 12 12 28 2 12ZM15 12a3 3 0 1 1-6 0 3 3 0 1 1 6 0',busy:'M21 12a9 9 0 1 1-9-9'}
function icon(n,w=19){return '<svg '+(n==='busy'?'class="spin"':'')+' width="'+w+'" height="'+w+'" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="'+paths[n]+'"/></svg>'}
const labels={top:'热门榜单',new:'最新上架',star:'我的收藏',lib:'已下载',import:'本地导入',search:'搜索结果'}
const cats={'':'全部分类',aesthetics:'美学',animals:'动物',anime:'动漫',basic:'基础款','books-comics':'图书漫画',cars:'汽车',cartoons:'卡通',comics:'漫画',cute:'可爱',games:'游戏',holidays:'节日',lifestyle:'生活',memes:'表情包',mix:'混搭','movies-tv':'影视',music:'音乐',space:'太空',sport:'运动','tech-internet':'科技',local:'本地导入'}
const zh={82534:'我独自升级 · 暗焰',96775:'黄蜂',96968:'东京喰种 · 金木研',96751:'像素鲸鱼',96777:'说唱歌手 Lucki',96459:'蚂蚁入侵',96774:'奔跑的 Quby',79383:'冬日暖手套',97060:'我的世界 · 史蒂夫',97278:'派对鹦鹉',97165:'像素樱花',97081:'大耳狗 · 圣诞糖杖',78375:'我的世界 · 附魔重锤',97038:'Roblox · 旋转方块',97171:'短腿猫拳击',96251:'火影忍者 · 写轮眼',97001:'凯蒂猫 · 冬日雪花',95658:'咒术回战 · 五条悟',96881:'像素错误弹窗',96370:'黑猫鼓掌',80922:'Dreamsoda 摇摆',96286:'蛛巢与利爪',97273:'吉伊卡哇 · 圣诞搭档',96699:'挂在箭头上的凯蒂猫'}
const clean=x=>x?.name?.replace(/\s+(Animated )?Cursor$/i,'')||'本地光标'
const name=x=>zh[x?.id]||clean(x)
let darkPreview=false
let pointerSize=32,appliedSize=32,sizeTimer
let mode='top',page=2,last=1,cat='',filter='',q='',seq=0,lib=[],stars=[],list=[],chosen='',active='',timer,previewTimer,local=null,busy='',trial=false,canRestore=false,savedPage=2
const posters={},pending=new Set(),isLocal=()=>mode==='lib'||mode==='star',find=(arr,id)=>arr.find(x=>x.id===id),pick=()=>find(list,chosen),fav=id=>!!find(stars,id)
function tip(t){$('#toast').textContent=t;$('#toast').hidden=false;clearTimeout(timer);timer=setTimeout(()=>$('#toast').hidden=true,3200)}
function nav(){
 for(const [sel,keys] of [['#explore',['top','new']],['#mine',['star','lib','import']]])$(sel).innerHTML=keys.map(k=>'<button data-do="'+k+'" class="nav '+(k===mode?'on':'')+'">'+icon(k)+labels[k]+(k==='star'||k==='lib'?'<span class="count">'+(k==='star'?stars.length:lib.length)+'</span>':'')+'</button>').join('')
 let a=find(lib,active)
 $('#status').innerHTML='<span>'+icon('arrow',20)+'</span><div><small>当前指针</small><b>'+esc(a?name(a):'系统原方案')+'</b></div>'
 $('#reset').innerHTML=icon('reset',17)+'还原系统指针';$('#reset').disabled=!canRestore||!!busy
 $('#reset').title=canRestore?'恢复首次应用之前的指针和大小':'尚未更改 Windows 指针'
 $('[data-do=import]').disabled=!!busy
}
function header(){
 nav();$('h1').textContent=labels[mode]
 $('#refresh').hidden=isLocal()
 $('.tools').innerHTML=mode==='top'?'<div class="segments">'+Object.entries({'':'近 3 天',trending:'近 24 小时',top:'历史热门',liked:'点赞最多'}).map(([k,v])=>'<button data-filter="'+k+'" class="'+(filter===k?'on':'')+'">'+v+'</button>').join('')+'</div>':'<span class="text">'+esc(mode==='new'?'按发布时间排序':mode==='search'?q.startsWith('https://')?'来自 Sweezy 的皮肤':'“'+q.slice(0,28)+'”':mode==='lib'?'本地皮肤 · 可离线使用':'已收藏 '+stars.length+' 款皮肤')+'</span>'
 if(['top','new'].includes(mode))$('.tools').insertAdjacentHTML('beforeend','<label class="cat">'+icon('cat',16)+esc(cats[cat])+icon('down',14)+'<select aria-label="分类">'+Object.keys(cats).filter(k=>k!=='local').map(k=>'<option value="'+k+'" '+(k===cat?'selected':'')+'>'+cats[k]+'</option>').join('')+'</select></label>')
}
function pager(){
 if(last<=1||isLocal()){$('footer').innerHTML=list.length?'<span>共 '+list.length+' 款皮肤</span>':'';return}
 let nums=[...new Set([1,page-1,page,page+1,page<3?3:page,last])].filter(n=>n>=1&&n<=last).sort((a,b)=>a-b)
 $('footer').innerHTML='<div class="arrows"><button title="上一页" data-page="'+(page-1)+'" '+(page===1?'disabled':'')+'>'+icon('prev',16)+'</button></div><div id="pager">'+nums.map((n,i)=>(i&&n-nums[i-1]>1?'<span>···</span>':'')+'<button data-page="'+n+'" class="'+(n===page?'now':'')+'">'+n+'</button>').join('')+'</div><div class="arrows"><button title="下一页" data-page="'+(page+1)+'" '+(page>=last?'disabled':'')+'>'+icon('next',16)+'</button></div>'
}
function art(x){
 const f=find(lib,x.id)||x
 if(posters[x.id])return '<img alt="" src="'+esc(posters[x.id])+'">'
 if(x.img&&!pending.has(x.id)){pending.add(x.id);send('poster',{id:x.id})}
 if(f.frames?.[0]||f.pointer)return [f.frames?.[0],f.pointer].filter(Boolean).map(v=>'<img class="single" src="'+esc(v)+'">').join('')
 return icon('busy',21)
}
function heart(x){return '<button data-fav="'+x.id+'" class="star '+(fav(x.id)?'liked':'')+'" title="'+(fav(x.id)?'取消收藏':'收藏')+'">'+icon('star',17)+'</button>'}
function grid(){
 const el=$('#scroll')
 if(!list.length){const str=mode==='star'?'点皮肤名称旁的爱心即可收藏':mode==='lib'?'从榜单下载，或导入本地 ZIP、CUR 和 ANI':'试试英文关键词，如 cat、pixel 或 anime'
 el.innerHTML='<div class="empty">'+icon(isLocal()?mode:'search',36)+'<strong>'+(isLocal()?'这里还是空的':'没有找到皮肤')+'</strong>'+str+'<button data-do="'+(mode==='lib'?'import':'top')+'">'+(mode==='lib'?'本地导入':'浏览热门榜单')+'</button></div>';return}
 el.innerHTML='<div class="grid">'+list.map(x=>'<div class="card '+(x.id===chosen?'chosen':'')+'" tabindex="0" role="button" title="'+esc(x.name)+'" data-id="'+x.id+'">'+heart(x)+'<div class="art" data-art="'+x.id+'">'+art(x)+'</div><div class="name">'+esc(name(x))+'</div><div class="meta">'+esc(cats[x.cat]||'其他')+'<i class="dot"></i>'+(x.anim?'动态':'静态')+(find(lib,x.id)?'<span class="have">'+icon('ok',14)+'</span>':'')+'</div></div>').join('')+'</div>'
}
function choose(id){
 if(id!==chosen){trial=false;local=null}
 chosen=id;all('.card').forEach(c=>c.classList.toggle('chosen',c.dataset.id===id));inspector()
}
function sizePanel(){
 const limit=Math.max(128,appliedSize)
 return '<div class="sizing"><div class="sizeTitle"><label for="pointerSize">系统指针大小</label><output for="pointerSize" id="sizeValue"></output></div>'+
 '<div class="sizeBar"><button data-do="smaller" aria-label="减小指针" title="减小 4 px">−</button><input type="range" min="16" max="'+limit+'" step="1" id="pointerSize" value="'+pointerSize+'" aria-label="系统指针大小"><button data-do="larger" aria-label="放大指针" title="增大 4 px">+</button></div>'+
 '<div class="sizeTools"><button data-do="defaultSize" title="将滑块重置为 32 px">默认大小</button><button data-do="size" title="调整所有系统指针的大小，保留现有皮肤">仅改大小</button></div></div>'
}
function syncSize(visual=false){
 const range=$('#pointerSize')
 if(!range)return
 const changed=pointerSize!==appliedSize
 range.value=pointerSize
 range.disabled=!!busy
 range.style.setProperty('--fill',(pointerSize-16)/(Number(range.max)-16)*100+'%')
 range.setAttribute('aria-valuetext',pointerSize+' 像素')
 $('#sizeValue').textContent=pointerSize+' px'
 for(const [k,off] of Object.entries({smaller:pointerSize<=16,larger:pointerSize>=Number(range.max),defaultSize:pointerSize===32,size:!changed})){
  $('[data-do="'+k+'"]').disabled=!!busy||off
 }
 const a=$('#apply')
 if(!a)return
 const current=chosen===active
 if(!busy){
  a.disabled=current&&!changed
  a.innerHTML=icon(current&&!changed?'ok':'arrow',18)+(current?(changed?'应用新大小':'正在使用'):'应用到系统')
 }
 const stage=$('.stage')
 stage.style.setProperty('--pointer',pointerSize+'px')
 if(visual&&!trial){
  clearTimeout(sizeTimer)
  stage.dataset.measure='尺寸预览 · '+pointerSize+' px'
  stage.classList.add('measure')
  sizeTimer=setTimeout(()=>stage.classList.remove('measure'),1800)
 }
}
function setSize(n){
 const range=$('#pointerSize')
 if(!range||busy)return
 pointerSize=Math.min(+range.max,Math.max(16,n))
 syncSize(true)
}
document.addEventListener('input',e=>{if(e.target.id==='pointerSize')setSize(+e.target.value)})
function inspector(){
 clearTimeout(previewTimer)
 const x=pick(),el=$('.inspector')
 const heartButton=$('#favToggle')
 heartButton.hidden=!x
 if(!x){el.innerHTML='<div class="empty">'+icon('mouse',37)+'选择皮肤后在这里预览</div>'+sizePanel();syncSize();return}
 heartButton.title=fav(x.id)?'取消收藏':'收藏'
 heartButton.setAttribute('aria-label',heartButton.title)
 heartButton.classList.toggle('liked',fav(x.id))
 heartButton.innerHTML=icon('star',17)
 const f=find(lib,x.id),has=!!f,same=x.id===active
 if(has&&local?.id!==x.id)send('select',{id:x.id})
 const row=(key,label,file)=>'<div class="row">'+icon(key,17)+label+'<span>'+(has&&!file?'原有指针':(file?file.endsWith('.ani'):key==='arrow'&&x.anim)?'动态 · ANI':'静态 · CUR')+'</span></div>'
 el.innerHTML=
 '<div class="stage '+(darkPreview?'dark ':'')+(trial?'live':'')+'"><div class="art" data-art="'+x.id+'">'+art(x)+'</div><button class="contrast" data-do="contrast" title="切换预览区明暗" aria-pressed="'+darkPreview+'"><svg width="16" height="16" viewBox="0 0 20 20"><circle cx="10" cy="10" r="8" stroke="currentColor" stroke-width="1.6" fill="none"/><path d="M10 2a8 8 0 0 0 0 16z" fill="currentColor"/></svg></button><div class="demo">在此移动鼠标<b>试试链接</b></div><img id="mouse" alt=""></div>'+
 '<h2>'+esc(name(x))+'</h2><div class="original">'+esc(zh[x.id]?clean(x):(cats[x.cat]||'Sweezy')+' · '+(x.anim?'动态光标':'静态光标'))+'</div>'+
 '<div class="rows">'+row('arrow','普通选择',f?.arrow)+row('hand','链接选择',f?.hand)+'</div>'+sizePanel()+
 '<div class="actions"><button class="primary" id="apply" data-do="apply" '+(busy||same?'disabled':'')+'>'+icon(busy?'busy':same?'ok':'arrow',18)+(busy?'正在处理…':same?'正在使用':'应用到系统')+'</button>'+
 '<button class="save" data-do="save" title="'+(has?'已下载':'仅下载，保留当前指针')+'" '+(busy||has?'disabled':'')+'>'+icon(has?'ok':'save')+'</button></div>'+
 '<button class="secondary" data-do="trial" '+(busy?'disabled':'')+'>'+icon('mouse',16)+(trial?'结束试用':has?'在预览区试用':'下载并试用')+'</button>'+
 (x.slug?'<button class="source" data-do="site">Sweezy Cursors '+icon('link',14)+'</button>':'<span class="source">本地文件</span>')
 syncSize()
 if(local?.id===chosen)animate()
}
function animate(){
 clearTimeout(previewTimer)
 const m=$('#mouse'),stage=$('.stage'),f=local
 if(!stage||!f)return
 let i=0,hand=false
 function show(){
  let h=(hand&&f.pointer)||!f.frames?.length
  m.src=h?f.pointer:f.frames[i];m.style.transform='translate('+(-(h?f.hx:f.ax)*100/96)+'%,'+(-(h?f.hy:f.ay)*100/96)+'%)'
 }
 function tick(){
  if(trial)show()
  const single=stage.querySelector('.single')
  if(single&&f.frames?.length)single.src=f.frames[i]
  if(f.frames?.length>1&&(trial||single)){const d=f.rates[i];i=(i+1)%f.frames.length;previewTimer=setTimeout(tick,d)}
 }
 stage.onpointermove=e=>{if(!trial)return;const r=stage.getBoundingClientRect(),isLink=e.target.tagName==='B';m.style.left=e.clientX-r.left+'px';m.style.top=e.clientY-r.top+'px';if(hand!==isLink){hand=isLink;show()}}
 tick()
}
function present(reset=true){
 if(reset){$('#scroll').scrollTop=0;chosen=list[0]?.id||'';local=null;trial=false}
 if(!find(list,chosen))chosen=list[0]?.id||''
 header();grid();pager();inspector()
}
function load(refresh=false){
 seq++;header();last=1
 if(isLocal()){list=mode==='lib'?lib:stars;present();return}
 if(mode==='top'&&!cat&&!filter)savedPage=page
 $('#refresh').innerHTML=icon('busy')
 if(!refresh){list=[];$('#scroll').innerHTML='<div class="empty">'+icon('busy',28)+'正在读取 Sweezy 皮肤…</div>';$('footer').innerHTML='';inspector()}
 send('page',{mode,filter,cat,q,page,seq,refresh})
}
let afterSave=''
function act(k){
 if(['min','max','close'].includes(k)){send(k);return}
 if(k==='smaller'||k==='larger'||k==='defaultSize'){setSize(k==='defaultSize'?32:pointerSize+(k==='smaller'?-4:4));return}
 if(k==='apply'&&active===chosen&&appliedSize!==pointerSize)k='size'
 if(k==='contrast'){darkPreview=!darkPreview;$('.stage').classList.toggle('dark',darkPreview);$('.contrast').setAttribute('aria-pressed',darkPreview);return}
 if(['top','new','lib','star'].includes(k)){mode=k;filter=cat=q=$('input').value='';page=k==='top'?savedPage:1;load();return}
 if(k==='refresh'){load(true);return}
 if(k==='fav'){send('star',{id:chosen});return}
 if(k==='trial'){
  if(find(lib,chosen)){trial=!trial;inspector();return}
  afterSave=chosen;k='save'
 }
 if(['save','apply','import','restore','size'].includes(k)){
  if(busy)return
  busy=k;trial=false;nav();inspector()
 }
 send(k,{id:chosen,size:pointerSize})
}
chrome.webview.addEventListener('message',({data:d})=>{
 if(d.seq&&d.seq!==seq)return
 switch(d.type){
 case 'window':{
  const b=$('[data-do=max]')
  b.title=d.max?'还原窗口':'最大化'
  b.setAttribute('aria-label',b.title)
  b.querySelector('svg').innerHTML=d.max?'<rect x="3" y="6" width="11" height="11" rx="1.4"/><path d="M6 6V3h11v11h-3"/>':'<rect x="3.5" y="3.5" width="13" height="13" rx="1.5"/>'
  $('#sizer').hidden=d.max
  break
 }
 case 'state':
 if(pointerSize===appliedSize||['restore','size','apply'].includes(busy))pointerSize=d.size
 appliedSize=d.size
 lib=d.lib;stars=d.stars;active=d.active;canRestore=d.restore
 if(d.focus){mode='lib';$('input').value='';seq++;chosen=d.focus;trial=false;local=null;$('#scroll').scrollTop=0}
 if(isLocal())list=mode==='lib'?lib:stars
 if(afterSave===chosen&&find(lib,chosen))trial=true
 if(d.tip)tip(d.tip)
 present(false);break
 case 'done':busy='';afterSave='';nav();inspector();break
 case 'page':list=d.list;last=Math.max(page,d.last);$('#refresh').innerHTML=icon('refresh',17);present(!pick());break
 case 'poster':pending.delete(d.id);if(d.link){posters[d.id]=d.link;all('[data-art="'+d.id+'"]').forEach(el=>el.innerHTML='<img src="'+esc(d.link)+'" alt="">')}break
 case 'local':if(d.item.id===chosen){local=d.item;animate()}break
 case 'error':
 if(d.action==='page'){$('#refresh').innerHTML=icon('refresh',17);if(!list.length)$('#scroll').innerHTML='<div class="empty">'+icon('refresh',28)+'<strong>暂时无法载入</strong>'+esc(d.text)+'<button data-do="refresh">重新加载</button></div>';else tip(d.text)}
 else tip(d.text);break
 case 'tip':tip(d.text)
 }
})
document.addEventListener('click',e=>{
 const el=e.target.closest('button,.card');if(!el||el.disabled)return
 const d=el.dataset
 if(d.do)act(d.do)
 else if(d.fav)send('star',{id:d.fav})
 else if(d.id)choose(d.id)
 else if(d.page){page=+d.page;load()}
 else if(d.filter!==undefined){filter=d.filter;page=1;load()}
})
document.addEventListener('change',e=>{if(e.target.tagName==='SELECT'){cat=e.target.value;page=1;load()}})
document.addEventListener('keydown',e=>{if(e.key==='Enter'&&e.target.matches('.card'))choose(e.target.dataset.id);if(e.ctrlKey&&e.key==='f'){e.preventDefault();$('input').select()}if(e.key==='Escape'&&trial){trial=false;inspector()}})
$('.search').onsubmit=e=>{e.preventDefault();q=$('input').value.trim();if(!q){act('top');return}mode='search';cat=filter='';page=1;load()}
$('input').onsearch=()=>{if(!$('input').value&&mode==='search')act('top')}
document.addEventListener('mousedown',e=>{if(e.button===0&&e.target.closest('.drag')&&!e.target.closest('button,form'))send(e.detail===2?'max':'drag')})
$('#sizer').onmousedown=()=>send('resize')
document.addEventListener('keydown',e=>{
 if(e.ctrlKey&&!e.shiftKey&&!e.altKey&&(e.code==='KeyM'||e.code==='KeyW')){
  e.preventDefault()
  if(!e.repeat)send(e.code==='KeyM'?'min':'close')
 }
})
$('#loupe').innerHTML=icon('search',17)
send('init');load()

