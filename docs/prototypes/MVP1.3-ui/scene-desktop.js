// Reused scene and object presentation; no Unity connection.
const methodDescriptions = {move:'先到达指定田地，再做下一步',harvest:'收获脚下已经成熟的作物',plant:'在脚下的空地种下作物',water:'让选中的田地保持湿润',report:'把无人机的当前状态写入日志'};
const shortMethodDescriptions = {move:'抵达目标田地',harvest:'收获当前田地',plant:'播种当前田地',water:'湿润目标田地',report:'查看无人机状态'};

// Simplified orthographic scene, using the authored object positions and palette.
const project = (x, y, z) => [860 + (x - z) * 72, 770 - (x + z) * 36 - y * 80];
const point = p => p.join(',');
const poly = (p, fill, extra = '') => `<polygon points="${p.map(point).join(' ')}" fill="${fill}" ${extra}/>`;
function cube(x, y, z, w, h, d, top, left, right) {
  const a = project(x - w / 2, y + h, z - d / 2), b = project(x + w / 2, y + h, z - d / 2), c = project(x + w / 2, y + h, z + d / 2), e = project(x - w / 2, y + h, z + d / 2);
  const low = p => [p[0], p[1] + h * 80];
  return poly([e, a, low(a), low(e)], left) + poly([a, b, low(b), low(a)], right) + poly([a, b, c, e], top);
}
function groundRect(x, z, w, d, fill, extra = '') {
  return poly([[x-w/2,z-d/2],[x+w/2,z-d/2],[x+w/2,z+d/2],[x-w/2,z+d/2]].map(([a,b])=>project(a,.02,b)),fill,extra);
}
function drawScene() {
  let svg = groundRect(.1, -.15, 10.4, 10.4, '#557346', 'opacity=".20" transform="translate(12 26)"');
  svg += cube(0, -.15, 0, 10, .15, 10, 'url(#grass)', '#5a7e43', '#63874b');
  for (let i = 0; i < 95; i++) {
    const x = ((i * 37) % 97) / 10 - 4.8, z = ((i * 19) % 91) / 9.4 - 4.8;
    const [sx, sy] = project(x, .01, z);
    svg += `<path d="M${sx} ${sy}l4 -3m-1 4l5 -2" stroke="#537f42" opacity=".3" stroke-width="2"/>`;
  }
  // Back fence then crop plots, ordered from back to front.
  svg += cube(0,.26,4.85,9.7,.13,.12,'#8d6436','#60441f','#755326');
  svg += cube(4.85,.26,0,.12,.13,9.7,'#8d6436','#60441f','#755326');
  const objects = [
    { id: 'field1', x: 2, z: 2 }, { id: 'field0', x: -2, z: 2 },
    { id: 'field2', x: 0, z: .4 }, { id: 'well', x: 3, z: -3 }, { id: 'control', x: -3, z: -3 },
  ];
  for (const obj of objects) {
    const { x,z,id } = obj;
    if (id.startsWith('field') && id !== 'field2') {
      const p = S.plots[Number(id.slice(-1))];
      svg += cube(x,0,z,1,.1,1,p.wet?'#392516':'#60321a','#482517','#522b18');
      if (S.selected === id) svg += groundRect(x,z,1.2,1.2,'none','stroke="#f5ff59" stroke-width="3"');
      if (p.phase !== 'empty') for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) {
        const [cx,cy] = project(x+a*.28,.1,z+b*.28);
        const mature = p.phase === 'ready', h = mature ? 28 : 12, fill = p.crop === 'wheat' ? '#ffb21f' : '#ff570f';
        svg += `<rect x="${cx-5}" y="${cy-h}" width="10" height="${h}" rx="5" fill="${mature?fill:'#3f823b'}"/><path d="M${cx-8} ${cy-h+2}l8 -4 8 4-8 3z" fill="#267f27"/>`;
      }
    } else if (id === 'field2') {
      svg += cube(x,0,z,1,.1,1,'#818d96','#616d79','#737e89');
      svg += cube(x,.14,z,.42,.42,.22,'#f8c344','#c99426','#e0ab31');
      const [lx,ly] = project(x,.64,z); svg += `<path d="M${lx-8} ${ly+7}v-9a8 8 0 0116 0v9" stroke="#26353d" fill="none" stroke-width="6"/>`;
    } else if (id === 'well') {
      const [wx,wy] = project(x,.6,z);
      svg += `<path d="M${wx-53} ${wy}v34a53 25 0 00106 0v-34" fill="#74818b"/><ellipse cx="${wx}" cy="${wy}" rx="53" ry="26" fill="#98a4aa"/><ellipse cx="${wx}" cy="${wy}" rx="36" ry="18" fill="#1ab0db"/><path d="M${wx-20} ${wy-2}q20 -10 34 0" fill="none" stroke="#92dce5" stroke-width="3"/>`;
    } else {
      svg += groundRect(x+.12,z-.1,1.6,1.5,'#385432','opacity=".18" transform="translate(8 10)"');
      svg += cube(x,0,z,1.4,1.3,1.2,'#d2e0d4','#9cad9f','#b7caba');
      svg += cube(x,1.3,z,1.55,.15,1.35,'#327deb','#1d53aa','#2669cc');
      svg += cube(x+.4,1.43,z+.2,.07,.56,.07,'#374852','#26363e','#30404a');
      const [ax,ay] = project(x+.4,2,z+.2); svg += `<circle cx="${ax}" cy="${ay}" r="7" fill="#efbe50"/>`;
    }
  }
  for (const [x,z] of [[-4.85,-4.85],[-4.85,4.85],[4.85,-4.85],[4.85,4.85]]) svg += cube(x,0,z,.18,.64,.18,'#a17744','#674921','#805a2d');
  svg += cube(0,.26,-4.85,9.7,.13,.12,'#a17744','#674921','#805a2d');
  svg += cube(-4.85,.26,0,.12,.13,9.7,'#a17744','#674921','#805a2d');
  const [dx,dy] = project(...S.drone), [shx,shy] = project(S.drone[0],0,S.drone[2]);
  svg += `<ellipse cx="${shx}" cy="${shy}" rx="39" ry="17" fill="#2f4b2d" opacity=".22"/>`;
  if (S.selected === 'drone') svg += `<ellipse cx="${shx}" cy="${shy}" rx="57" ry="28" fill="none" stroke="#f5ff59" stroke-width="3"/>`;
  svg += `<rect x="${dx-53}" y="${dy-9}" width="106" height="9" fill="#263840"/><ellipse cx="${dx-46}" cy="${dy-11}" rx="27" ry="8" fill="#3b4c52"/><ellipse cx="${dx+46}" cy="${dy-11}" rx="27" ry="8" fill="#3b4c52"/><ellipse cx="${dx}" cy="${dy-8}" rx="24" ry="16" fill="#176bee"/><ellipse cx="${dx}" cy="${dy-13}" rx="23" ry="13" fill="#398aff"/><circle cx="${dx}" cy="${dy-36}" r="6" fill="#60c858"/>`;
  $('#world').innerHTML = svg;
  const controls = [
    {id:'field0',p:project(-2,.7,2),title:`田地[0] · ${S.plots[0].crop?cropNames[S.plots[0].crop]:'空地'}`,w:150,h:100},
    {id:'field1',p:project(2,.7,2),title:`田地[1] · ${S.plots[1].crop?cropNames[S.plots[1].crop]:'空地'}`,w:150,h:100},
    {id:'field2',p:project(0,.75,.4),title:'第三块田 · 尚未开放',w:100,h:85},
    {id:'control',p:project(-3,2.1,-3),title:'主控中心',w:200,h:200},
    {id:'well',p:project(3,1.1,-3),title:'水井 · 当前浇水不消耗水量',w:130,h:110},
    {id:'drone',p:[dx,dy-30],title:'无人机[0]',w:150,h:80},
  ];
  const sceneNames={field0:'一号田',field1:'二号田',field2:'尚未开放',control:'主控中心',well:'水井',drone:'无人机[0]'};
  $('#scene-controls').innerHTML = controls.map(o => `<button class="scene-object${S.selected===o.id?' selected':''}${o.id==='field2'?' locked':''}" data-inspect="${o.id}" data-scene-object="${o.id}" aria-label="场景 ${o.title}" draggable="${!S.running&&(o.id==='drone'||o.id==='field0'||o.id==='field1')}" style="left:${o.p[0]-o.w/2}px;top:${o.p[1]-260}px;width:${o.w}px;height:${o.h}px"><span>${sceneNames[o.id]}</span></button>`).join('');
}

