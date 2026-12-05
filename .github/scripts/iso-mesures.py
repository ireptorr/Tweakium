# Temporary measurements for the ISO download (run by iso-mesures.yml, removed before merge):
# 1. official hashes of the Windows 11 (IoT) Enterprise LTSC 2024 x64 files listed by massgrave (files.rg-adguard.net),
# 2. archive.org copies with the same size and SHA-1,
# 3. archive.org speed with more connections and several copies at once,
# 4. which domains the zerofs page loads (for the ad blocking of the download window).
import json, re, sys, time, urllib.request, urllib.parse, concurrent.futures, html

UA = {"User-Agent": "Tweakium-CI"}
def get(url, t=60):
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=t) as r:
        return r.read().decode("utf-8", "replace")

part = sys.argv[1]

if part == "hashes":
    md = get("https://raw.githubusercontent.com/massgravel/massgrave.dev/main/docs/windows_ltsc_links.md")
    names = sorted(set(re.findall(r"\[([a-z]{2}(?:-[a-z]{2})?_windows_11_(?:iot_)?enterprise_ltsc_2024_x64_dvd_[0-9a-f]{8}\.iso)\]", md)))
    print("massgrave LTSC 2024 x64 files:", len(names))
    # rg-adguard: language groups of Windows 11 24H2, then each language's file list, then each file page.
    lang = get("https://files.rg-adguard.net/language/ca54ae62-3240-1a66-0cbe-a00ee6dce489")
    groups = sorted(set(re.findall(r'href="(https://files\.rg-adguard\.net/files/[0-9a-f-]{36})"', lang)))
    print("rg-adguard language groups:", len(groups))
    pages = {}
    for g in groups:
        try: t = get(g)
        except Exception as e: print("  group fail", g, e); continue
        for m in re.finditer(r'href="(https://files\.rg-adguard\.net/file/[0-9a-f-]{36})"[^>]*>\s*([^<]+?)\s*<', t):
            n = html.unescape(m.group(2)).strip()
            if n in names: pages[n] = m.group(1)
        time.sleep(0.3)
    print("file pages found:", len(pages), "missing:", [n for n in names if n not in pages])
    out = []
    for n in names:
        if n not in pages: continue
        t = get(pages[n]); time.sleep(0.3)
        txt = re.sub(r"<[^>]+>", " ", t); txt = html.unescape(re.sub(r"\s+", " ", txt))
        if not out:
            i = txt.upper().find("SHA")
            print("PAGE TEXT AROUND SHA:", txt[max(0, i - 300):i + 900])
            j = t.upper().find("SHA")
            print("PAGE HTML AROUND SHA:", t[max(0, j - 500):j + 1500])
        s256 = re.search(r"\b([0-9a-fA-F]{64})\b", txt); s1 = re.search(r"\b([0-9a-fA-F]{40})\b", re.sub(r"\b[0-9a-fA-F]{64}\b", " ", txt))
        size = re.search(r"\(([\d ,.]+) bytes\)", txt)
        out.append({"name": n, "size": int(re.sub(r"\D", "", size.group(1))) if size else None,
                    "sha256": s256.group(1).lower() if s256 else None, "sha1": s1.group(1).lower() if s1 else None, "page": pages[n]})
    # archive.org copies with the same size and SHA-1
    for f in out:
        q = f["name"][:-4]
        try:
            r = json.loads(get("https://archive.org/advancedsearch.php?" + urllib.parse.urlencode({"q": q, "fl[]": "identifier", "rows": 50, "output": "json"})))
            ids = [d["identifier"] for d in r["response"]["docs"]]
        except Exception as e: ids = []; print("search fail", q, e)
        ok = []
        for i in ids:
            try: meta = json.loads(get("https://archive.org/metadata/" + urllib.parse.quote(i)))
            except Exception: continue
            for x in meta.get("files", []):
                if x.get("name", "").lower().endswith(".iso") and str(x.get("size")) == str(f["size"]) and x.get("sha1", "").lower() == f["sha1"]:
                    ok.append(i); break
        f["copies"] = ok
        print(f"{f['name']} | {f['size']} | {f['sha256']} | {f['sha1']} | copies: {len(ok)} {ok[:6]}")
    print("JSON|" + json.dumps(out))

elif part == "speed":
    name = "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814.iso"
    size = 5144817664
    ids = ["en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814_202411", "windows-11-iot-enterprise-ltsc-2024",
           "en-us_windows_11_iot_enterprise_ltsc_2024", "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814",
           "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814_202603", "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814_202610",
           "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814_202601", "en-us_windows_11_iot_enterprise_ltsc_2024_x64_dvd_f6b14814_202506"]
    urls = []
    for i in ids:
        try:
            meta = json.loads(get("https://archive.org/metadata/" + i))
            f = [x for x in meta.get("files", []) if x.get("sha1", "").lower() == "d5dd0a493b6a9c92f7f2a54bb2fb2544587a15fd"]
            if not f: print("no match", i); continue
            u = "https://archive.org/download/" + i + "/" + urllib.parse.quote(f[0]["name"])
            req = urllib.request.Request(u, headers=dict(UA, Range="bytes=0-0"))
            with urllib.request.urlopen(req, timeout=30) as r: final = r.geturl()
            print(i, "->", urllib.parse.urlparse(final).netloc); urls.append(final)
        except Exception as e: print("fail", i, e)
    def piece(u, a, b):
        req = urllib.request.Request(u, headers=dict(UA, Range=f"bytes={a}-{b}"))
        n = 0
        with urllib.request.urlopen(req, timeout=120) as r:
            while True:
                c = r.read(1 << 20)
                if not c: break
                n += len(c)
        return n
    total = 768 << 20
    for conns, servers in [(6, 1), (12, 1), (16, 1), (6, 3), (12, 3), (18, 3), (12, 6), (24, 6), (32, 8)]:
        if servers > len(urls): continue
        step = total // conns
        t0 = time.time()
        with concurrent.futures.ThreadPoolExecutor(conns) as ex:
            futs = [ex.submit(piece, urls[k % servers], 1000000000 + k * step, 1000000000 + (k + 1) * step - 1) for k in range(conns)]
            got = sum(f.result() for f in futs)
        dt = time.time() - t0
        print(f"{conns:2d} connections on {servers} server(s): {got / dt / 1048576:6.1f} MB/s ({got >> 20} MB in {dt:.1f} s)")

elif part == "zerofs":
    for u in ["https://zerofs.link/f/hgwtupD/"]:
        t = get(u)
        print("===== " + u, len(t), "bytes")
        doms = sorted(set(re.findall(r'(?:src|href)="https?://([^/"]+)', t)))
        print("domains in src/href:", doms)
        for m in re.finditer(r"<script[^>]*>(.*?)</script>", t, re.S):
            s = m.group(1).strip()
            if s: print("--- inline script:", re.sub(r"\s+", " ", s)[:1500])
        for m in re.finditer(r"(fetch|axios|XMLHttpRequest|window\.open|location\.href)[^;]{0,200}", t):
            print("JS:", m.group(0)[:220])
