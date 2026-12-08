/* SHOHIN Trend Intelligence Brain
 * Analyzes only metrics supplied by an authorized source or entered by the user.
 * Scores are comparative editorial signals, never a promise of virality.
 */
(function(root){
  const TAXONOMY=[
    {id:'wealth-business',name:'Бизнес и богатство',keywords:['wealth','business','money','entrepreneur','startup','company','luxury','finance','инвести','бизнес','деньг','богат','предприним','компан','финанс','роскош']},
    {id:'technology',name:'Технологии и будущее',keywords:['technology','artificial intelligence','ai','robot','invention','innovation','future','tech','технолог','искусственный интеллект','робот','изобрет','инновац','будущ']},
    {id:'human-stories',name:'Люди и истории успеха',keywords:['success story','motivation','discipline','overcame','inspiring','kindness','family','hero','успех','мотивац','дисциплин','преодол','вдохнов','добр','семь','геро']},
    {id:'world-discovery',name:'Удивительный мир',keywords:['travel','hidden place','nature','wildlife','animal','village','discovery','необычн','путеше','природ','животн','деревн','открыти','удивительн','мест']},
    {id:'science-history',name:'Наука, история и открытия',keywords:['science','history','space','archaeology','experiment','ancient','наук','истор','космос','археолог','эксперимент','древн']},
    {id:'world-economy',name:'Экономика и мировые события',keywords:['economy','market','industry','infrastructure','global','energy','эконом','рынок','отрасл','инфраструктур','миров','энерг']},
    {id:'skills-craft',name:'Навыки, мастерство и производство',keywords:['craft','process','how it is made','factory','skill',' мастер','ремесл','производств','фабрик','как делают','создан']},
    {id:'curiosity',name:'Факты, загадки и необычные явления',keywords:['mystery','strange','unbelievable','facts','record','phenomenon','загад','стран','невероят','факт','рекорд','явлен']}
  ];
  const clamp=(n,min=0,max=1)=>Math.max(min,Math.min(max,n));
  const metric=v=>{if(v===null||v===undefined||String(v).trim()==='')return null;const n=Number(String(v).replace(/[, ]/g,''));return Number.isFinite(n)&&n>=0?n:null;};
  const num=v=>metric(v)??0;
  function parseCsv(text){
    const rows=[];let row=[],cell='',quoted=false;
    const source=String(text||'').replace(/^\uFEFF/,'');
    for(let i=0;i<source.length;i++){const c=source[i];if(quoted){if(c==='"'&&source[i+1]==='"'){cell+='"';i++;}else if(c==='"')quoted=false;else cell+=c;}else if(c==='"')quoted=true;else if(c===','){row.push(cell);cell='';}else if(c==='\n'){row.push(cell);rows.push(row);row=[];cell='';}else if(c!=='\r')cell+=c;}
    if(cell.length||row.length){row.push(cell);rows.push(row);}
    if(rows.length<2)return [];
    const headers=rows.shift().map(h=>String(h||'').trim().toLowerCase().replace(/[\s_-]+/g,''));
    const aliases={account:['account','username','handle','profile','profileusername'],caption:['caption','title','description','text','postcaption'],url:['permalink','url','posturl','link'],followers:['followers','followerscount','followercount','accountfollowers'],views:['views','viewcount','plays','videoviews','totalviews'],likes:['likes','likecount'],comments:['comments','commentscount','commentcount'],shares:['shares','sharecount','reposts'],saves:['saves','saved','savecount'],durationSeconds:['duration','durationseconds','videoduration'],averageWatchSeconds:['averagewatchtime','averagewatchseconds','avgwatchtime','averagesecondswatched'],publishedAt:['timestamp','date','publisheddate','createdat']};
    const index={};for(const [field,names] of Object.entries(aliases))index[field]=headers.findIndex(h=>names.includes(h));
    return rows.filter(r=>r.some(v=>String(v||'').trim())).map(r=>{const out={};for(const [field,i] of Object.entries(index)){if(i<0)continue;const v=String(r[i]??'').trim();if(!v)continue;out[field]=['followers','views','likes','comments','shares','saves','durationSeconds','averageWatchSeconds'].includes(field)?metric(v):v;}return out;}).filter(x=>x.caption||x.url||x.views!==undefined||x.likes!==undefined);
  }
  function importCsv(text,account=''){
    return parseCsv(text).map(p=>({...p,account:p.account||account,source:'CSV import',dataOrigin:'user-provided-export',importedAt:new Date().toISOString()}));
  }
  function classifyTopic(text){
    const s=String(text||'').toLowerCase();
    const scores=TAXONOMY.map(t=>({id:t.id,name:t.name,score:t.keywords.reduce((a,k)=>a+(s.includes(k)?1:0),0)})).filter(x=>x.score>0).sort((a,b)=>b.score-a.score);
    return scores.slice(0,3);
  }
  function analyzePost(post){
    const followers=metric(post.followers),views=metric(post.views),likes=metric(post.likes),comments=metric(post.comments),shares=metric(post.shares),saves=metric(post.saves),duration=metric(post.durationSeconds),watch=metric(post.averageWatchSeconds);
    const interactions=[likes,comments,shares,saves].some(v=>v!==null)?[likes,comments,shares,saves].reduce((s,v)=>s+(v??0),0):null;
    const reachRate=followers!==null&&followers>0&&views!==null?views/followers:null;
    const interactionRate=views!==null&&views>0&&interactions!==null?interactions/views:null;
    const shareRate=views!==null&&views>0&&shares!==null?shares/views:null,saveRate=views!==null&&views>0&&saves!==null?saves/views:null,commentRate=views!==null&&views>0&&comments!==null?comments/views:null;
    const retention=watch!==null&&duration!==null&&duration>0?clamp(watch/duration):null;
    const signals={reach:reachRate===null?null:clamp(Math.log1p(reachRate)/Math.log(11)),engagement:interactionRate===null?null:clamp(interactionRate/.12),shares:shareRate===null?null:clamp(shareRate/.025),saves:saveRate===null?null:clamp(saveRate/.04),retention};
    const weights={reach:.25,engagement:.25,shares:.20,saves:.15,retention:.15};let weight=0,total=0;
    for(const [k,w] of Object.entries(weights)){if(signals[k]!==null){weight+=w;total+=signals[k]*w;}}
    const score=weight?Math.round(100*total/weight):null;
    const text=[post.caption,post.title,post.hashtags].filter(Boolean).join(' ');
    const present=[followers,views,likes,comments,shares,saves,duration,watch].filter(v=>v!==null).length;
    return {score,topic:classifyTopic(text),metrics:{reachRate,interactionRate,shareRate,saveRate,commentRate,retention},signals,dataCompleteness:present/8,limitations:['Показатели доступны не для каждого чужого аккаунта.','Сравнивайте публикации похожего возраста, формата и размера аудитории.','Пустое значение означает «нет данных», а не ноль.'],dataOrigin:post.dataOrigin||'manual-entry'};
  }
  function analyzeAccount(posts){
    const analyzed=(posts||[]).map(p=>({...p,analysis:analyzePost(p)}));
    const valid=analyzed.filter(p=>p.analysis.score!==null);
    const avg=key=>{const a=valid.map(p=>p.analysis.metrics[key]).filter(v=>v!=null);return a.length?a.reduce((s,v)=>s+v,0)/a.length:null;};
    const topics={};valid.forEach(p=>p.analysis.topic.forEach(t=>{topics[t.id]??={...t,posts:0,totalScore:0};topics[t.id].posts++;topics[t.id].totalScore+=p.analysis.score;}));
    const topTopics=Object.values(topics).map(t=>({...t,averageScore:Math.round(t.totalScore/t.posts)})).sort((a,b)=>b.averageScore-a.averageScore||b.posts-a.posts);
    return {posts:analyzed,analyzedCount:valid.length,averageScore:valid.length?Math.round(valid.reduce((s,p)=>s+p.analysis.score,0)/valid.length):null,averages:{reachRate:avg('reachRate'),interactionRate:avg('interactionRate'),shareRate:avg('shareRate'),saveRate:avg('saveRate'),retention:avg('retention')},topTopics};
  }
  function buildResearchPlan(topic,limit=30){
    const chosen=classifyTopic(topic);const primary=chosen[0];
    const topicName=primary?.name||String(topic||'Свободное исследование');
    return {topic:topicName,topicId:primary?.id||'custom',directions:chosen.map(x=>x.name),queries:[String(topic||'').trim(),topicName,'untold story '+String(topic||'').trim(),'small creator '+String(topic||'').trim(),'unexpected discovery '+String(topic||'').trim()].filter(Boolean).slice(0,5),targetCount:Math.max(5,Math.min(200,num(limit)||30)),selectionCriteria:['Необычная или полезная история','Сильное начало и понятный сюжет','Реакция аудитории выше сопоставимого уровня','Достаточная визуальная выразительность','Права на переработку подтверждены отдельно']};
  }
  function feedbackAdjustment(current,feedback){
    const next={...(current||{})};const id=String(feedback?.topicId||'');if(!id)return next;
    const old=Number(next[id]||0);next[id]=Math.max(-10,Math.min(10,old+(feedback.liked?1:-1)));return next;
  }
  root.SHOHINTrendBrain={TAXONOMY,classifyTopic,analyzePost,analyzeAccount,buildResearchPlan,feedbackAdjustment,parseCsv,importCsv};
})(typeof window!=='undefined'?window:globalThis);
