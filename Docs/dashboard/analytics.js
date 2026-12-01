(function(root){
'use strict';
const levels=[['Tutorial','Tutorial'],['Level_03','Level 1 · Entry breach'],['Level_02','Level 2 · Hunted'],['Level_03_Warehouse','Level 3 · Warehouse'],['Level_04_Gold','Level 4 · Engineer & vault']];
const numeric=v=>typeof v==='number'&&Number.isFinite(v)&&v>=0;
const mean=a=>a.length?a.reduce((s,v)=>s+v,0)/a.length:null;
const median=a=>{if(!a.length)return null;const x=[...a].sort((a,b)=>a-b),m=x.length>>1;return x.length%2?x[m]:(x[m-1]+x[m])/2;};
const rate=(n,d)=>d?n/d*100:null;
const label=s=>(levels.find(x=>x[0]===s)||[])[1]||(s==='Level_01'?'Legacy Level_01':s||'Unknown scene');
function val(f){if(!f)return null;if('stringValue'in f)return f.stringValue;if('integerValue'in f)return Number(f.integerValue);if('doubleValue'in f)return f.doubleValue;if('booleanValue'in f)return f.booleanValue;if('timestampValue'in f)return f.timestampValue;if(f.arrayValue)return(f.arrayValue.values||[]).map(val);if(f.mapValue)return Object.fromEntries(Object.entries(f.mapValue.fields||{}).map(([k,v])=>[k,val(v)]));return null;}
function parse(doc){return{...Object.fromEntries(Object.entries(doc.fields||{}).map(([k,v])=>[k,val(v)])),_id:doc.name||''};}
const context=r=>String(r.captureContext||'unknown').toLowerCase();
const build=r=>r.buildId||r.buildCommit||r.buildVersion||'unversioned';
function select(rows,f={},kind='timings'){
 const seen=new Set(),quality={total:rows.length,unknownContext:0,excluded:0,duplicates:0};
 const kept=rows.filter(r=>{
  if(!levels.some(x=>x[0]===r.levelName)&&!(f.legacy&&r.levelName==='Level_01')){quality.excluded++;return false;}
  if(['automated','editor','test'].includes(context(r))&&!f.tests){quality.excluded++;return false;}
  const date=kind==='timings'?r.startedUtc:r.timestamp;const day=typeof date==='string'&&Number.isFinite(Date.parse(date))?date.slice(0,10):'';
  if((f.from&&(!day||day<f.from))||(f.to&&(!day||day>f.to))||(f.level&&r.levelName!==f.level)||(f.build&&build(r)!==f.build)){quality.excluded++;return false;}
  if(kind==='timings'&&(!numeric(r.elapsedSeconds)||!['Completed','Died','Failed','Abandoned','InProgress'].includes(r.outcome))){quality.excluded++;return false;}
  const key=kind==='timings'?(r.attemptId||r._id):r._id;
  if(key&&seen.has(key)){quality.duplicates++;return false;}if(key)seen.add(key);
  if(context(r)==='unknown')quality.unknownContext++;return true;
 });return{rows:kept,quality};
}
function summarize(sessions,timings){
 const complete=timings.filter(t=>t.outcome==='Completed');
 const usable=sessions.filter(s=>Number.isInteger(s.possessionCount)&&s.possessionCount>=0&&Number.isInteger(s.forcedEjectCount)&&s.forcedEjectCount>=0&&s.forcedEjectCount<=s.possessionCount);
 const poss=usable.reduce((a,s)=>a+s.possessionCount,0),forced=usable.reduce((a,s)=>a+s.forcedEjectCount,0);
 const times=complete.map(t=>t.elapsedSeconds).filter(numeric);
 return{attempts:timings.length,completed:complete.length,completionRate:rate(complete.length,timings.length),medianTime:median(times),meanTime:mean(times),timeN:times.length,firstPossession:mean(timings.map(t=>t.firstPossessionSeconds).filter(numeric)),firstN:timings.filter(t=>numeric(t.firstPossessionSeconds)).length,deaths:timings.filter(t=>t.outcome==='Died').length,forced,possessions:poss,forcedRate:rate(forced,poss),sessionN:usable.length,invalidSessions:sessions.length-usable.length,attemptsPerCompletion:complete.length?timings.length/complete.length:null};
}
function hosts(sessions){return['Guard','Heavy','Engineer'].map(name=>{const p=sessions.flatMap(s=>Array.isArray(s.possessions)?s.possessions:[]).filter(p=>p.enemyType===name&&numeric(p.duration));return{name,n:p.length,average:mean(p.map(p=>p.duration))};});}
function objectives(timings){const groups=new Map();for(const t of timings){const seen=new Set();for(const o of(Array.isArray(t.objectives)?t.objectives:[])){if(!o.completed||!numeric(o.durationSeconds))continue;const name=o.objectName||o.eventType||'Unnamed event',key=JSON.stringify([t.levelName,o.eventType||'Event',name]);if(seen.has(key))continue;seen.add(key);if(!groups.has(key))groups.set(key,{level:t.levelName,name,event:o.eventType||'Event',durations:[],n:0});const g=groups.get(key);g.n++;g.durations.push(o.durationSeconds);}}
 return[...groups.values()].map(g=>({...g,median:median(g.durations),eligible:timings.filter(t=>t.levelName===g.level).length})).sort((a,b)=>(b.median||0)-(a.median||0));}
function csv(rows,keys){const cell=v=>'"'+String(v??'').replace(/^[=+@\-\t\r]/,'\'$&').replace(/"/g,'""')+'"';return[keys.map(cell).join(','),...rows.map(r=>keys.map(k=>cell(r[k])).join(','))].join('\r\n');}
const api={levels,numeric,mean,median,rate,label,val,parse,context,build,select,summarize,hosts,objectives,csv};root.PossessionAnalytics=api;if(typeof module!=='undefined')module.exports=api;
})(typeof globalThis!=='undefined'?globalThis:this);
