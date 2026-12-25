# ntfy.sh'ın kullandığımız kadarının taklidi, denemeler için: ntfy_sahte.py [port] (yoksa 8124). Yayınlama (mesaj/ek), dinleme, yoklama,
# since=id|zaman|süre|all|latest, Delay ve X-Sequence-ID ile bekletilen mesaj, sched=1. /__unut'a yazınca bekletilenler dışında
# her şeyi unutur (on iki saat geçmiş gibi). Gidenlerin saati ve boyu /tmp/ntfy_sahte.log'a yazılır.
import json,time,threading,random,string,re,sys
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
from urllib.parse import urlparse,parse_qs
PORT=int(sys.argv[1]) if len(sys.argv)>1 else 8124
konular={}; ekler={}; kilit=threading.Condition(); gunluk=open('/tmp/ntfy_sahte.log','w',buffering=1)
def bekler(m): return m['time']>time.time()+60
def no(): return ''.join(random.choice(string.ascii_letters+string.digits) for _ in range(12))
class S(BaseHTTPRequestHandler):
    protocol_version='HTTP/1.1'
    def log_message(self,*a): pass
    def yaz(self,kod,b,tur='application/json'):
        self.send_response(kod); self.send_header('Content-Type',tur); self.send_header('Content-Length',str(len(b))); self.end_headers(); self.wfile.write(b)
    def gonder(self):
        konu=self.path.strip('/'); b=self.rfile.read(int(self.headers.get('Content-Length',0))); ad=self.headers.get('Filename')
        if konu=='__unut':
            with kilit:
                for k in konular: konular[k][:]=[m if bekler(m) else dict(m,silik=1) for m in konular[k]]
            gunluk.write(f"{time.strftime('%H:%M:%S')} unutuldu\n"); return self.yaz(200,b'{}')
        gec=259200 if self.headers.get('Delay')=='3 days' else 0; sira=self.headers.get('X-Sequence-ID')
        if self.headers.get('Delay') and not gec: return self.yaz(400,b'{"code":40004,"http":400}')
        m={'id':no(),'time':int(time.time())+gec,'expires':int(time.time())+gec+43200,'event':'message','topic':konu}
        if sira: m['sequence_id']=sira
        if ad or len(b)>4096:
            e=no(); ekler[e]=b; m['message']='You received a file: '+(ad or 'attachment.txt'); m['attachment']={'name':ad or 'attachment.txt','type':'application/octet-stream','size':len(b),'expires':int(time.time())+10800,'url':f'http://127.0.0.1:{PORT}/file/{e}.bin'}
        else: m['message']=b.decode()
        with kilit:
            l=konular.setdefault(konu,[])
            if gec and sira: l[:]=[dict(x,silik=1) if bekler(x) and x.get('sequence_id')==sira else x for x in l]
            l.append(m); kilit.notify_all()
        gunluk.write(f"{time.strftime('%H:%M:%S')} {konu[-6:]} {'bekletilen' if gec else 'ek' if 'attachment' in m else 'mesaj'} {len(b)}\n"); self.yaz(200,json.dumps(m).encode())
    do_POST=do_PUT=gonder
    def do_GET(self):
        u=urlparse(self.path); q=parse_qs(u.query); p=u.path.strip('/').split('/')
        if p[0]=='file': return self.yaz(200,ekler[p[1].split('.')[0]],'application/octet-stream')
        konu=p[0]; poll='poll' in q; since=q.get('since',['all' if poll else ''])[0]; sched=q.get('sched',['0'])[0]=='1'
        with kilit: hep=list(konular.get(konu,[])); i=len(hep)
        l=[m for m in hep if not bekler(m) and 'silik' not in m]; bek=[m for m in hep if bekler(m) and 'silik' not in m]
        if since=='all': eski=l
        elif since=='latest': eski=l[-1:]
        elif since=='': eski=[]
        elif re.fullmatch(r'\d+',since): eski=[m for m in l if m['time']>=int(since)]
        elif re.fullmatch(r'\d+[smh]',since): eski=[m for m in l if m['time']>=time.time()-int(since[:-1])*{'s':1,'m':60,'h':3600}[since[-1]]]
        else: ix=[k for k,m in enumerate(hep) if m['id']==since and 'silik' not in m]; eski=[m for m in hep[ix[0]+1:] if m in l] if ix else l
        if sched and since not in ('latest',''): eski=eski+bek
        self.send_response(200); self.send_header('Content-Type','application/x-ndjson'); self.send_header('Connection','close'); self.end_headers(); self.close_connection=True
        def satir(m): self.wfile.write((json.dumps(m,separators=(',',':'))+'\n').encode()); self.wfile.flush()
        try:
            if not poll: satir({'id':no(),'time':int(time.time()),'event':'open','topic':konu})
            for m in eski: satir(m)
            if poll: return
            son=time.time()
            while True:
                with kilit:
                    kilit.wait(1); yeni=konular.get(konu,[])[i:]; i+=len(yeni)
                for m in yeni:
                    if not bekler(m) and 'silik' not in m: satir(m)
                if time.time()-son>=20: son=time.time(); satir({'id':no(),'time':int(son),'event':'keepalive','topic':konu})
        except (BrokenPipeError,ConnectionResetError): pass
ThreadingHTTPServer(('127.0.0.1',PORT),S).serve_forever()
