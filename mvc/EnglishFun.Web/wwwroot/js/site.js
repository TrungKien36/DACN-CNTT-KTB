'use strict';
document.querySelectorAll('[data-confirm]').forEach(form=>form.addEventListener('submit',event=>{if(!confirm(form.dataset.confirm))event.preventDefault();}));
document.querySelectorAll('[data-speak]').forEach(button=>button.addEventListener('click',()=>{if(!('speechSynthesis' in window)){alert('Trình duyệt chưa hỗ trợ phát âm.');return;}speechSynthesis.cancel();const speech=new SpeechSynthesisUtterance(button.dataset.speak||'');speech.lang='en-US';speech.rate=.85;speechSynthesis.speak(speech);}));
window.addEventListener('pagehide',()=>{if('speechSynthesis' in window)speechSynthesis.cancel();});
document.querySelectorAll('[data-exercise="matching"]').forEach(form=>form.addEventListener('submit',()=>{const map={};form.querySelectorAll('[data-match-key]').forEach(select=>{map[select.dataset.matchKey]=select.value;});form.elements.Answer.value=JSON.stringify(map);}));
document.querySelectorAll('[data-exercise="order"]').forEach(form=>{
 const answer=form.querySelector('[data-word-answer]');const bank=form.querySelector('.word-bank');
 form.querySelectorAll('[data-word]').forEach(button=>button.addEventListener('click',()=>{(button.parentNode===bank?answer:bank).appendChild(button);form.elements.Answer.value=JSON.stringify([...answer.querySelectorAll('[data-word]')].map(item=>item.dataset.word));}));
});
const text=document.querySelector('textarea[name="Text"]');const counter=document.querySelector('[data-word-count]');
if(text&&counter){const count=()=>{counter.textContent=(text.value.trim()?text.value.trim().split(/\s+/).length:0)+' từ · '+text.value.length+'/10000 ký tự';};text.addEventListener('input',count);count();}
document.querySelectorAll('[data-audio-form]').forEach(form=>{
 const start=form.querySelector('[data-record]'),stop=form.querySelector('[data-stop]'),reset=form.querySelector('[data-reset]'),upload=form.querySelector('[data-upload]'),status=form.querySelector('[data-audio-status]'),result=form.querySelector('[data-audio-result]'),canvas=form.querySelector('canvas');
 let generation=0,stream,recorder,audioContext,frame,timer,blob,acquiring=false;
 function release(){stream?.getTracks().forEach(track=>track.stop());stream=null;if(frame)cancelAnimationFrame(frame);frame=null;if(timer)clearInterval(timer);timer=null;audioContext?.close().catch(()=>{});audioContext=null;}
 function discard(){generation++;acquiring=false;if(recorder){recorder.onstop=null;recorder.ondataavailable=null;if(recorder.state!=='inactive')recorder.stop();}recorder=null;release();blob=null;start.disabled=false;stop.disabled=true;upload.disabled=true;result.textContent='';canvas.getContext('2d')?.clearRect(0,0,canvas.width,canvas.height);}
 function finish(){if(recorder?.state==='recording')recorder.stop();release();stop.disabled=true;start.disabled=false;}
 start.addEventListener('click',async()=>{
  if(acquiring||recorder?.state==='recording')return;discard();acquiring=true;start.disabled=true;status.textContent='Đang chờ quyền dùng micro…';const request=++generation;
  try{
   if(!navigator.mediaDevices?.getUserMedia||!window.MediaRecorder)throw Error('Trình duyệt chưa hỗ trợ ghi âm. Hãy dùng ô văn bản.');
   const obtained=await navigator.mediaDevices.getUserMedia({audio:true});if(request!==generation){obtained.getTracks().forEach(track=>track.stop());return;}stream=obtained;
   audioContext=new AudioContext();const analyser=audioContext.createAnalyser();analyser.fftSize=256;audioContext.createMediaStreamSource(stream).connect(analyser);const buffer=new Uint8Array(analyser.frequencyBinCount);const ctx=canvas.getContext('2d');
   const draw=()=>{if(request!==generation)return;analyser.getByteFrequencyData(buffer);ctx.clearRect(0,0,canvas.width,canvas.height);ctx.fillStyle='#2563eb';buffer.forEach((value,i)=>{const h=value/255*canvas.height;ctx.fillRect(i*canvas.width/buffer.length,(canvas.height-h)/2,3,h);});frame=requestAnimationFrame(draw);};draw();
   const chunks=[];let bytes=0;recorder=new MediaRecorder(stream);const current=recorder;
   current.ondataavailable=event=>{if(request!==generation)return;bytes+=event.data.size;if(bytes>10*1024*1024){discard();status.textContent='Tệp vượt quá 10 MB. Hãy thu ngắn hơn.';return;}chunks.push(event.data);};
   current.onstop=()=>{if(request!==generation)return;blob=new Blob(chunks,{type:(current.mimeType||'audio/webm').split(';')[0]});upload.disabled=blob.size===0;status.textContent='Đã ghi âm. Bạn có thể gửi hoặc làm lại.';};
   current.start(200);let seconds=0;timer=setInterval(()=>{seconds++;status.textContent='Đang ghi âm: '+seconds+' / 60 giây';if(seconds>=60)finish();},1000);stop.disabled=false;status.textContent='Đang ghi âm…';
  }catch(error){if(request===generation){discard();status.textContent=error.name==='NotAllowedError'?'Bạn chưa cho phép dùng micro. Có thể chuyển sang luyện bằng văn bản.':error.message;}}
  finally{if(request===generation)acquiring=false;}
 });
 stop.addEventListener('click',finish);reset.addEventListener('click',()=>{discard();status.textContent='Sẵn sàng ghi âm lại.';});window.addEventListener('pagehide',discard);
 form.addEventListener('submit',async event=>{
  event.preventDefault();if(!blob)return;upload.disabled=true;const request=generation;const body=new FormData(form);body.append('audio',blob,'recording');body.append('exam',document.querySelector('#exam').value);status.textContent='Đang xử lý…';
  try{const response=await fetch(form.action,{method:'POST',body});const data=await response.json();if(request!==generation)return;if(!response.ok)throw Error(data.error||'Dịch vụ chưa sẵn sàng.');const lines=[data.mode==='mock'?'Góp ý minh họa':'Góp ý từ AI',data.transcript||'Chưa có bản chuyển giọng nói.',...(data.feedback||[]).map(item=>item.suggestion+' — '+item.reason),data.disclaimer];result.textContent=lines.join('\n\n');status.textContent='Đã nhận kết quả.';}catch(error){if(request===generation)status.textContent=error.message;}finally{if(request===generation)upload.disabled=false;}
 });
});
