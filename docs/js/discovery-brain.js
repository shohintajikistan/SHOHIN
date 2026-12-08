/* SHOHIN Discovery Brain — transparent editorial ranking, not a virality predictor. */
(function(root){
  const STOP=new Set(['the','and','for','with','from','into','about','that','this','video','videos','про','для','как','что','это','или','где','когда','the','a','an']);
  const EXPANSIONS=[
    [/village|деревн|село/i,['remote village daily life','isolated community traditions','life in a small village']],
    [/invention|изобрет|устройств/i,['unusual invention prototype','independent inventor project','unexpected engineering solution']],
    [/nature|природ|животн|animal/i,['rare wildlife behavior','nature documentary moment','unexpected animal behavior']],
    [/travel|путеше|место|place/i,['hidden places off the beaten path','local life unexplored destination','unusual travel discovery']],
    [/artist|худож|музык|music/i,['street artist performance','unknown independent artist','unexpected live performance']],
    [/history|истори|археолог/i,['forgotten history discovery','historical archive footage','untold local history']],
    [/science|наук|космос|space/i,['surprising science experiment','research discovery explained','space science footage']],
    [/business|бизнес|предприним/i,['small business origin story','unusual business idea in action','independent entrepreneur story']]
  ];
  function tokens(s){return (String(s||'').toLowerCase().match(/[\p{L}\p{N}]{3,}/gu)||[]).filter(t=>!STOP.has(t));}
  function expandQuery(query){
    const q=String(query||'').trim().slice(0,180);if(!q)return [];
    const out=[q];for(const [re,terms] of EXPANSIONS){if(re.test(q)){for(const t of terms)out.push(t);break;}}
    const words=tokens(q);if(words.length>2)out.push(words.slice(0,5).join(' '));
    return [...new Set(out)].slice(0,4);
  }
  function score(item,query){
    const title=String(item.title||''),desc=String(item.description||''),creator=String(item.creator||'');
    const text=(title+' '+desc).toLowerCase(),qTokens=tokens(query),matched=qTokens.filter(t=>text.includes(t));
    const relevance=qTokens.length?Math.min(1,matched.length/qTokens.length):0;
    const hookWords=/unexpected|unusual|rare|hidden|forgotten|first ever|secret|surprising|incredible|discovered|remote|mysterious|необыч|редк|тайн|забы|удив|невероят|открыли|нашли/i;
    const narrativeWords=/because|before|after|then|finally|journey|transformed|survived|built|created| спас|построил|создал|история|путь|выжил|преврат/i;
    const specificity=Math.min(1,(tokens(title).length/8));
    const hook=hookWords.test(title+' '+desc)?1:0.15;
    const narrative=narrativeWords.test(title+' '+desc)?1:0.2;
    const metadata=(title?0.45:0)+(desc?0.25:0)+(creator?0.15:0)+(item.year?0.1:0)+(item.url?0.05:0);
    const source=String(item.source||'');
    const sourceTrust=/Wikimedia Commons/i.test(source)?0.9:/Internet Archive/i.test(source)?0.82:0.65;
    const rights=String(item.rights||'').toLowerCase();
    const rightsScore=item.licenseUrl?(/nd|no.?derivatives/.test(rights)?0.15:/nc|non.?commercial/.test(rights)?0.55:0.9):0.1;
    const total=100*(0.30*relevance+0.18*hook+0.16*narrative+0.12*specificity+0.12*metadata+0.07*sourceTrust+0.05*rightsScore);
    const reasons=[];if(relevance>=0.35)reasons.push('совпадает с темой');if(hook>=0.8)reasons.push('есть необычный крючок');if(narrative>=0.8)reasons.push('есть признаки истории');if(metadata>=0.75)reasons.push('хорошие метаданные');if(item.licenseUrl)reasons.push('есть ссылка на лицензию');
    return {value:Math.round(total),reasons};
  }
  function rankCandidates(items,query){
    const seen=new Set(),unique=[];
    for(const raw of items||[]){const item={...raw};const key=String(item.url||item.mediaUrl||item.title||'').toLowerCase();if(!key||seen.has(key))continue;seen.add(key);const s=score(item,query);item.brainScore=s.value;item.brainReasons=s.reasons;unique.push(item);}
    return unique.sort((a,b)=>b.brainScore-a.brainScore).slice(0,60);
  }
  root.SHOHINBrain={expandQuery,rankCandidates,score};
})(window);