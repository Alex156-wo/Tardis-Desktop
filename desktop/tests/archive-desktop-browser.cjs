'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),http=require('node:http'),{execFileSync}=require('node:child_process');
const {chromium}=require('playwright');
const source=fs.readFileSync('desktop/scene/index.html');
const legacy=process.env.TARDIS_OLD_SOURCE?fs.readFileSync(process.env.TARDIS_OLD_SOURCE):execFileSync('git',['show','8e1fe55ee5057e847d5c6160fd109035d374d83b:desktop/scene/index.html']);
const v080=process.env.TARDIS_GUIDE_SOURCE?fs.readFileSync(process.env.TARDIS_GUIDE_SOURCE):execFileSync('git',['show','7102575d7bb3b23beff6326d88b0baf46302205a:desktop/scene/index.html']);
const primaryKey='tardis.desktop.archive.v1',copyKey='tardis.desktop.archive.recovered.v1',pickKey='tardis.desktop.archive.selected.v1';
const appRoot='desktop/out';
fs.mkdirSync(appRoot,{recursive:true});
const server=http.createServer((req,res)=>{const name=req.url.split('?')[0];res.setHeader('Content-Type','text/html; charset=utf-8');res.end(name==='/legacy'?legacy:name==='/v080'?v080:source)});
const waitServer=new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
let browser;
(async()=>{
 await waitServer;const url='http://127.0.0.1:'+server.address().port;
 browser=await chromium.launch({headless:true,executablePath:process.env.LOCAL_CHROMIUM});
 const standalone=await browser.newContext({viewport:{width:1440,height:900},reducedMotion:'reduce'});
 const guide=await standalone.newPage();const external=[];guide.on('request',r=>{if(!r.url().startsWith('file:'))external.push(r.url())});
 await guide.goto('file://'+path.resolve('desktop/scene/index.html'));
 await guide.getByRole('button',{name:'关闭指南'}).waitFor();
 await guide.getByRole('button',{name:'关闭指南'}).click();
 assert.equal(await guide.locator('#quickGuide').isVisible(),false);
 await guide.reload();assert.equal(await guide.locator('#quickGuide').isVisible(),false);
 assert.equal(await guide.locator('#desktopControls button').count(),1);
 const keyboardArchive=guide.locator('#desktopControls button');await keyboardArchive.focus();await guide.keyboard.press('Enter');
 await guide.locator('#archive.open').waitFor();
 assert.deepEqual((await guide.locator('#archiveNav .archiveMain button').allTextContents()).map(x=>x.replace(/ \(\d+\)$/,'')),['Journeys','Signals','Keepsakes','Options']);
 assert.equal(await guide.locator('#navSignals').isVisible(),false);
 assert.equal(await guide.locator('#archiveExtras').isVisible(),false);
 await guide.screenshot({path:path.join(appRoot,'TARDIS-Desktop-0.8.2-Quiet-Layout.png'),animations:'disabled'});
 await guide.getByRole('button',{name:'Options'}).click();
 assert.equal(await guide.locator('#archiveExtras').isVisible(),true);
 await guide.getByRole('button',{name:'Local routine'}).click();
 assert.equal(await guide.locator('#navOptions').isVisible(),true);
 await guide.getByRole('button',{name:'Journeys',exact:true}).click();
 await guide.getByRole('button',{name:'Star map'}).click();
 await guide.getByRole('button',{name:'Gallifrey',exact:true}).first().click();
 await guide.getByRole('button',{name:'Travel here'}).click();
 assert.equal(await guide.evaluate(()=>worlds[world][0]),'Gallifrey');
 assert.equal(await guide.evaluate(()=>lessMotion()),true);
 await guide.evaluate(()=>wallpaper.setPaused(true));
 assert.equal(await guide.evaluate(()=>canRender()||raf!==0||renderTimer!==0),false);
 await guide.evaluate(()=>{wallpaper.setPaused(false);Object.defineProperty(document,'hidden',{configurable:true,value:true});document.dispatchEvent(new Event('visibilitychange'))});
 assert.equal(await guide.evaluate(()=>canRender()||raf!==0||renderTimer!==0),false);
 assert.deepEqual(external,[]);
 const narrow=await standalone.newPage();
 await narrow.setViewportSize({width:360,height:440});
 await narrow.addInitScript(()=>{window.__TARDIS_NATIVE_HOST=true;window.__TARDIS_ARCHIVE_ONLY=true});
 await narrow.goto('file://'+path.resolve('desktop/scene/index.html'));
 const title=await narrow.evaluate(()=>{
  const i=worlds.findIndex(w=>w[0]==='Bad Wolf Bay'),m=locationEvent(i);
  m.body=m.body+'\n\n'+m.body.repeat(10);
  archiveState.mail=[m];
  wallpaper.archive(true);selectArchiveTab('mail');
  return m.title;
 });
 await narrow.getByRole('button',{name:title,exact:false}).click();
 await narrow.getByRole('heading',{name:title,exact:true}).waitFor();
 await narrow.evaluate(()=>document.fonts.ready);
 const glyphs=await narrow.evaluate(()=>Array.from(document.fonts).filter(f=>f.status==='loaded').map(f=>f.family).join(' '));
 for(const face of ['TARDIS Archive Serif Latin','TARDIS Archive Sans Latin','TARDIS Archive Serif SC'])assert.ok(glyphs.includes(face),glyphs);
 assert.equal(await narrow.locator('#archiveText').evaluate(d=>d.scrollHeight>d.clientHeight&&d.clientHeight>=128&&d.scrollWidth<=d.clientWidth+1),true);
 assert.equal(await narrow.locator('.archiveMain').evaluate(d=>d.scrollWidth<=d.clientWidth+1),true);
 await narrow.locator('#archiveText').evaluate(d=>d.scrollTop=d.scrollHeight);
 assert.ok(await narrow.locator('#archiveText').evaluate(d=>d.scrollTop>0));
 await narrow.locator('#archiveText').evaluate(d=>d.scrollTop=0);
 await narrow.screenshot({path:path.join(appRoot,'TARDIS-Desktop-0.8.2-Narrow-reading.png'),animations:'disabled'});
 await narrow.keyboard.press('Escape');
 assert.equal(await narrow.locator('#archive').isVisible(),false);
 await standalone.close();

 for(const flavor of ['windows','macos']){
  const context=await browser.newContext({viewport:{width:1440,height:900},reducedMotion:'reduce'});
  const main=await context.newPage();
  // Use the app's original saved-state format and profile on both simulated hosts.
  await main.addInitScript(()=>{window.__TARDIS_NATIVE_HOST=true});
  await main.goto(url+(flavor==='windows'?'/legacy':'/v080'));
  await main.evaluate(()=>{
   archiveState.wishes.push({day:'2025-01-01',at:1735689600000,text:'Private test wish'});
   archiveState.items.dust=6;archiveState.companion.routine.greetings=false;archiveState.companion.routine.random=false;
   queueSignal({kind:'work',sender:'River Song',title:'Before the update',body:'Fixture only.'},null,Date.now());saveArchive();
  });
  await main.goto(url+'/app');
  assert.equal(await main.evaluate(()=>archiveState.items.dust),6);
  const child=await context.newPage();
  let pick={ok:false,cancelled:true},downloaded=null,reloads=0;
  await child.exposeBinding('sendBackupHost',async (_,message)=>{
   const raw=message.replace(/^backup:/,''),a=JSON.parse(raw);
   let result=a.op==='pick'?pick:await main.evaluate(v=>wallpaper.backupCommand(v),raw);
   if(a.op==='export'&&result.ok){downloaded=result.text;result={ok:true,message:'Backup exported.'}}
   if(a.op==='switch'&&result.switching){
    await main.evaluate(()=>wallpaper.reloadBackupSlot()).catch(()=>{});
    await main.waitForLoadState('load');
    await main.waitForFunction(expected=>typeof usingRecovery!=='undefined'&&usingRecovery===expected,a.recovered,{timeout:12000});
    reloads++;
    // A real host closes and reopens Archive. Reloading the child gives a fresh console.
    await child.reload();return;
   }
   await child.evaluate(data=>wallpaper.resolveBackup(data),result);
  });
  await child.addInitScript(f=>{
   window.__TARDIS_NATIVE_HOST=true;window.__TARDIS_ARCHIVE_ONLY=true;
   if(f==='windows'){window.chrome={...window.chrome,webview:{postMessage:raw=>{void window.sendBackupHost(raw)}}}}
   else {window.webkit={messageHandlers:{archiveBackup:{postMessage:raw=>{void window.sendBackupHost(raw)}}}}}
  },flavor);
  const open=async()=>{await child.getByRole('button',{name:'Archive copies',exact:true}).click();await child.getByRole('button',{name:'Download this archive'}).waitFor()};
  await child.goto(url+'/app?archive');
  await open();await child.getByRole('button',{name:'Download this archive'}).click();
  await child.getByText('Backup exported.',{exact:true}).waitFor();
  const original=await main.evaluate(k=>localStorage.getItem(k),primaryKey);
  assert.ok(downloaded&&JSON.parse(downloaded).archive.wishes.some(w=>w.text==='Private test wish'));
  let packet=JSON.parse(downloaded);packet.archive.wishes[0].text='Recovered test wish';
  let tampered=JSON.parse(downloaded);tampered.archive.mail=[{at:3,sender:'Test',body:9}];
  assert.equal(await main.evaluate(q=>wallpaper.backupCommand(JSON.stringify({op:'save',packet:q})).ok,tampered),false);
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),copyKey),null);
  await child.getByRole('button',{name:'Preview a backup file'}).click();
  await child.getByText('Cancelled. Nothing was changed.',{exact:true}).waitFor();
  pick={ok:true,fileText:'{malformed'};
  await child.getByRole('button',{name:'Preview a backup file'}).click();
  await child.getByText(/could not be read as a TARDIS backup/).waitFor();
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),primaryKey),original);
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),copyKey),null);
  pick={ok:true,fileText:JSON.stringify(packet)};
  await child.getByRole('button',{name:'Preview a backup file'}).click();
  await child.getByText('Preview only. No archive has been changed.',{exact:true}).waitFor();
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),copyKey),null);
  if(flavor==='windows')await child.screenshot({path:path.join(appRoot,'TARDIS-Desktop-0.8.2-Archive-preview.png')});
  await child.getByRole('button',{name:'Cancel preview'}).click();
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),copyKey),null);
  await child.getByRole('button',{name:'Preview a backup file'}).click();
  await child.getByRole('button',{name:'Save as separate copy'}).click();
  await child.getByRole('button',{name:'Open recovered copy'}).waitFor();
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),primaryKey),original);
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),pickKey),null);
  const copied=await main.evaluate(k=>localStorage.getItem(k),copyKey);
  assert.equal(await main.evaluate(q=>wallpaper.backupCommand(JSON.stringify({op:'save',packet:q})).ok,packet),false);
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),copyKey),copied);
  await child.getByRole('button',{name:'Open recovered copy'}).click();
  await child.getByRole('button',{name:'Archive copies',exact:true}).waitFor();
  assert.equal(reloads,1);assert.equal(await main.evaluate(()=>usingRecovery),true);
  assert.equal(await main.evaluate(()=>archiveState.wishes[0].text),'Recovered test wish');
  assert.equal(await main.evaluate(k=>localStorage.getItem(k),primaryKey),original);
  await open();await child.getByRole('button',{name:'Return to original archive'}).click();
  await child.getByRole('button',{name:'Archive copies',exact:true}).waitFor();
  assert.equal(reloads,2);assert.equal(await main.evaluate(()=>usingRecovery),false);
  assert.equal(await main.evaluate(()=>archiveState.wishes[0].text),'Private test wish');
  await context.close();
 }
 console.log('PASS Chromium file launch: first guide, clean close, desktop groups, 24-station route, 360×440 letter scrolling, actual embedded font loads, reduce motion, simulated in-page hidden/pause and no external requests.');
 console.log('PASS both bridge contracts with actual old app formats: export, cancellation, corrupt input, preview, separate copy, duplicate rejection, switch and return. Native file dialogs and OS behaviour not simulated.');
})().catch(e=>{console.error(e);process.exitCode=1}).finally(async()=>{if(browser)await browser.close();server.close();});
