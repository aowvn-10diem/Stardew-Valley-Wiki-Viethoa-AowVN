#!/usr/bin/env python3
"""CLI: python3 -I wiki_cli.py extract <raw.xml> <thu_muc_i18n> [translatable_params.json]
Tach moi trang ns0 thanh cac doan, gop vao bo nho dich (TM) chia shard theo 2 ky tu dau cua ID:
  <i18n>/tm/<aa>.json = {id: {src, vi, status, kind, n, pages}}
Giu nguyen 'vi'/'status' da co; ID khong con trong nguon duoc danh dau n=0 (obsolete), khong xoa.
Ghi <i18n>/stats.json."""
import collections, json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wikiseg as w
import prune


def words(s):
    return len(re.findall(r"[^\W\d_][\w'’\-]*", w.PH_RE.sub(" ", s)))


def cmd_extract(xml, out, cfgp=None):
    cfg = w.load_cfg(cfgp)
    cur = {}
    for title, text in w.iter_pages(xml):
        for g in w.extract(prune.prune(title, text), cfg):
            e = cur.get(g.id)
            if e is None:
                e = cur[g.id] = {"src": g.src, "kind": g.kind, "n": 0, "pages": []}
            elif e["src"] != g.src:
                raise SystemExit("va cham ID %s" % g.id)
            e["n"] += 1
            if len(e["pages"]) < 3 and title not in e["pages"]:
                e["pages"].append(title)
    shards = collections.defaultdict(dict)
    tmdir = os.path.join(out, "tm")
    os.makedirs(tmdir, exist_ok=True)
    for fn in os.listdir(tmdir):  # nap TM cu
        if fn.endswith(".json"):
            with open(os.path.join(tmdir, fn), encoding="utf-8") as f:
                shards[fn[:2]].update(json.load(f))
    for sid in shards.values():
        for e in sid.values():
            e["n"] = 0
    for i, e in cur.items():
        old = shards[i[:2]].get(i, {})
        shards[i[:2]][i] = {"src": e["src"], "vi": old.get("vi", ""), "status": old.get("status", ""),
                            "kind": e["kind"], "n": e["n"], "pages": e["pages"]}
    for k, d in shards.items():
        with open(os.path.join(tmdir, k + ".json"), "w", encoding="utf-8") as f:
            json.dump(dict(sorted(d.items())), f, ensure_ascii=False, indent=0, sort_keys=False)
    bykind = collections.defaultdict(lambda: [0, 0, 0])
    for e in cur.values():
        k = e["kind"].split(":")[0] if not e["kind"].startswith("param:history") else "history"
        if e["kind"].startswith("param:") and k != "history":
            k = "param"
        b = bykind[k]
        b[0] += 1
        b[1] += words(e["src"])
        b[2] += e["n"]
    st = {"unique_segments": len(cur), "total_occurrences": sum(e["n"] for e in cur.values()),
          "unique_words": sum(words(e["src"]) for e in cur.values()),
          "by_kind": {k: {"unique": v[0], "words": v[1], "occurrences": v[2]} for k, v in sorted(bykind.items())}}
    with open(os.path.join(out, "stats.json"), "w", encoding="utf-8") as f:
        json.dump(st, f, ensure_ascii=False, indent=1)
    print(json.dumps(st, ensure_ascii=False, indent=1))


if __name__ == "__main__":
    if len(sys.argv) >= 4 and sys.argv[1] == "extract":
        cmd_extract(sys.argv[2], sys.argv[3], sys.argv[4] if len(sys.argv) > 4 else None)
    else:
        print(__doc__)
