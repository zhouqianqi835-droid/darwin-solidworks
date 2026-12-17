'use strict';
const {execFileSync, spawnSync} = require('node:child_process');
const {createInterface} = require('node:readline/promises');
const {stdin, stdout} = require('node:process');
const root = require('node:path').resolve(__dirname, '..');
function git(...args) {
  return execFileSync('git',args,{cwd:root,encoding:'utf8',windowsHide:true}).trim();
}
function parseRemote(s) {
  const m=/^https:\/\/github\.com\/([a-z0-9][a-z0-9-]{0,38})\/([a-z0-9_.-]+)\/?$/i.exec(s.trim());
  if(!m) throw Error('Use the HTTPS URL of your new GitHub repository.');
  const name=m[2].replace(/\.git$/i,'');
  if(!name || /^\.+$/.test(name)) throw Error('Invalid repository name.');
  return 'https://github.com/'+m[1]+'/'+name+'.git';
}
async function main(){
  if(git('branch','--show-current')!=='main') throw Error('Switch to the main branch first.');
  const files=git('ls-tree','-r','--name-only','HEAD').split('\n');
  const allowed=/^(?:\.gitignore|\.gitattributes|Example-synthetic\.csv|[^/]+\.md|CITATION\.cff|Connect GitHub\.cmd|source\/(?:Native\/)?[\w-]+\.(?:cs|ps1|cjs|wxs))$/;
  if(files.some(f=>!['Darwin-guide.png','Darwin-layout.png'].includes(f)&&!allowed.test(f)))throw Error('Unexpected committed files. Review them before publishing manually.');
  console.log('Source files in the current commit\n'+files.join('\n'));
  console.log('\nHistory to publish\n'+git('log','--format=%h %s','main'));
  if(process.argv[2]==='--check'){
    if(parseRemote('https://github.com/example/darwin.git')!=='https://github.com/example/darwin.git') throw Error('URL validation failed');
    for(const bad of ['https://github.com.example.org/a/b','https://user:pass@github.com/user/test','file:///path','https://github.com/abc/..']){
      let accepted=false;try{parseRemote(bad);accepted=true;}catch{}
      if(accepted)throw Error('Unsafe URL accepted');
    }
    console.log('Local checks passed. No network access.');return;
  }
  const q=createInterface({input:stdin,output:stdout});
  try{
    const existing=git('remote').split('\n').includes('origin');
    if(!existing){
      console.log('\nCreate a private, empty repository named darwin-solidworks.\nLeave README, .gitignore and license unselected.\nhttps://github.com/new');
      const open=await q.question('Open GitHub in your browser? [Y/n] ');
      if(!/^n/i.test(open))spawnSync('explorer.exe',['https://github.com/new'],{windowsHide:true});
    }
    const url=parseRemote(existing?git('remote','get-url','origin'):await q.question('Paste the new repository HTTPS URL (no passwords or tokens): '));
    if(existing&&parseRemote(git('remote','get-url','--push','origin'))!==url)throw Error('Remote push address differs. Check your Git settings.');
    console.log('\nTarget: '+url+'\nCheck in GitHub that the repository is PRIVATE. This tool cannot verify its visibility.\nGit will ask you to sign in if needed. Only committed history will be sent.');
    if((await q.question('Type PUSH to continue, or press Enter to stop: ')).trim()!=='PUSH')return;
    if(git('ls-remote',url).length)throw Error('The remote already has references. Use a new, empty repository.');
    if(!existing)git('remote','add','origin',url);
    execFileSync('git',['push','--set-upstream','origin','main'],{cwd:root,stdio:'inherit'});
    if(git('ls-remote',url,'refs/heads/main').split(/\s/)[0]!==git('rev-parse','HEAD'))throw Error('Remote verification failed.');
    console.log('Verified main on GitHub at '+url.slice(0,-4));
  } finally {q.close();}
}
main().catch(e=>{console.error(e.message);process.exitCode=1;});
