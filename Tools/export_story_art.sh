#!/usr/bin/env bash
# 북카페 타이쿤의 책 속 그림(art.js 배경·인물, index.html의 drawChar 캐릭터)을 PNG로 뽑아
# Assets/RoseCafe/UI/Story/에 넣는다. Tools/stories/extra_books.js(Bookstair에서 새로 쓴 책)도 함께 그린다. 원본 저장소는 읽기만 하고, 사본을 Windows 임시 폴더에서 Chrome으로 연다.
#   Tools/export_story_art.sh [~/workspaces/bookcafe-tycoon]
set -euo pipefail
SRC=${1:-$HOME/workspaces/bookcafe-tycoon}
HERE=$(cd "$(dirname "$0")" && pwd)
WIN=${ROSE_CAFE_WIN:-/mnt/c/Users/dbcod/RoseCafe}
TMP=$WIN/Temp/bookart
CHROME=${CHROME:-"/mnt/c/Program Files/Google/Chrome/Application/chrome.exe"}
rm -rf "$TMP"; mkdir -p "$TMP"
cp -r "$SRC"/index.html "$SRC"/*.js "$SRC"/art "$TMP"/
cp "$HERE/stories/extra_books.js" "$TMP"/
python3 - "$TMP" "$HERE/story_art_render.html" <<'PY'
import sys
t, tail = sys.argv[1], open(sys.argv[2]).read()
s = open(t + '/index.html').read(); i = s.rindex('</body>')
open(t + '/render.html', 'w').write(s[:i] + '<script src="extra_books.js"></script>' + tail + s[i:])
PY
URL="file:///$(wslpath -m "$TMP")/render.html?art=1"
timeout 120 "$CHROME" --headless=new --disable-gpu --allow-file-access-from-files --user-data-dir="$(wslpath -w "$WIN/Temp/chromeprof")" \
  --virtual-time-budget=30000 --dump-dom "$URL" 2>/dev/null > "$TMP/dom.html"
python3 - "$TMP/dom.html" "$HERE/../Assets/RoseCafe/UI/Story" <<'PY'
import base64, html, json, os, re, sys
dom, out = sys.argv[1], sys.argv[2]
d = json.loads(html.unescape(re.search(r'<pre id="out">(.*?)</pre>', open(dom).read(), re.S).group(1)))
os.makedirs(out, exist_ok=True)
for f in os.listdir(out):
    if f.endswith('.png'): os.remove(os.path.join(out, f))
def put(name, url):
    if url == 'ERR': sys.exit(f'그림을 만들지 못함: {name}')
    open(os.path.join(out, name + '.png'), 'wb').write(base64.b64decode(url.split(',', 1)[1]))
for k, u in d['bg'].items(): put('bg_' + k, u)
for k, faces in d['cast'].items():
    for f, u in faces.items(): put('cast_' + k + ('' if f == 'svg' else '_' + f), u)
print(f"배경 {len(d['bg'])}장, 인물 {sum(len(v) for v in d['cast'].values())}장 -> {out}")
PY
