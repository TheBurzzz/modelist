// Modelist'in Chrome'daki gözü. Açık sekmenin site adını bu bilgisayardaki Modelist programına bildirir, programın
// istediği sekmeyi kapatır. Sayfaların içine bakmaz, internete hiçbir şey göndermez.
const KOPRU = 'com.theburzzz.modelist';
let kapi = null, son = '', denendi = 0;

// Adresten yalnız site adı alınır; aranan kelime ve sayfanın yolu programa gitmez.
function site(adres) {
  let u;
  try { u = new URL(adres); } catch { return '-'; }
  if (u.pathname.toLowerCase().endsWith('.pdf')) return 'pdf';
  if (u.protocol !== 'http:' && u.protocol !== 'https:') return '-';
  const h = u.hostname.replace(/^www\./, '');
  if (h === 'google.com' || h === 'google.com.tr') {
    if (u.pathname.startsWith('/maps')) return 'maps.google.com';
    if (u.searchParams.get('udm') === '2' || u.searchParams.get('tbm') === 'isch') return 'images.google.com';
  }
  return h || '-';
}

// Başlık yalnız öndeki pencerenin bu sekme olduğunu doğrulamak için gider, kaydedilmez.
async function durum() {
  const p = await chrome.windows.getLastFocused();
  if (!p || !p.focused) return 'yok';
  const [s] = await chrome.tabs.query({ active: true, windowId: p.id });
  return s ? ['sekme', s.id, site(s.url || ''), encodeURIComponent((s.title || '').slice(0, 120).toWellFormed())].join('|') : 'yok';
}

async function bildir(zorla) {
  if (!kapi) { baglan(); return; }
  let d;
  try { d = await durum(); } catch { return; }
  if (kapi && (zorla || d !== son)) { son = d; kapi.postMessage(d); }
}

async function istek(m) {
  const [ne, no, ad, hepsi] = String(m).split('|');
  if (ne === 'durum') bildir(true);
  else if (ne === 'yenile') chrome.runtime.reload();
  else if (ne === 'kapat') {
    // Sekme bu arada başka siteye geçtiyse kapatılmaz.
    const l = (await chrome.tabs.query({})).filter(s => (hepsi === '1' || s.id === +no) && site(s.url || '') === ad);
    let kaldi = false;
    for (const s of l) if (!await kapat(s, l)) kaldi = true;
    if (kapi) kapi.postMessage((kaldi ? 'kaldi|' : 'gitti|') + no);
  }
}

const bekle = ms => new Promise(r => setTimeout(r, ms));

// "Siteden ayrılsın mı?" diye soran sayfa düz kapatılırsa sekme soruyla ortada kalır. Bu yüzden önce yanındaki sekmeye
// geçilir, sayfa bellekten atılır, sonra kapatılır. Ayrı pencerede açılan uygulamalarda (WhatsApp gibi) yan sekme olmaz.
async function kapat(s, l) {
  let no = s.id;
  try {
    if (s.active && (await chrome.windows.get(s.windowId)).type === 'normal') {
      const yan = (await chrome.tabs.query({ windowId: s.windowId })).filter(x => !l.some(k => k.id === x.id)).pop();
      if (yan) await chrome.tabs.update(yan.id, { active: true });
      else await chrome.tabs.create({ windowId: s.windowId });
    }
    const atilan = await chrome.tabs.discard(no);
    if (atilan) no = atilan.id;
  } catch { }
  try { await Promise.race([chrome.tabs.remove(no), bekle(1000)]); } catch { }
  try { await chrome.tabs.get(no); return false; } catch { return true; }
}

function baglan() {
  if (kapi || Date.now() - denendi < 5000) return;
  denendi = Date.now();
  kapi = chrome.runtime.connectNative(KOPRU);
  kapi.onDisconnect.addListener(() => { void chrome.runtime.lastError; kapi = null; son = ''; });
  kapi.onMessage.addListener(istek);
  kapi.postMessage('merhaba|' + chrome.runtime.getManifest().version);
  bildir(true);
}

chrome.tabs.onActivated.addListener(() => bildir());
chrome.tabs.onUpdated.addListener((no, ne, s) => { if (s.active && (ne.url || ne.title || ne.status)) bildir(); });
chrome.tabs.onRemoved.addListener(() => bildir());
chrome.windows.onFocusChanged.addListener(() => bildir());
chrome.alarms.create('bak', { periodInMinutes: 1 });
chrome.alarms.onAlarm.addListener(() => bildir());
// Chrome açılınca ve eklenti yenilenince de hemen bağlansın; yoksa ilk sekme değişene kadar uyur.
chrome.runtime.onStartup.addListener(() => baglan());
chrome.runtime.onInstalled.addListener(() => baglan());
baglan();
