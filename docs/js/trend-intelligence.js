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
  const num=v=>{const n=Number(v);return Number.isFinite(n)&&n>=0?n:0;};
  function classifyTopic(text){
    const s=String(text||'').toLowerCase();
    const scores=TAXONOMY.map(t=>({id:t.id,name:t.name,score:t.keywords.reduce((a,k)=>a+(s.includes(k)?1:0),0)})).filter(x=>x.score>0).sort((a,b)=>b.score-a.score);
    return scores.slice(0,3);
  }
  function analyzePost(post){
    const followers=num(post.followers),views=num(post.views),likes=num(post.likes),comments=num(post.comments),shares=num(post.shares),saves=num(post.saves);
    const interactions=likes+comments+shares+saves;
    const reachRate=followers?views/followers:null;
    const interactionRate=views?interactions/views:null;
    const shareRate=views?shares/views:null,saveRate=views?saves/views:null,commentRate=views?comments/views:null;
    const retention=post.averageWatchSeconds!=null&&num(post.durationSeconds)>0?clamp(num(post.averageWatchSeconds)/num(post.durationSeconds)):null;
    const reachSignal=reachRate==null?0.35:clamp(Math.log1p(reachRate)/Math.log(11));
    const engagementSignal=interactionRate==null?0.25:clamp(interactionRate/0.12);
    const shareSignal=shareRate==null?0.2:clamp(shareRate/0.025);
    const saveSignal=saveRate==null?0.2:clamp(saveRate/0.04);
    const retentionSignal=retention==null?0.25:retention;
    const score=Math.round(100*(.25*reachSignal+.25*engagementSignal+.20*shareSignal+.15*saveSignal+.15*retentionSignal));
    const text=[post.caption,post.title,post.hashtags].filter(Boolean).join(' ');
    return {score,topic:classifyTopic(text),metrics:{reachRate,interactionRate,shareRate,saveRate,commentRate,retention},signals:{reach:reachSignal,engagement:engagementSignal,shares:shareSignal,saves:saveSignal,retention:retentionSignal},dataCompleteness:[followers>0,views>0,likes+comments+shares+saves>0,post.durationSeconds>0,post.averageWatchSeconds!=null].filter(Boolean).length/5,limitations:['Показатели не подтверждают причинно-следственную связь.','Сравнивайте ролики одинакового формата, возраста публикации и аудитории.','Недоступные метрики не считаются нулём.']};
  }
  function analyzeAccount(posts){
    const analyzed=(posts||[]).map(p=>({...p,analysis:analyzePost(p)}));
    const valid=analyzed.filter(p=>p.analysis.dataCompleteness>=.4);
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
  root.SHOHINTrendBrain={TAXONOMY,classifyTopic,analyzePost,analyzeAccount,buildResearchPlan,feedbackAdjustment};
})(typeof window!=='undefined'?window:globalThis);
