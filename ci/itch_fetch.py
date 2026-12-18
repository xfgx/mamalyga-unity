#!/usr/bin/env python3
"""Скачивание бесплатных (в т.ч. «назови свою цену» с 0) файлов itch.io через штатный поток страницы загрузки.
usage: itch_fetch.py <user> <game> <outdir> [подстрока имени файла ...]"""
import sys, re, json, os, time, http.cookiejar, urllib.request, urllib.parse
user, game, out = sys.argv[1:4]; want = sys.argv[4:]
os.makedirs(out, exist_ok=True)
cj = http.cookiejar.CookieJar(); op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(cj))
op.addheaders = [("User-Agent", "Mozilla/5.0 (X11; Linux x86_64) mamalyga-ci"), ("Accept-Language", "en")]
def req(url, data=None, tries=6):
    for i in range(tries):
        try:
            r = op.open(urllib.request.Request(url, data=urllib.parse.urlencode(data).encode() if data is not None else None, headers={"X-Requested-With": "XMLHttpRequest"} if data is not None else {}), timeout=60)
            return r.read()
        except urllib.error.HTTPError as e:
            if e.code in (429, 500, 502, 503) and i < tries - 1: time.sleep(5 * (i + 1)); continue
            raise
base = f"https://{user}.itch.io/{game}"
page = req(base).decode("utf8", "ignore")
csrf = re.search(r'name="csrf_token" value="([^"]+)"', page).group(1)
ids = re.findall(r'data-upload_id="(\d+)"', page); key = None; dl_page = page
if not ids:
    j = json.loads(req(base + "/download_url", {"csrf_token": csrf}))
    dl_url = j["url"]; key = urllib.parse.unquote(urllib.parse.urlparse(dl_url).path.split("/download/", 1)[1]); print("download page", urllib.parse.urlparse(dl_url).path[:60] + "…")
    dl_page = req(dl_url).decode("utf8", "ignore")
    csrf = (re.search(r'name="csrf_token" value="([^"]+)"', dl_page) or re.search(r'csrf_token":"([^"]+)"', dl_page)).group(1) if re.search(r'csrf_token', dl_page) else csrf
    ids = re.findall(r'data-upload_id="(\d+)"', dl_page)
names = {}
for m in re.finditer(r'data-upload_id="(\d+)".{0,2000}?class="upload_name"[^>]*>.*?title="([^"]+)"', dl_page, re.S): names.setdefault(m.group(1), m.group(2))
for uid in dict.fromkeys(ids):
    nm = names.get(uid, uid)
    if want and not any(w.lower() in nm.lower() for w in want): print("skip", nm); continue
    # как кнопка Download на странице загрузки: ключ (если есть) берётся из init_GameDownload, иначе доступ даёт сессия этой страницы
    km = re.search(r'init_GameDownload\([^{]*(\{.*?\})\);', dl_page, re.S)
    pkey = None
    if km:
        mk = re.search(r'"key":"([^"]+)"', km.group(1)); pkey = mk.group(1) if mk else None
    q = f"{base}/file/{uid}?source=game_download" + ("&key=" + urllib.parse.quote(pkey, safe="") if pkey else "")
    j = json.loads(req(q, {"csrf_token": csrf}))
    if "url" not in j: sys.exit("itch: нет ссылки для " + nm + ": " + json.dumps(j)[:300])
    data = req(j["url"]); dst = os.path.join(out, nm if "." in nm else uid + ".zip")
    with open(dst, "wb") as f: f.write(data)
    print("got", dst, os.path.getsize(dst))
