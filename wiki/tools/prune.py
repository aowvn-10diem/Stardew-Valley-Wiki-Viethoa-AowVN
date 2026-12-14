#!/usr/bin/env python3
"""Cat bot noi dung wiki gop (quyet dinh 11/12/2026): trang lich su phien ban chi giu phien ban moi nhat, xoa cac phien ban truoc.
Ap dung TRUOC khi tach chuoi (collect/wiki_cli) va TRUOC khi ghep ban dich/dung trang. Nguon XML khong bi sua.
Luat o prune_rules.json:
  keep_first_sections: {level, count}  giu phan dau trang + `count` muc dau cap `level` (tinh tu dau trang)
  keep_first_sections_per: {parent_level, level, count}  voi moi muc cap parent_level, giu `count` muc con dau cap `level`
Phan duoi cung toan lien ket ngon ngu/the loai luon duoc giu."""
import json, os, re

HEAD = re.compile(r"^(=+)[^=\n].*?\1[ \t]*$", re.M)
TAIL = re.compile(r"(?:\n(?:\[\[[a-z][a-z-]{1,9}:[^\n]*\]\]|\[\[Category:[^\n]*\]\]|[ \t]*))+\Z", re.I)
RULES_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), "prune_rules.json")


def _heads(text):
    return [(len(m.group(1)), m.start()) for m in HEAD.finditer(text)]


def _drop_ranges_first(text, heads, level, count, lo, hi):
    """Trong [lo,hi): giu `count` muc dau cap `level`, tra ve cac doan can xoa."""
    hs = [(lv, p) for lv, p in heads if lo <= p < hi]
    drops, seen = [], 0
    for i, (lv, p) in enumerate(hs):
        if lv != level:
            continue
        seen += 1
        if seen <= count:
            continue
        end = hi
        for lv2, p2 in hs[i + 1:]:
            if lv2 <= level:
                end = p2
                break
        drops.append((p, end))
    return drops


def prune(title, text, rules=None):
    if rules is None:
        rules = json.load(open(RULES_PATH, encoding="utf-8"))["pages"]
    rule = rules.get(title)
    if not rule:
        return text
    m = TAIL.search(text)
    tail_start = m.start() if m else len(text)
    heads = _heads(text[:tail_start])
    drops = []
    if "keep_first_sections" in rule:
        r = rule["keep_first_sections"]
        drops += _drop_ranges_first(text, heads, r["level"], r["count"], 0, tail_start)
    if "keep_first_sections_per" in rule:
        r = rule["keep_first_sections_per"]
        parents = [p for lv, p in heads if lv == r["parent_level"]]
        bounds = list(zip(parents, parents[1:] + [tail_start]))
        for lo, hi in bounds:
            drops += _drop_ranges_first(text, heads, r["level"], r["count"], lo, hi)
    out, cur = [], 0
    for a, b in sorted(drops):
        if a < cur:
            continue
        out.append(text[cur:a])
        cur = b
    out.append(text[cur:])
    return "".join(out).rstrip("\n") + ("\n" if text.endswith("\n") else "") if False else "".join(out)
