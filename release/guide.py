# Turns docs/GUIDE.md into one page that opens with a double-click. Knows only what the guide uses. guide.py <in> <out>
import sys,re,html
def inline(t):
    keep=[]
    def code(m): keep.append('<code>'+html.escape(m.group(1),False)+'</code>'); return '\0%d\0'%(len(keep)-1)
    t=re.sub(r'`([^`]+)`',code,t); t=html.escape(t,False); t=re.sub(r'\*\*(.+?)\*\*',r'<strong>\1</strong>',t); t=re.sub(r'(?<!\w)\*([^*\s][^*]*?)\*(?!\w)',r'<em>\1</em>',t); t=re.sub(r'\[([^\]]+)\]\((#[^)]+|https://[^)]+)\)',r'<a href="\2">\1</a>',t)
    return re.sub('\0(\\d+)\0',lambda m:keep[int(m.group(1))],t)
item=re.compile(r'^( *)(-|\d+\.) +(.*)$')
def blocks(L):
    o=[]; i=0
    while i<len(L):
        l=L[i]
        if not l.strip(): i+=1; continue
        m=re.match(r'^<a id="([a-z][a-z0-9-]*)"></a>$',l)
        if m: o.append('<a id="%s"></a>'%m.group(1)); i+=1; continue
        m=re.match(r'^(#{1,5}) (.*)$',l)
        if m: n=len(m.group(1)); o.append('<h%d>%s</h%d>'%(n,inline(m.group(2)),n)); i+=1; continue
        if re.match(r'^---+$',l): i+=1; continue
        if l.startswith('```'):
            j=i+1
            while not L[j].startswith('```'): j+=1
            o.append('<pre>'+html.escape('\n'.join(L[i+1:j]),False)+'</pre>'); i=j+1; continue
        if l.startswith('>'):
            j=i
            while j<len(L) and L[j].startswith('>'): j+=1
            o.append('<div class="box">'+blocks([re.sub(r'^> ?','',q) for q in L[i:j]])+'</div>'); i=j; continue
        if l.startswith('|'):
            j=i
            while j<len(L) and L[j].startswith('|'): j+=1
            r=[[c.strip() for c in q.strip().strip('|').split('|')] for q in L[i:j]]; o.append('<div class="wide"><table><thead><tr>'+''.join('<th>%s</th>'%inline(c) for c in r[0])+'</tr></thead><tbody>'+''.join('<tr>'+''.join('<td>%s</td>'%inline(c) for c in q)+'</tr>' for q in r[2:])+'</tbody></table></div>'); i=j; continue
        m=item.match(l)
        if m:
            deep=len(m.group(1)); tag='ul' if m.group(2)=='-' else 'ol'; out=[]
            while i<len(L):
                k=item.match(L[i])
                if not k or len(k.group(1))!=deep or (k.group(2)=='-')!=(tag=='ul'): break
                i+=1; sub=[]
                while i<len(L) and (L[i].startswith(' '*(deep+2)) or not L[i].strip() and i+1<len(L) and L[i+1].startswith(' '*(deep+2))): sub.append(L[i]); i+=1
                out.append('<li>'+inline(k.group(3))+(blocks([q[deep+2:] if q.strip() else '' for q in sub]) if sub else '')+'</li>')
                while i<len(L) and not L[i].strip() and i+1<len(L) and item.match(L[i+1]) and len(item.match(L[i+1]).group(1))==deep: i+=1
            o.append('<%s>'%tag+''.join(out)+'</%s>'%tag); continue
        j=i
        while j<len(L) and L[j].strip() and not re.match(r'^(#|>|\||```|---)',L[j]) and not (j>i and item.match(L[j])): j+=1
        o.append('<p>'+''.join(inline(q.strip())+('<br>' if q.endswith('  ') else ' ') for q in L[i:j]).strip()+'</p>'); i=j
    return '\n'.join(o)
css=''':root{--bg:#fbfaf7;--ink:#1d2126;--soft:#5b636d;--line:#dcd8cd;--card:#fff;--mark:#b07a00;--box:#fff4d6}
@media (prefers-color-scheme:dark){:root{--bg:#14171b;--ink:#e6e4de;--soft:#a2a9b1;--line:#31363d;--card:#1b1f24;--mark:#ffc733;--box:#2a2416}}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.6 "Segoe UI",system-ui,sans-serif}main{max-width:50rem;margin:0 auto;padding:2.5rem 1.25rem 6rem}
h1{font-size:2rem;line-height:1.2;margin:0 0 .5rem}h2{font-size:1.5rem;margin:3rem 0 .75rem;padding-top:1.25rem;border-top:3px solid var(--mark)}h3{font-size:1.2rem;margin:2rem 0 .5rem}h4{font-size:1rem;margin:1.5rem 0 .4rem;color:var(--mark)}
p,ul,ol{margin:.6rem 0}ul,ol{padding-left:1.4rem}li{margin:.3rem 0}a{color:var(--mark)}code{font:.9em Consolas,monospace;background:var(--card);border:1px solid var(--line);border-radius:3px;padding:.05em .3em;overflow-wrap:anywhere}pre{background:var(--card);border:1px solid var(--line);padding:.75rem;overflow-x:auto}
.box{background:var(--box);border:2px solid var(--mark);border-radius:6px;padding:.5rem 1.1rem;margin:1.25rem 0}.wide{overflow-x:auto}table{border-collapse:collapse;width:100%;font-size:.93rem}th,td{border:1px solid var(--line);padding:.45rem .6rem;text-align:left;vertical-align:top}th{background:var(--card)}'''
s=open(sys.argv[1],encoding='utf-8').read(); body=blocks(s.split('\n')); left=[q for q in re.sub(r'<(code|pre)>.*?</\1>','',body,flags=re.S).split('\n') if '**' in q or '\0' in q or re.search(r'\]\(',q)]
if left: sys.exit('not understood: '+left[0][:200])
open(sys.argv[2],'w',encoding='utf-8',newline='\r\n').write('<!DOCTYPE html>\n<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>XF mod guide</title><style>'+css+'</style></head><body><main>\n'+body+'\n</main></body></html>\n'); print('guide:',len(body)//1024,'KB')
