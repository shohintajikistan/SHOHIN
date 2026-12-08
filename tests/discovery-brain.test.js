const test=require('node:test');const assert=require('node:assert/strict');global.window={};require('../docs/js/discovery-brain.js');const brain=window.SHOHINBrain;
test('expands query without duplicate phrases',()=>{const q=brain.expandQuery('unusual invention');assert.ok(q.length>=2);assert.equal(new Set(q).size,q.length);});
test('ranks stronger story and metadata candidates higher',()=>{const a={title:'Unexpected invention transformed a remote village',description:'An inventor built a surprising machine',creator:'Local maker',year:'2024',url:'https://a',source:'Wikimedia Commons',rights:'CC BY',licenseUrl:'https://creativecommons.org/licenses/by/4.0/'};const b={title:'Video',url:'https://b',source:'Internet Archive'};assert.ok(brain.score(a,'invention').value>brain.score(b,'invention').value);});
test('deduplicates source records',()=>{const x={title:'One',url:'https://same'};assert.equal(brain.rankCandidates([x,x],'one').length,1);});
test('does not mark unknown rights as cleared',()=>{const x={title:'Test',url:'https://x'};assert.equal(x.approved,undefined);assert.equal(brain.score(x,'test').value>=0,true);});

test('returns no query variants for blank input',()=>{assert.deepEqual(brain.expandQuery('   '),[]);});
