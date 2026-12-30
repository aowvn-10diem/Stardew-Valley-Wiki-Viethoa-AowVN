#!/usr/bin/env python3
"""Render tung trang qua API cua MediaWiki dung rieng, luu HTML, thong ke loi.
Dung: python3 -I render_sweep.py <titles.txt> <outdir> [host:port] [workers]
Loi dang kiem: Script error (Lua), template/module thieu (link do tới Template:/Module:), '{{' chua bung.
'{{#seo:' bi bo qua vi khong cai WikiSEO (chi la metadata)."""
import concurrent.futures as cf, json, os, re, sys, time, urllib.parse, urllib.request

titles_f, outdir = sys.argv[1], sys.argv[2]
host = sys.argv[3] if len(sys.argv) > 3 else "127.0.0.1:8080"
workers = int(sys.argv[4]) if len(sys.argv) > 4 else 4
titles = [l.rstrip("\n") for l in open(titles_f, encoding="utf-8") if l.strip()]
os.makedirs(outdir, exist_ok=True)
SEO = re.compile(r"\{\{#seo:.*?\}\}", re.S)


def one(t):
    u = "http://%s/api.php?%s" % (host, urllib.parse.urlencode(dict(
        action="parse", page=t, prop="text", format="json", disablelimitreport=1, formatversion=2)))
    try:
        d = json.load(urllib.request.urlopen(u, timeout=300))
    except Exception as e:
        return t, "HTTPERR " + str(e)[:80], 0, 0, 0
    if "parse" not in d:
        return t, "NOPARSE " + json.dumps(d)[:100], 0, 0, 0
    h = d["parse"]["text"]
    with open(os.path.join(outdir, re.sub(r"[^\w.-]", "_", t)[:100] + ".html"), "w", encoding="utf-8") as f:
        f.write(h)
    plain = SEO.sub("", re.sub(r"<[^>]+>", "", h))
    return (t, "ok", h.count("Script error"),
            len(re.findall(r'class="new"[^>]*title="(?:Template|Module):|title="(?:Template|Module):[^"]*"[^>]*class="new"', h)),
            len(re.findall(r"\{\{[^}\n]{0,40}", plain)))


t0 = time.time()
with cf.ThreadPoolExecutor(workers) as ex:
    res = list(ex.map(one, titles))
fail = [r for r in res if r[1] != "ok"]
se = [r for r in res if r[2]]
mt = [r for r in res if r[3]]
ux = [r for r in res if r[4]]
print("pages", len(res), "sec", round(time.time() - t0), "http/parse fail", len(fail),
      "script-error pages", len(se), "missing-template pages", len(mt), "unexpanded-braces pages", len(ux))
for name, lst in (("fail", fail), ("script_error", se), ("missing_template", mt), ("unexpanded", ux)):
    for r in lst[:10]:
        print(" ", name, r)
sys.exit(1 if fail or se or mt else 0)
