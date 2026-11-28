'use strict';
const $ = selector => document.querySelector(selector);
const esc = value => String(value ?? '').replace(/[&<>"']/g, character => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[character]));
const names = {image:'Image',mesh:'Modèle 3D',rig:'Rig',front:'Face',left:'Gauche',right:'Droite',back:'Dos',quarter:'Trois-quarts',side:'Profil'};
const logLabel = url => {const path=new URLSearchParams(url.split('?')[1]).get('path')||'';return path.endsWith('/engine.log')?'Journal du moteur':path.endsWith('/process.log')?'Journal de la tâche':'Journal';};
let data = {projects:[],engine:{}}, projectId = new URLSearchParams(location.search).get('project')||localStorage.getItem('studio-project'), step = 'image', last = '', previewTimer = null, previewAssetId = null, posting = false, uploading = false;
const current = () => data.projects.find(project => project.id === projectId);
const chosen = stage => {const project=current();return project?.assets.find(asset => asset.id === project.selected[stage]);};
function message(text, error=false) { $('#message').hidden=false;$('#message').className=error?'error':'';$('#message').textContent=text; }
async function request(value) {
  if(posting||uploading) return null;
  posting=true; updateButtons();
  try {
    const response=await fetch('/api/studio',{method:'POST',headers:{'Content-Type':'application/json','X-Local-Art':'1'},body:JSON.stringify({...value,request_id:crypto.randomUUID()})});
    const result=await response.json();if(!response.ok)throw Error(result.error || 'Action impossible');
    if(result.project){projectId=result.project;localStorage.setItem('studio-project',projectId);}
    if(value.action==='delete_preview')return result;
    if(result.project_deleted){for(const prefix of ['prompt-','pose-','pose-notes-v2-','pose-mode-','views-'])localStorage.removeItem(prefix+result.project_deleted);projectId=null;localStorage.removeItem('studio-project');}
    message(value.action==='delete'?(result.warnings?.join(' · ')||'Suppression terminée : résultats et fichiers retirés.'):(result.job?'Tâche ajoutée à la file locale. Vous pouvez continuer à utiliser l’atelier.':'Choix enregistré.'),!!result.warnings?.length);
    await refresh(true);return result;
  }catch(error){message(error.message,true);return null;}
  finally{posting=false;updateButtons();}
}
async function deleteResult(target){
  const preview=await request({action:'delete_preview',...target});
  if(!preview)return;
  const scope=preview.whole_project?'La fiche et ses '+preview.count+' résultat(s)':preview.derived?'Ce résultat et ses '+preview.derived+' résultat(s) dérivé(s)':'Ce résultat';
  if(!confirm('Supprimer « '+preview.name+' » ?\n'+scope+(scope==='Ce résultat'?' sera supprimé avec ses fichiers locaux.':' seront supprimés avec leurs fichiers locaux.')+' Cette suppression est définitive.'))return;
  if($('#preview').open)$('#preview').close();
  await request({action:'delete',...target,token:preview.token});
}
function switchStep(value){step=value;document.querySelectorAll('[data-step]').forEach(button=>button.setAttribute('aria-current',button.dataset.step===step?'step':'false'));document.querySelectorAll('[data-panel]').forEach(panel=>panel.hidden=panel.dataset.panel!==step);renderResults();updateButtons();}
function updateButtons(){
  const deletingProjectBusy=current()?.assets.some(asset=>['queued','running'].includes(asset.status))||['queued','running'].includes(current()?.pipeline?.status);
  $('#delete-project').disabled=posting||uploading||!current()||deletingProjectBusy;
  $('#delete-project').title=deletingProjectBusy?'Attendre la fin de la tâche en cours avant de supprimer la fiche.':'';
  document.querySelectorAll('[data-delete-asset]').forEach(button=>{const asset=current()?.assets.find(item=>item.id===button.dataset.deleteAsset);button.disabled=posting||uploading||!['done','failed','interrupted'].includes(asset?.status);});
  $('#generate-image').disabled=posting||uploading||!current();
  $('#generate-mesh').disabled=posting||uploading||!chosen('image')||!data.engine.ready;
  $('#generate-rig').disabled=posting||uploading||!chosen('mesh');
  $('#fetch-models').disabled=posting||uploading||data.engine.installation?.status!=='installed'||data.engine.models?.status==='downloading';
  $('#save-prompt').disabled=posting||uploading;
  $('#project').disabled=posting||uploading;
  $('#new-project button').disabled=posting||uploading;
  $('#reference-files').disabled=posting||uploading;
  $('#reference-drop').setAttribute('aria-disabled',String(posting||uploading));
  $('#pose-mode').disabled=posting||uploading;
  document.querySelectorAll('[data-remove-reference]').forEach(button=>button.disabled=posting||uploading);
  document.querySelectorAll('[data-select]').forEach(button=>{
    const asset=current()?.assets.find(item=>item.id===button.dataset.select);
    button.disabled=posting||uploading||asset?.status!=='done';
  });
}
function fillProject(){
  const project=current();$('#workspace').hidden=!project;$('#no-project').hidden=!!project;
  $('#title').textContent=project?.name || 'Votre prochaine créature';
  if(project){
    $('#prompt').value=localStorage.getItem('prompt-'+project.id)??project.prompt;
    const previousNotes=localStorage.getItem('pose-'+project.id);
    $('#pose-prompt').value=localStorage.getItem('pose-notes-v2-'+project.id)??(previousNotes===data.legacy_pose_prompt?'':previousNotes)??'';
  }
  updateButtons();renderResults();
}
function renderInputReferences(){
  const references=current()?.reference_images||[];
  $('#reference-list').innerHTML=references.map(reference=>`<figure><img src="${esc(reference.url)}" alt="${esc(reference.name)}"><figcaption title="${esc(reference.name)}">${esc(reference.name)}</figcaption><button type="button" class="secondary" data-remove-reference="${esc(reference.id)}" aria-label="Retirer ${esc(reference.name)}">Retirer</button></figure>`).join('');
  $('#reference-mode').textContent=references.length?`${references.length} référence${references.length>1?'s':''} + votre texte seront transmis à FLUX.2.`:'Aucune référence : génération depuis le texte seul.';
  document.querySelectorAll('[data-remove-reference]').forEach(button=>{
    button.disabled=posting||uploading;
    button.onclick=()=>request({action:'remove_reference',project:projectId,reference:button.dataset.removeReference});
  });
}
async function addReferences(files){
  if(posting||uploading)return;
  if(!current()){message('Créez ou choisissez une fiche avant d’ajouter des références.',true);return;}
  const images=Array.from(files);
  if(!images.length){message('Déposez des fichiers image depuis votre ordinateur.',true);return;}
  if(images.length+(current().reference_images||[]).length>4){message('Quatre références maximum. Retirez une image pour en ajouter une autre.',true);return;}
  for(const file of images){
    if(file.size>20*1024*1024){message(file.name+' dépasse la limite de 20 Mo.',true);return;}
    if(file.type&&!['image/png','image/jpeg','image/webp'].includes(file.type)){message('Formats acceptés : PNG, JPEG et WebP.',true);return;}
  }
  const key=projectId;uploading=true;updateButtons();
  try{
    for(const [index,file] of images.entries()){
      message(`Import de l’image ${index+1}/${images.length}…`);
      const response=await fetch('/api/upload?project='+encodeURIComponent(key)+'&name='+encodeURIComponent(file.name),{method:'POST',headers:{'X-Local-Art':'1','Content-Type':file.type||'application/octet-stream'},body:file});
      const result=await response.json();if(!response.ok)throw Error(result.error||'Import impossible');
    }
    message('Références ajoutées. Décrivez ce qu’il faut conserver ou modifier, puis générez.');
  }catch(error){message(error.message,true);}
  finally{uploading=false;await refresh(true);updateButtons();}
}
function renderResults(){
  const project=current();if(!project)return;
  $('#production-settings').hidden=step!=='image';
  $('#pose-mode').value=localStorage.getItem('pose-mode-'+project.id)??project.pose_mode??'t_pose';
  $('#pose-source-note').textContent='Appliquée dès la première image : vue de face, corps entier et membres dégagés.';
  renderInputReferences();
  $('#lineage').textContent=['image','mesh','rig'].map(stage=>names[stage]+' : '+(chosen(stage)?'choisi':'à choisir')).join('  →  ');
  if(project.pipeline?.status){
    const chain=project.pipeline;
    $('#lineage').textContent+='  |  A→Z · '+chain.step+'/'+chain.total+' · '+chain.detail+(chain.error?' · '+chain.error:'');
  }
  $('#mesh-source').textContent=chosen('image')?'SPAR3D utilisera directement l’image choisie ci-dessus.':'Choisissez une image à l’étape 01.';
  $('#rig-source').textContent=chosen('mesh')?'Le rig sera créé sur le modèle choisi ci-dessus.':'Choisissez un maillage à l’étape 02.';
  const source=chosen({mesh:'image',rig:'mesh'}[step]);
  $('#source-preview').innerHTML=(source?.images||[]).slice(0,1).map(image=>`<img src="${esc(image.url)}" alt="${esc(names[image.label]||image.label)} — référence choisie">`).join('');
  $('#source-preview').hidden=!source;
  const assets=project.assets.filter(asset=>asset.stage===step).slice().reverse();
  $('#results-title').textContent={image:'Images & variantes',mesh:'Maillages & aperçus',rig:'Rigs & déformations'}[step];
  $('#result-count').textContent=assets.length+' résultat'+(assets.length>1?'s':'');
  $('#results').innerHTML=assets.length?assets.map((asset,index)=>{
    const selected=project.selected[step]===asset.id,images=asset.images||[],ready=asset.status==='done',failed=asset.status==='failed';
    return `<article class="card ${selected?'chosen':''}"><button class="thumb" data-preview="${esc(asset.id)}" aria-label="Examiner la variante ${esc(asset.id)}">${images.length?images.slice(0,1).map(image=>`<img loading="lazy" src="${esc(image.url)}" alt="${esc(names[image.label]||image.label)}">`).join(''):`<div class="placeholder">${failed?'Génération interrompue':esc(asset.detail||'En attente du calcul…')}</div>`}</button><div class="card-body"><div class="card-title">${esc(names[step])} · variante ${assets.length-index}</div><p>${asset.seed!==undefined?'Seed '+esc(asset.seed):'Import'}${step==='mesh'&&ready&&asset.triangles?' · '+asset.triangles.toLocaleString('fr-FR')+' triangles':''}${asset.profile&&step==='rig'?' · '+esc(asset.profile):''}<br>${esc(asset.detail||'')}${asset.progress!==undefined?' · '+Math.round(asset.progress*100)+' %':''}${asset.error?'<br>'+esc(asset.error):''}${asset.source?'<br>Source : '+esc(asset.source):''}</p><div class="card-actions"><span class="badge ${failed?'failed':ready?'':'running'}">${selected?'✓ Choisi':ready?'À examiner':failed?'Échec':asset.status==='queued'?'En file':'En cours'}</span><button data-select="${esc(asset.id)}" ${!ready||posting?'disabled':''}>${selected?'Choisi':'Choisir'}</button><button class="secondary danger" data-delete-asset="${esc(asset.id)}" ${posting||uploading||!['done','failed','interrupted'].includes(asset.status)?'disabled':''} title="Supprimer cette variante et ses résultats dérivés">Supprimer</button></div>${asset.logs.map(url=>`<a href="${esc(url)}" target="_blank" rel="noopener">${esc(logLabel(url))} ↗</a>`).join('')}</div></article>`;
  }).join(''):'<div class="empty">Les variantes de cette étape apparaîtront ici.</div>';
  document.querySelectorAll('[data-select]').forEach(button=>button.onclick=()=>request({action:'select',project:projectId,asset:button.dataset.select}));
  document.querySelectorAll('[data-delete-asset]').forEach(button=>button.onclick=()=>deleteResult({project:projectId,asset:button.dataset.deleteAsset}));
  document.querySelectorAll('[data-preview]').forEach(button=>button.onclick=()=>openPreview(button.dataset.preview));
}
function stopAnimation(){if(previewTimer){clearInterval(previewTimer);previewTimer=null;}}
function openPreview(id){
  const asset=current()?.assets.find(item=>item.id===id);if(!asset)return;stopAnimation();previewAssetId=id;
  $('#preview-title').textContent=names[asset.stage]+' · '+current().name;
  const show=image=>{$('#preview-content').innerHTML=`<img src="${esc(image.url)}" alt="${esc(names[image.label]||image.label)}">`;};
  const views=asset.images.concat(asset.conditioning_images||[]);
  if(views.length)show(views[0]);else $('#preview-content').textContent='Les aperçus apparaîtront après le calcul.';
  $('#preview-tabs').innerHTML=views.map((image,index)=>`<button class="secondary" data-view="${index}">${esc(names[image.label]||image.label)}</button>`).join('');
  $('#preview-tabs').querySelectorAll('[data-view]').forEach(button=>button.onclick=()=>{stopAnimation();show(views[Number(button.dataset.view)]);});
  if(asset.frames.length>1){
    const button=document.createElement('button');button.textContent='Lire / arrêter la déformation';button.className='secondary';
    button.onclick=()=>{if(previewTimer){stopAnimation();return;}let frame=0;$('#preview-content').innerHTML='<img alt="Boucle de déformation du rig">';const image=$('#preview-content img');const frames=asset.frames.map(url=>{const preload=new Image();preload.src=url;return preload;});image.src=frames[0].src;previewTimer=setInterval(()=>{frame=(frame+1)%frames.length;image.src=frames[frame].src;},1000/12);};
    $('#preview-tabs').append(button);
  }
  $('#preview-links').innerHTML=asset.downloads.map(link=>`<a class="button" href="${esc(link.url)}" download>${esc(link.name)} ↗</a>`).join('');
  const remove=document.createElement('button');remove.type='button';remove.className='secondary danger';remove.textContent='Supprimer cette variante';remove.dataset.deleteAsset=id;
  remove.disabled=posting||uploading||!['done','failed','interrupted'].includes(asset.status);
  remove.onclick=()=>deleteResult({project:projectId,asset:id});$('#preview-links').append(remove);
  if(!$('#preview').open)$('#preview').showModal();
}
async function refresh(force=false){
  try{
    const response=await fetch('/api/studio',{cache:'no-store'});if(!response.ok)throw Error('Atelier indisponible');
    const next=await response.json(),serialized=JSON.stringify(next),previousId=current()?.id;
    $('#connection').textContent='● Local · actualisation automatique';
    if(serialized!==last||force){
      data=next;last=serialized;
      if(!data.projects.some(project=>project.id===projectId)){projectId=data.projects[0]?.id||'';if(projectId)localStorage.setItem('studio-project',projectId);else localStorage.removeItem('studio-project');}
      $('#project').innerHTML='<option value="">Choisir une créature…</option>'+data.projects.map(project=>`<option value="${esc(project.id)}">${esc(project.name)}</option>`).join('');$('#project').value=projectId;
      $('#engine-status').textContent=[data.engine.installation?.detail,data.engine.models?.detail].filter(Boolean).join(' · ');
      if(previousId!==projectId)fillProject();else renderResults();
      if($('#preview').open&&!current()?.assets.some(asset=>asset.id===previewAssetId))$('#preview').close();
      updateButtons();
    }
  }catch(error){$('#connection').textContent='Connexion interrompue';if(force)message(error.message,true);}
}
$('#project').onchange=()=>{projectId=$('#project').value;localStorage.setItem('studio-project',projectId);fillProject();};
$('#new-project').onsubmit=async event=>{event.preventDefault();const result=await request({action:'create',name:$('#name').value});if(result){$('#name').value='';fillProject();switchStep('image');await importFromLink();}};
$('#prompt').oninput=()=>{if(projectId)localStorage.setItem('prompt-'+projectId,$('#prompt').value);};
$('#pose-prompt').oninput=()=>{if(projectId)localStorage.setItem('pose-notes-v2-'+projectId,$('#pose-prompt').value);};
$('#pose-mode').onchange=()=>{if(projectId)localStorage.setItem('pose-mode-'+projectId,$('#pose-mode').value);};
$('#save-prompt').onclick=()=>request({action:'save_prompt',project:projectId,prompt:$('#prompt').value});
const dropZone=$('#reference-drop');
dropZone.onclick=()=>{if(!posting&&!uploading)$('#reference-files').click();};
dropZone.onkeydown=event=>{if(event.key==='Enter'||event.key===' '){event.preventDefault();dropZone.click();}};
for(const name of ['dragenter','dragover'])dropZone.addEventListener(name,event=>{event.preventDefault();if(!posting&&!uploading)dropZone.classList.add('dragging');});
dropZone.addEventListener('dragleave',()=>dropZone.classList.remove('dragging'));
dropZone.addEventListener('drop',event=>{event.preventDefault();dropZone.classList.remove('dragging');addReferences(event.dataTransfer.files);});
$('#reference-files').onchange=event=>{addReferences(event.target.files);event.target.value='';};
// Dropping outside the target must not navigate away from a drafted prompt.
window.addEventListener('dragover',event=>{if(Array.from(event.dataTransfer.types).includes('Files'))event.preventDefault();});
window.addEventListener('drop',event=>{if(Array.from(event.dataTransfer.types).includes('Files'))event.preventDefault();});
for(const stage of ['image','mesh','rig']){
  $('#'+stage+'-form').onsubmit=async event=>{
    event.preventDefault();const seedElement=$('#'+stage+'-seed');
    const payload={action:stage,project:projectId,seed:seedElement?Number(seedElement.value):56,
      prompt:$('#prompt').value,
      pose_prompt:$('#pose-prompt').value,pose_mode:$('#pose-mode').value,mesh_profile:$('#mesh-profile').value,profile:$('#profile').value};
    const result=await request(payload);if(result&&seedElement)seedElement.value=String((payload.seed+1)%2147483648);
  };
}
$('#delete-project').onclick=()=>deleteResult({project:projectId});
$('#fetch-models').onclick=()=>request({action:'fetch_models'});
document.querySelectorAll('[data-step]').forEach(button=>button.onclick=()=>switchStep(button.dataset.step));
$('#close-preview').onclick=()=>$('#preview').close();$('#preview').addEventListener('close',stopAnimation);
async function importFromLink(){const query=new URLSearchParams(location.search),image=query.get('import');if(image&&projectId){const result=await request({action:'import_image',project:projectId,image});if(result){history.replaceState(null,'','/studio');switchStep('mesh');}}}
async function poll(){await refresh();setTimeout(poll,3000);}
refresh(true).then(importFromLink).then(()=>setTimeout(poll,3000));
