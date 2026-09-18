'use strict';
Object.assign(S,{paused:false,worldClock:0,editorTab:'refs',docView:'definition',refSelected:'drone',inspectorTab:'info',inspectorMinimized:false,controlFolded:false,controlExpanded:false});
function setHTML(el,html){if(el.innerHTML!==html)el.innerHTML=html;}
function applyLayout(){
 $('#references-page').hidden=S.editorTab!=='refs';$('#program-page').hidden=S.editorTab!=='program';
 $$('[data-editor-tab]').forEach(b=>b.setAttribute('aria-selected',b.dataset.editorTab===S.editorTab));
 $('.trigger-dock').hidden=S.docView!=='lifecycle';$('.definition-editor').hidden=S.docView==='lifecycle';
 $('#lifecycle-tab').classList.toggle('selected',S.docView==='lifecycle');
 $('#control-window').hidden=S.controlFolded;$('#folded-control').hidden=!S.controlFolded;
 $('#game').classList.toggle('control-folded',S.controlFolded);$('#control-window').classList.toggle('expanded',S.controlExpanded);
 const inspector=!!S.selected;$('#inspector-window').hidden=!inspector;$('#game').classList.toggle('inspector-open',inspector);$('#inspector-window').classList.toggle('minimized',S.inspectorMinimized);
 $('#inspector-body').hidden=S.inspectorMinimized;
 $('#expand-control').setAttribute('aria-label',S.controlExpanded?'恢复主控宽度':'展开主控窗口');
 $('#control-window').style.width=S.controlExpanded?'min(780px, calc(100% - 350px))':S.controlWidth||'';
 resize();
}
function showEditorTab(tab){S.editorTab=tab;S.controlFolded=false;applyLayout();defaultHint();}
function showDoc(doc){S.docView=doc;applyLayout();}
function defaultHint(){const h=$('#edit-hint');h.classList.remove('attention');h.textContent=S.running?(S.paused?'主控已暂停；世界仍按顶部倍率推进。':'程序运行中；停止后可以编辑。'):S.editorTab==='refs'?'拖卡片经过「程序」页签可切换；双击方法快速加入。':S.pending?'把田地引用拖入参数槽，或点击选择。':S.docView==='lifecycle'?'把执行卡的「调用」放入 Start / Update。':'从对象窗口拖入方法 · 拖 ⋮⋮ 排序 · 点 ⋯ 编辑';}
function renderHUD(){
 $('#coins').textContent=`金币 ${S.coins}`;$('#wheat-total').textContent=`小麦 ${S.wheat}`;$('#carrot-total').textContent=`胡萝卜 ${S.carrot}`;
 const state=S.paused?'已暂停':S.running?'运行中':'已停止';$('#run-state').textContent=`${S.running?'●':'○'} ${state}`;$('#run-state').classList.toggle('running',S.running&&!S.paused);$('#run-state').classList.toggle('paused',S.paused);$('#folded-status').textContent=state;
 $('#run').disabled=S.running||!!S.modal;$('#stop').disabled=!S.running;$('#pause').disabled=!S.running;$('#pause').textContent=S.paused?'▶ 继续':'Ⅱ 暂停';$('#reset').disabled=!!S.modal;
 $('#folded-run').disabled=$('#run').disabled;$('#folded-stop').disabled=$('#stop').disabled;$('#folded-pause').disabled=$('#pause').disabled;$('#folded-pause').textContent=$('#pause').textContent;
 $('#folded-status').classList.toggle('running',S.running&&!S.paused);$('#folded-status').classList.toggle('paused',S.paused);
 $$('.speed').forEach(b=>{b.disabled=Number(b.dataset.speed)===S.speed;b.setAttribute('aria-pressed',Number(b.dataset.speed)===S.speed);});
 const secs=Math.floor(S.worldClock);$('#world-clock').textContent=`${String(Math.floor(secs/60)).padStart(2,'0')}:${String(secs%60).padStart(2,'0')}`;
 $('#clock-label').textContent=`主控时间 ${S.clock.toFixed(1)} 秒`;$('#start-count').textContent=`${S.starts} 次`;$('#update-count').textContent=`${S.updates} 次`;$('#pulse-start').textContent=S.starts;$('#pulse-update').textContent=S.updates;
 $('#jobs-started').textContent=S.jobStarts;$('#jobs-completed').textContent=S.jobEnds;$('#jobs-skipped').textContent=S.skips;
 $('.job-monitor').classList.toggle('busy',!!S.job);$('#job-state').textContent=S.paused?'作业已暂停':S.job?'无人机作业中':S.running?'无人机空闲':'等待触发';
 $('#job-detail').textContent=S.job?`${S.job.def.name} · 第 ${S.job.index+1} 步 · ${S.paused?'保留执行位置':S.waitReason}`:S.lastJob?`${S.lastJob} · 本次执行已结束`:'执行卡需要被调用，才会运行。';
 $('#work-status').textContent=S.job?`${S.paused?'暂停':'执行'} · 第 ${S.job.index+1} 步`:`作业完成 ${S.jobEnds} 次`;
 $('#locate-job').hidden=!S.job;$('#program-count').textContent=`${currentDef()?.rows.length||0} 个步骤`;
 $('#create-definition').disabled=S.running;$('#rename-definition').disabled=S.running||!currentDef();$('#delete-definition').disabled=S.running||!currentDef();
 $$('.add-trigger').forEach(b=>b.disabled=S.running);$('#migrate').disabled=S.running;$('#reference-count').textContent=S.bound?'3':'2';
}
function renderLibrary(){const d=currentDef();$('#definition-name').textContent=d?.name||'新建你的第一张执行卡';setHTML($('#definition-library'),S.defs.map(d=>`<div class="definition-entry${d.id===S.selectedDef&&S.docView==='definition'?' selected':''}"><button class="definition-open" data-open-def="${d.id}" title="编辑 ${esc(d.name)}"><span>ƒ</span><strong>${esc(d.name)}</strong></button><button class="call-handle" data-call="${d.id}" ${S.running?'disabled':''} title="拖到生命周期；点击选择调用位置">调用 ↗</button></div>`).join(''));applyLayout();}
function renderReferences(){
 setHTML($('#drone-references'),`<div class="reference${S.bound?' bound':' unbound'}${S.refSelected==='drone'?' selected':''}" data-receiver="0"><span class="ref-icon">✣</span><div class="ref-body"><button class="ref-name" data-ref-select="drone">无人机[0]</button><span class="ref-value">${S.bound?'已持有引用 · 可调用方法':'将场景或对象窗口中的无人机拖到这里'}</span></div><span class="ref-badge">${S.bound?'已连接':'空引用'}</span></div>`);
 setHTML($('#field-references'),[0,1].map(i=>{const p=S.plots[i];return `<div class="reference${S.refSelected===`field${i}`?' selected':''}" data-field="${i}"><span class="ref-icon">▧</span><div class="ref-body"><button class="ref-name" data-ref-select="field${i}">田地[${i}]</button><span class="ref-value">${p.crop?cropNames[p.crop]:'空地'} · ${p.phase==='ready'?'成熟':p.phase==='growing'?'生长中':'可播种'}</span></div><span class="ref-grip">⋮⋮</span></div>`;}).join(''));
}
function methodCards(){return `<div class="methods">${['move','harvest','plant','water','report'].map(k=>`<button class="method" data-method="${k}" ${!S.bound||S.running||S.pending?'disabled':''} title="${!S.bound?'先将无人机拖入主控引用列表':methodDescriptions[k]+'；可拖动或双击添加'}"><strong>${names[k]}<span class="method-args">(${k==='plant'?'作物':['move','water'].includes(k)?'田地':''})</span></strong><small>${shortMethodDescriptions[k]}</small><span class="grip">⋮⋮</span></button>`).join('')}</div>`;}
function fieldDetails(i){const p=S.plots[i],v=p.crop?cropRules[p.crop]:null;return `<div class="field-identity"><span class="entity-icon field">▧</span><div><h2>田地[${i}]</h2><p>${i===0?'一号田':'二号田'} · 静态对象</p></div><span class="entity-tag">只读状态</span></div><dl class="plot-properties"><div><dt>种植作物</dt><dd>${p.crop?cropNames[p.crop]:'无'}</dd></div><div><dt>当前状态</dt><dd>${p.phase==='ready'?'已经成熟':p.phase==='growing'?'正在生长':'等待播种'}</dd></div><div><dt>距离成熟</dt><dd>${Math.ceil(p.remaining)} 秒</dd></div><div><dt>单次产量</dt><dd>${v?v.yield:'—'}</dd></div></dl><div class="inspector-reference field-reference" data-field="${i}"><span>▧ 田地[${i}]</span><small>拖到方法的田地参数槽 ⋮⋮</small></div><p class="quiet-note">田地已由主控持有。移动、播种和收获由无人机完成。</p>`;}
function renderContext(){
 let left='';if(S.refSelected==='drone')left=`<div class="method-heading"><h3>无人机[0] 的方法</h3><span>${S.bound?'拖动使用':'等待绑定'}</span></div>${!S.bound?'<p class="binding-note">先持有无人机引用，再使用下面的方法。</p>':''}${methodCards()}`;
 else if(/^field[01]$/.test(S.refSelected))left=`<div class="method-heading"><h3>田地提供状态与引用</h3><button data-ref-select="drone">返回无人机方法 →</button></div><p class="quiet-note">将上方田地拖入移动方法的参数槽，或在农场中点选田地查看详情。</p><button class="inspect-reference" data-inspect="${S.refSelected}">打开对象详情 ↗</button>`;
 setHTML($('#context'),left);renderInspector();
}
function renderInspector(){
 if(!S.selected)return;const drone=S.selected==='drone',field=/^field[01]$/.test(S.selected);
 $('#inspector-title').textContent=drone?'无人机[0]':field?`田地[${S.selected.slice(-1)}]`:S.selected==='well'?'水井':'未开放田地';
 $('#inspector-program').hidden=!drone;$('#inspector-info').textContent=drone?'对象与方法':'对象信息';
 $$('[data-inspector-tab]').forEach(b=>b.setAttribute('aria-selected',b.dataset.inspectorTab===S.inspectorTab));
 let html='';if(drone&&S.inspectorTab==='program')html='<div class="future-program"><span>⌘</span><h2>无人机自己的程序</h2><p>自驱模式尚未开放。</p><p>未来可以在这里编写它自己的行为。</p><div><code>Start</code><code>Update</code><small>当前由主控中心调度</small></div></div>';
 else if(drone)html=`<div class="field-identity"><span class="entity-icon">✣</span><div><h2>无人机[0]</h2><p>${S.paused?'主控暂停':S.droneStatus} · ${S.location==null?'尚未到达田地':`田地[${S.location}]`}</p></div></div><div class="inspector-reference" data-scene-object="drone"><span>✣ 无人机[0]</span><small>${S.bound?'主控已持有 · 引用可复用':'拖到主控的持有列表 ⋮⋮'}</small></div><div class="connection-state${S.bound?' connected':''}">${S.bound?'● 已连接主控中心':'○ 尚未绑定主控中心'}</div>${!S.bound?'<p class="binding-note">可以查看方法；绑定引用后才能拖入主控程序。</p>':''}<div class="method-heading"><h3>可用方法</h3><span>${S.bound?'拖入程序 ←':'未绑定 · 已锁定'}</span></div>${methodCards()}<p class="quiet-note">${S.bound?'双击方法可快速加入当前执行卡。':'拖上方无人机引用到左侧持有列表。'}</p>`;
 else if(field)html=fieldDetails(Number(S.selected.slice(-1)));
 else html=`<div class="future-program"><span>${S.selected==='well'?'◉':'▧'}</span><h2>${S.selected==='well'?'水井':'第三块田地'}</h2><p>${S.selected==='well'?'当前浇水不消耗水量。':'尚未开放。'}</p></div>`;
 setHTML($('#inspector-content'),html);
}
function revealControl(){S.controlFolded=false;applyLayout();}
function selectObject(id){if(id==='control'){revealControl();return;}S.selected=id;S.inspectorTab='info';S.inspectorMinimized=false;renderContext();drawScene();applyLayout();}
function renderLesson(){$('#lesson-title').textContent=S.preset==='empty'?'第一步 · 持有对象引用':'双田作业 · 函数入门';$('#lesson-copy').textContent=S.preset==='empty'?'先把无人机拖入主控，再写下它的第一步。':'把重复步骤放进执行卡，交给主控安排时机。';}
function resize(){
 $('#game').classList.toggle('large-ui',S.zoomed);$('#zoom').textContent=S.zoomed?'标准字号':'放大界面';$('#scale-label').textContent='窗口可折叠 / 展开 · 世界与主控独立';
 const w=S.controlFolded?0:$('#control-window').getBoundingClientRect().width;$('#game').style.setProperty('--control-reserve',`${w+30}px`);
 const stage=$('#scene-stage'),scale=Math.max(.05,Math.min(stage.clientWidth/1550,stage.clientHeight/1000));$('#scene-world').style.transform=`translate(${-850*scale}px,${-550*scale}px) scale(${scale})`;$('#scene-world').style.setProperty('--scene-scale',scale);
}
function toggleProgramPause(){if(!S.running)return;S.paused=!S.paused;log(S.paused?'主控已暂停：保留执行位置，世界继续运行。':'主控继续执行，保持当前世界倍率。');renderHUD();renderContext();defaultHint();}
$('#pause').addEventListener('click',toggleProgramPause);
$('#folded-pause').addEventListener('click',toggleProgramPause);
$('#folded-run').addEventListener('click',()=>run({keepFolded:true}));
$('#folded-stop').addEventListener('click',()=>{stop();render();});
$$('[data-editor-tab]').forEach(b=>b.addEventListener('click',()=>showEditorTab(b.dataset.editorTab)));
$('#lifecycle-tab').addEventListener('click',()=>{showDoc('lifecycle');renderLibrary();});
$('#fold-control').addEventListener('click',()=>{S.controlFolded=true;applyLayout();});
$('#hide-control').addEventListener('click',()=>{S.controlFolded=true;applyLayout();});
$('#reopen-control').addEventListener('click',revealControl);
$('#expand-control').addEventListener('click',()=>{S.controlExpanded=!S.controlExpanded;applyLayout();});
$('#narrow-control').addEventListener('click',()=>{S.controlExpanded=false;S.controlWidth=S.controlWidth==='430px'?'':'430px';applyLayout();});
$('#minimize-inspector').addEventListener('click',()=>{S.inspectorMinimized=!S.inspectorMinimized;applyLayout();});
$('#expand-inspector').addEventListener('click',()=>{S.inspectorMinimized=false;$('#inspector-window').classList.toggle('wide');applyLayout();});
document.addEventListener('click',e=>{const t=e.target.closest('button');if(!t||t.disabled)return;if(t.dataset.refSelect){S.refSelected=t.dataset.refSelect;renderReferences();renderContext();}if(t.dataset.inspectorTab){S.inspectorTab=t.dataset.inspectorTab;renderInspector();}});
function dragAcrossTabs(target,payload){const editor=target?.closest('[data-editor-tab]'),doc=target?.closest('#lifecycle-tab');if(editor&&S.editorTab!==editor.dataset.editorTab){if(editor.dataset.editorTab==='program'&&payload.kind==='call')S.docView='lifecycle';showEditorTab(editor.dataset.editorTab);}if(doc&&S.docView!=='lifecycle')showDoc('lifecycle');}
let sizing=null;$('#control-resize').addEventListener('pointerdown',e=>{e.preventDefault();sizing={x:e.clientX,w:$('#control-window').getBoundingClientRect().width};e.target.setPointerCapture(e.pointerId);});$('#control-resize').addEventListener('pointermove',e=>{if(!sizing)return;S.controlExpanded=false;S.controlWidth=`${Math.min(Math.max(430,sizing.w+e.clientX-sizing.x),$('#game').clientWidth-350)}px`;applyLayout();});$('#control-resize').addEventListener('pointerup',()=>{sizing=null;});$('#control-resize').addEventListener('pointercancel',()=>{sizing=null;});
function setLogExpanded(expanded){
 $('#log-panel').classList.toggle('expanded',expanded);$('#log-list').hidden=!expanded;$('.log-window-controls').hidden=!expanded;
 $('#toggle-log').setAttribute('aria-expanded',String(expanded));$('#toggle-log').title=expanded?'收起日志窗口':'展开日志窗口';$('.log-arrow').textContent=expanded?'⌄':'↗';
 if(expanded){if(!S.logs.length)$('#log-list').innerHTML='<div class="log-empty">还没有运行记录。启动主控后，在这里查看执行结果。</div>';$('#log-list').scrollTop=$('#log-list').scrollHeight;}
}
$('#close-log').addEventListener('click',()=>setLogExpanded(false));
$('#minimize-log').addEventListener('click',()=>setLogExpanded(false));
