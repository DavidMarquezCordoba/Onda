#!/bin/bash
set -eu
umask 077
if [ "$(/usr/bin/uname -m)" != x86_64 ] || [ "$(/usr/sbin/sysctl -n sysctl.proc_translated 2>/dev/null || echo 0)" = 1 ]; then
 echo "Esta versión requiere un Mac Intel de 64 bits."; exit 1
fi
version=$(/usr/bin/sw_vers -productVersion)
major=$(echo "$version" | /usr/bin/cut -d. -f1)
minor=$(echo "$version" | /usr/bin/cut -d. -f2)
if [ "$major" -lt 10 ] || { [ "$major" -eq 10 ] && [ "$minor" -lt 15 ]; }; then
 echo "Este Mac tiene macOS $version. El descargador requiere macOS Catalina 10.15 o posterior."; exit 1
fi
echo "Mac Intel detectado con macOS $version."
target="$HOME/Applications/Onda.app"
/bin/mkdir -p "$HOME/Applications"
if [ -e "$target" ]; then
 echo "Ya existe Onda.app. Cierra la aplicación y mueve la copia anterior a la Papelera antes de instalar."; exit 1
fi
work=$(/usr/bin/mktemp -d "$HOME/Applications/.Onda.XXXXXXXX")
trap '/bin/rm -f "$work/Onda.js"; /bin/rmdir "$work" 2>/dev/null || true' EXIT
/bin/cat > "$work/Onda.js" <<'ONDA_SCRIPT'
ObjC.import('Cocoa')
var app = Application.currentApplication()
app.includeStandardAdditions = true
var home=ObjC.unwrap($.NSHomeDirectory()), root=home+'/Library/Application Support/OndaAudioIntel'
var fm=$.NSFileManager.defaultManager, dest=home+'/Music', mode=0, temp, busy, info, last=''
function quote(v){return "'"+String(v).replace(/'/g,"'\\''")+"'"}
function sh(args){return app.doShellScript(args.map(quote).join(' '))}
function read(p){return ObjC.unwrap($.NSString.stringWithContentsOfFileEncodingError(p,$.NSUTF8StringEncoding,null))||''}
function exists(p){return !!fm.fileExistsAtPath(p)}
function save(){ $(JSON.stringify({dest:dest,mode:mode})).writeToFileAtomicallyEncodingError(root+'/config.json',true,$.NSUTF8StringEncoding,null) }
function video(v){
 var m=v.trim().match(/^https?:\/\/(?:(?:www\.)?youtu\.be\/|(?:(?:www|music|m)\.)?youtube\.com\/(?:(?:shorts|embed|live)\/|watch\?(?:[^#&]*&)*v=))([a-zA-Z0-9_-]{11})(?:[?&#/]|$)/i)
 return m?'https://www.youtube.com/watch?v='+m[1]:''
}
function fmt(m){var a='bestaudio[ext=m4a]',b='bestaudio[acodec^=opus]';return [a+'/'+b,a,b,b+'/'+a][m]}
function label(view,s,y){
 var f=$.NSTextField.labelWithString(s);f.frame=$.NSMakeRect(0,y,430,20);f.lineBreakMode=5;view.addSubview(f);return f
}
function panel(title,body,buttons){
 var a=$.NSAlert.alloc.init;a.messageText=title;a.informativeText=body
 buttons.forEach(function(s){a.addButtonWithTitle(s)});return a
}
function notice(msg){panel('Onda',String(msg),['Aceptar']).runModal}
function choose(folder){
 var p=$.NSOpenPanel.openPanel;p.canChooseDirectories=folder;p.canChooseFiles=!folder;p.canCreateDirectories=folder
 p.prompt=folder?'Usar carpeta':'Convertir a MP3'
 if(!folder)p.allowedFileTypes=$(['opus','webm','ogg'])
 if(Number(p.runModal)!==1)return ''
 return ObjC.unwrap(p.URL.path)
}
function progress(){
 busy=$.NSWindow.alloc.initWithContentRectStyleMaskBackingDefer($.NSMakeRect(0,0,470,104),3,2,false)
 busy.releasedWhenClosed=false;busy.title='Onda  ·  Cierra para cancelar'
 info=label(busy.contentView,'Preparando…',58);info.frame=$.NSMakeRect(20,58,430,24)
 var bar=$.NSProgressIndicator.alloc.initWithFrame($.NSMakeRect(20,24,430,20))
 bar.indeterminate=true;busy.contentView.addSubview(bar);bar.startAnimation(null)
 busy.center;busy.makeKeyAndOrderFront(null)
}
function task(args,title){
 info.stringValue=title
 var log=temp+'/log', p=$.NSTask.alloc.init
 sh(['/usr/bin/touch',log])
 var h=$.NSFileHandle.fileHandleForWritingAtPath(log);h.truncateFileAtOffset(0)
 p.launchPath=args[0];p.arguments=$(args.slice(1));p.standardOutput=h;p.standardError=h;p.standardInput=$.NSFileHandle.fileHandleWithNullDevice
 try{
  p.launch
  while(p.isRunning){
   $.NSRunLoop.currentRunLoop.runUntilDate($.NSDate.dateWithTimeIntervalSinceNow(0.15))
   if(!busy.isVisible){p.terminate;p.waitUntilExit;throw Error('Operación cancelada.')}
   var m=read(log).slice(-600).match(/(\d{1,3}\.\d+)%[^\n]*\n?$/)
   if(m)info.stringValue=title+'  '+m[1]+' %'
  }
  p.waitUntilExit
 }finally{h.closeFile}
 var out=read(log)
 if(Number(p.terminationStatus)!==0)throw Error(out.trim().slice(-460)||title+' · Error')
 return out
}
function get(url,file,title){
 task(['/usr/bin/curl','-fsSL','--proto','=https','--proto-redir','=https','--connect-timeout','20','--max-time','420','--retry','1','-o',file,url],title)
}
function check(file,hash){
 if(!/^[a-f0-9]{64}$/i.test(hash)||sh(['/usr/bin/shasum','-a','256',file]).split(/\s+/)[0].toLowerCase()!==hash.toLowerCase())throw Error('No se pudo verificar el componente.')
}
function tool(name,force){
 var dst=root+'/'+name
 if(!force&&exists(dst))return dst
 var file=temp+'/asset',sum=temp+'/hash',title='Instalando '+name+'…',url,hash
 if(name==='ffmpeg'){
  get('https://api.github.com/repos/eugeneware/ffmpeg-static/releases/tags/b6.1.1',sum,title)
  var meta=JSON.parse(read(sum)).assets.filter(function(a){return a.name==='ffmpeg-darwin-x64'})[0]
  if(!meta||!/^sha256:[a-f0-9]{64}$/i.test(meta.digest))throw Error('No se pudo verificar FFmpeg para Intel.')
  get('https://github.com/eugeneware/ffmpeg-static/releases/download/b6.1.1/ffmpeg-darwin-x64',file,title)
  check(file,meta.digest.slice(7))
 }else{
  var den=name==='deno', asset=den?'deno-x86_64-apple-darwin.zip':'yt-dlp_macos'
  url='https://github.com/'+(den?'denoland/deno':'yt-dlp/yt-dlp')+'/releases/latest/download/'
  get(url+(den?asset+'.sha256sum':'SHA2-256SUMS'),sum,title)
  var line=den?read(sum).trim():read(sum).split('\n').filter(function(s){return /\s\*?yt-dlp_macos\s*$/.test(s)})[0]
  if(!line)throw Error('No se encontró la suma de verificación de '+name)
  get(url+asset,file,title);check(file,line.split(/\s+/)[0])
  if(den){sh(['/usr/bin/unzip','-oq',file,'deno','-d',temp]);file=temp+'/deno'}
 }
 sh(['/bin/chmod','755',file]);sh(['/bin/mv','-f',file,dst]);return dst
}
function unique(base,ext){
 var s=base+ext,i=2
 while(exists(s)){s=base+' ('+(i++)+')'+ext}
 return s
}
function audio(link,local){
 var src=local,name,mp3=!!local||mode===3
 if(!src){
  var yt=tool('yt-dlp'),runtime=[]
  try{
   var deno=tool('deno')
   task([deno,'--version'],'Comprobando Deno…')
   runtime=['--js-runtimes','deno:'+deno]
  }catch(err){
   if(!busy.isVisible)throw err
   busy.orderOut(null)
   if(Number(panel('Deno no está disponible','Algunos vídeos requieren este componente. '+String(err.message).slice(-180),['Probar sin Deno','Cancelar']).runModal)!==1000)throw Error('Operación cancelada.')
   busy.makeKeyAndOrderFront(null)
  }
  function fetch(m){
   var out=task([yt,'--ignore-config','--no-playlist','--newline','--progress','--no-simulate','--print','after_move:ONDA:%(filepath)s'].concat(runtime).concat(['-f',fmt(m),'-P',temp,'-o','%(title).90s [%(id)s].%(ext)s','--',link]),'Descargando audio…')
   var lines=out.split('\n').filter(function(l){return l.indexOf('ONDA:')===0})
   return lines.length?lines.pop().slice(5):''
  }
  try{src=fetch(mode)}catch(e){if(mode!==0||!/403|format|fragment|unavailable|404/i.test(String(e)))throw e;src=fetch(2)}
  if(src.indexOf(temp+'/')!==0||src.slice(temp.length+1).indexOf('/')>=0||!/\.(webm|opus|ogg|m4a)$/i.test(src)||!exists(src))throw Error('No se encontró la pista de audio.')
 }
 name=src.split('/').pop().replace(/\.[^.]+$/,'')
 var ext=mp3?'.mp3':/\.m4a$/i.test(src)?'.m4a':'.opus',result=src
 if(mp3||/\.webm$|\.ogg$/i.test(src)){
  result=temp+'/out'+ext
  task([tool('ffmpeg'),'-nostdin','-v','error','-n','-i',src,'-map','0:a:0','-vn'].concat(mp3?['-c:a','libmp3lame','-q:a','0']:['-c:a','copy']).concat([result]),mp3?'Convirtiendo a MP3…':'Guardando Opus…')
 }
 var file=unique(dest+'/'+name,ext)
 if(!fm.moveItemAtPathToPathError(result,file,null))throw Error('No se pudo guardar el audio. Comprueba los permisos y el espacio disponible.')
 return file
}
function run(){
 $.NSApplication.sharedApplication.activateIgnoringOtherApps(true)
 sh(['/bin/mkdir','-p',root])
 try{var cfg=JSON.parse(read(root+'/config.json'));dest=cfg.dest;mode=cfg.mode}catch(e){}
 var raw=''
 while(true){
  var a=panel('Onda  ·  Audio','YouTube    /    Intel x64    ·    1.1.1',['Descargar','Convertir Opus a MP3','Cambiar carpeta','Pegar enlace','Actualizar componentes','Salir'])
  var v=$.NSView.alloc.initWithFrame($.NSMakeRect(0,0,430,178))
  label(v,'Enlace de YouTube',155)
  var field=$.NSTextField.alloc.initWithFrame($.NSMakeRect(0,121,430,28))
  field.placeholderString='https://youtu.be/…';field.stringValue=raw;v.addSubview(field)
  var pop=$.NSPopUpButton.alloc.initWithFramePullsDown($.NSMakeRect(0,83,430,30),false)
  pop.addItemsWithTitles($(['Automático · M4A u Opus','M4A','Opus','MP3']));pop.selectItemAtIndex(mode);v.addSubview(pop)
  label(v,'Carpeta de destino',55);label(v,dest,32)
  var text='Desarrollado por @davidcormavideo',credit=label(v,text,1)
  credit.selectable=true;credit.editable=false;credit.allowsEditingTextAttributes=true
  var rich=$.NSMutableAttributedString.alloc.initWithString(text),range=$.NSMakeRange(0,text.length)
  rich.addAttributeValueRange($.NSLinkAttributeName,$.NSURL.URLWithString('https://www.instagram.com/davidcormavideo/'),range)
  rich.addAttributeValueRange($.NSFontAttributeName,$.NSFont.systemFontOfSize(12),range)
  credit.attributedStringValue=rich;credit.alignment=2;credit.toolTip='Abrir Instagram'
  a.accessoryView=v;a.window.initialFirstResponder=field
  var action=Number(a.runModal)-1000;raw=ObjC.unwrap(field.stringValue);mode=Number(pop.indexOfSelectedItem);save()
  if(action<0||action>=5)return
  if(action===3){try{raw=ObjC.unwrap($.NSPasteboard.generalPasteboard.stringForType($.NSPasteboardTypeString))||''}catch(e){raw=''}continue}
  if(action===4)action=3
  try{
   if(action===2){var dir=choose(true);if(dir){dest=dir;save()}continue}
   var local='',url=video(raw)
   if(action===0&&!url){notice('Pega el enlace de un vídeo concreto de YouTube.');continue}
   if(action===1){local=choose(false);if(!local)continue}
   if(action!==3&&!exists(dest)){notice('Selecciona una carpeta disponible.');continue}
   temp=sh(['/usr/bin/mktemp','-d',root+'/trabajo.XXXXXXXX'])
   try{
    progress()
    if(action===3){tool('yt-dlp',true);tool('deno',true);tool('ffmpeg',true)}
    else last=audio(url,local)
   }finally{if(busy)busy.orderOut(null);fm.removeItemAtPathError(temp,null)}
   if(action===3){notice('Componentes actualizados.');continue}
   raw=''
   var done=Number(panel('Audio guardado',last.split('/').pop(),['Abrir canción','Mostrar en Finder','Continuar']).runModal)
   if(done===1000)sh(['/usr/bin/open',last])
   if(done===1001)sh(['/usr/bin/open','-R',last])
  }catch(e){notice(e.message||String(e))}
 }
}

ONDA_SCRIPT
echo "Creando Onda en la carpeta Aplicaciones de tu usuario…"
/usr/bin/osacompile -l JavaScript -o "$work/Onda.app" "$work/Onda.js"
/bin/mv "$work/Onda.app" "$target"
echo "Onda instalada en $target"
/usr/bin/open "$target"

