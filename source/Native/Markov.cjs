// Offline, optional. Use a local copy of the pinned Markov SOLIDWORKS narration files.
const fs=require('fs'),crypto=require('crypto'),path=require('path'),p=process.argv[2];
const rev='a8b90f4a75c7dc01ccd177aad177aca11573e137';
const files=fs.readdirSync(p).filter(x=>/^[0-9a-f-]{36}(\.json)?$/.test(x)).sort().map(f=>path.join(p,f.endsWith('.json')?f:f+'/narration.json'));
const ids=new Map(fs.readFileSync(path.join(__dirname,'obj','commands.txt'),'utf8').trim().split(/\r?\n/).map(s=>s.split(' ')).map(([i,t])=>[t.replace(/^swCommands_/,''),Number(i)]));
const labels=[
    ['Smart Dimension'],
    ['Extruded Cut'],
    ['Extruded Boss/Base'],
    ['Hole Wizard'],
    ['Trim Entities'],
    ['Offset Entities'],
    ['Convert Entities'],
    ['Mirror Entities'],
    ['Sketch Fillet'],
    ['Sketch Chamfer'],
    ['Linear Pattern'],
    ['Circular Pattern'],
    ['Linear Sketch Pattern'],
    ['Circular Sketch Pattern'],
    ['Revolved Boss/Base'],
    ['Revolved Cut'],
    ['Lofted Boss/Base'],
    ['Swept Boss/Base'],
    ['Zoom to Fit','ZoomToFit'],
    ['Mass Properties'],
    ['Center Rectangle','CentreRectangle'],
    ['Tangent Arc'],
    ['3 Point Arc','3PointArc'],
    ['Fully Define Sketch'],
    ['Insert Components'],
    ['Move Component'],
    ['Rotate Component'],
    ['Interference Detection'],
    ['Linear Component Pattern','Component_Pattern_Linear'],
    ['Circular Component Pattern','Component_Pattern_Circular'],
    ['Exploded View'],
    ['Projected View'],
    ['Detail View'],
    ['Center Mark'],
    ['Hole Callout'],
    ['Bill of Materials','BillOfMaterials'],
    ['Auto Balloon'],
    ['3D Sketch'],
    ['Sketch Picture'],
    ['Fit Spline'],
    ['Straight Slot','SketchSlot_Line']
];
const normalize=s=>' '+s.toLowerCase().replace(/[^a-z0-9]+/g,' ').trim()+' ';
const all=files.map(f=>JSON.parse(fs.readFileSync(f,'utf8')).annotations);
const hash=crypto.createHash('sha256');
for(const annotations of all)hash.update(JSON.stringify(annotations)+'\n');
if(hash.digest('hex')!=='0f5ded1b6115cbb6fc1bd761c15d16638898f229fb7122bd2c63a9cd6e3d47b4')
    throw Error('Expected the original SOLIDWORKS narrations from Markov revision '+rev);
const tasks=all.map(t=>t.filter(a=>/^solidworks$/i.test(a.app)).map(a=>normalize(a.action)));
const index=new Set([...fs.readFileSync(path.join(__dirname,'Index.cs'),'utf8').matchAll(/\[\]\{(.*?)\}/g)].flatMap(m=>m[1].split(',').map(Number)));
for(let m of fs.readFileSync(path.join(__dirname,'..','Catalog.cs'),'utf8').matchAll(/C\.swCommands_(\w+)/g))index.add(ids.get(m[1]));
console.log({tasks:tasks.length,uniqueHashes:new Set(all.map(t=>crypto.createHash('sha256').update(JSON.stringify(t)).digest('hex'))).size,annotated:tasks.filter(t=>t.length).length,actions:tasks.flat().length,all:all.flat().length});
const rows=labels.map(([name,key])=>{
    let symbol=key||name.replace(/[ /]/g,''),id=ids.get(symbol);
    if(!index.has(id)||!Number.isInteger(id))throw Error(name);
    const term=normalize(name);
    const cue=new RegExp(' (?:activated|chose|clicked|invoked|launched|opened|picked|selected|started|used|switched to)(?: on)?(?: the)?'+term+'(?!(?:drop down|dropdown|menu|flyout|arrow|list|options) )');
    const strong=tasks.map(t=>t.filter(a=>cue.test(a)).length);
    return {id,cueTasks:strong.filter(n=>n>0).length,cueActions:strong.reduce((x,y)=>x+y,0)};
}).sort((a,b)=>b.cueTasks-a.cueTasks||a.id-b.id);

if(files.length!==114||rows.length!==41||tasks.flat().length!==31091||new Set(rows.map(r=>r.id)).size!==41)throw Error('Data mismatch');
const content=['# Markov AI - CAD-1K Open v2 (SOLIDWORKS subset) - CC BY-NC 4.0',
 '# https://creativecommons.org/licenses/by-nc/4.0/',
 '# https://huggingface.co/datasets/markov-ai/cad-1000-hours/tree/'+rev+'/solidworks',
 '# Adapted: 41 phrase matches on action narrations, filtered by verb. These counts are estimates.',
 'id,tasks,cues',...rows.map(x=>[x.id,x.cueTasks,x.cueActions].join(','))];
fs.writeFileSync(path.join(__dirname,'obj','Markov.csv'),content.join('\n')+'\n');
