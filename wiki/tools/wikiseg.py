#!/usr/bin/env python3
"""Tach chuoi can dich khoi wikitext va ghep ban dich tro lai (khong pha markup).

Nguyen tac:
- Moi "doan" (segment) la mot dong chu cua wikitext: thoai/than bai, tieu de, o bang, muc danh sach,
  va gia tri tham so template nam trong danh sach trang (translatable_params.json).
- Markup trong doan (link, in dam/nghieng, template, ref, entity, comment) duoc thay bang ky hieu giu cho:
    ⟦n⟧...⟦/n⟧  cap mo/dong (van dich duoc phan chu o giua)
    ⟦n/⟧        khoi dong (template, entity, comment, link File/Category...)
- ID doan = sha1(chuoi nguon co ky hieu giu cho)[:10]: cung chuoi o nhieu trang dung chung 1 ban dich.
- Ghep lai: doan nao chua co ban dich (hoac ban dich == nguon) thi giu nguyen byte goc.
"""
import hashlib
import json
import re
import sys
import xml.etree.ElementTree as ET

import mwparserfromhell as mw
from mwparserfromhell.nodes import (Argument, Comment, ExternalLink, HTMLEntity, Heading,
                                    Tag, Template, Text, Wikilink)

NS = "{http://www.mediawiki.org/xml/export-0.11/}"
PH_RE = re.compile(r"⟦(/?)(\d+)(/?)⟧")
LIST_MARKS = {"*", "#", ":", ";"}
BLOCK_TAGS = {"table", "tr", "td", "th", "caption", "div", "p", "ul", "ol", "li", "dl", "dd", "dt",
              "blockquote", "center", "tbody", "thead", "tfoot"}
OPAQUE_TAGS = {"nowiki", "pre", "code", "syntaxhighlight", "source", "math", "gallery", "imagemap",
               "templatedata", "timeline", "score", "references", "br", "hr", "ref-opaque"}
OPAQUE_NS = ("file:", "image:", "category:", "media:")
HAS_LETTERS = re.compile(r"[^\W\d_]{2,}")
MAGIC_ONLY = re.compile(r"^(__[A-Z]+__\s*)+$")
INTERWIKI = re.compile(r"^\s*[a-z][a-z-]{1,9}:")  # [[es:Titulo]], [[zh-hans:...]]: lien ket lien ngon ngu/interwiki


class Seg:
    __slots__ = ("start", "end", "src", "open", "close", "opaque", "id", "kind")

    def __init__(self):
        self.open, self.close, self.opaque = {}, {}, {}


# ---- cac "item" trong mot dong: ('t', text, s, e) | ('o', s, e) | ('p', open, close, children, s, e)
# open/close = ('lit', chuoi) hoac ('span', s, e)

def _tag_parts(tag):
    s = str(tag)
    c = str(tag.contents) if tag.contents is not None else ""
    if tag.wiki_markup:
        close = tag.closing_wiki_markup or ""
    else:
        close = "</" + str(tag.closing_tag) + ">"
    return len(s) - len(c) - len(close), len(close)


def _tname(tag):
    return str(tag.tag).strip().lower()


class Extractor:
    def __init__(self, cfg=None):
        self.cfg = {k.lower(): set(v) for k, v in (cfg or {}).items()}
        self.segs = []

    # --- items
    def item_for(self, n, pos):
        t = type(n)
        L = len(str(n))
        if t is Text:
            return ("t", n.value, pos, pos + L)
        if t is Template:
            self.template_params(n, pos)
            return ("o", pos, pos + L)
        if t is Wikilink:
            title = str(n.title)
            if title.strip().lower().startswith(OPAQUE_NS) or title.strip().startswith((":", "#")) or INTERWIKI.match(title):
                return ("o", pos, pos + L)
            if n.text is None:
                tl = len(title)
                ch = [("t", title, pos + 2, pos + 2 + tl)]
                return ("p", ("lit", "[[" + title + "|"), ("lit", "]]"), ch, pos, pos + L)
            ol = 2 + len(title) + 1
            ch = self.inline(n.text.nodes, pos + ol)
            return ("p", ("span", pos, pos + ol), ("span", pos + L - 2, pos + L), ch, pos, pos + L)
        if t is ExternalLink:
            if n.title is None:
                return ("o", pos, pos + L)
            tl = len(str(n.title))
            ol = L - 1 - tl
            ch = self.inline(n.title.nodes, pos + ol)
            return ("p", ("span", pos, pos + ol), ("span", pos + L - 1, pos + L), ch, pos, pos + L)
        if t is Tag:
            name = _tname(n)
            if n.self_closing or n.invalid or name in OPAQUE_TAGS or name in BLOCK_TAGS or n.wiki_markup in LIST_MARKS:
                return ("o", pos, pos + L)
            ol, cl = _tag_parts(n)
            ch = self.inline(n.contents.nodes, pos + ol)
            return ("p", ("span", pos, pos + ol), ("span", pos + L - cl, pos + L), ch, pos, pos + L)
        # Comment, HTMLEntity, Argument, Heading(inline) ...
        return ("o", pos, pos + L)

    def inline(self, nodes, base):
        items, pos = [], base
        for n in nodes:
            items.append(self.item_for(n, pos))
            pos += len(str(n))
        return items

    def template_params(self, tpl, pos):
        keys = self.cfg.get(str(tpl.name).strip().lower())
        if not keys:
            return
        p = pos + 2 + len(str(tpl.name))
        for prm in tpl.params:
            p += 1
            if prm.showkey:
                p += len(str(prm.name)) + 1
            if str(prm.name).strip() in keys:
                self.walk(prm.value.nodes, p, kind="param:%s.%s" % (str(tpl.name).strip().lower(), str(prm.name).strip()))
            p += len(str(prm.value))

    # --- container
    def walk(self, nodes, base, kind="body"):
        run, pos = [], base

        def flush(k):
            if run:
                self.make_segment(list(run), k)
                run.clear()

        for n in nodes:
            L = len(str(n))
            t = type(n)
            if t is Text:
                off = pos
                for part in re.split(r"(\n)", n.value):
                    if part == "\n":
                        flush(kind)
                    elif part:
                        run.append(("t", part, off, off + len(part)))
                    off += len(part)
            elif t is Heading:
                flush(kind)
                self.walk(n.title.nodes, pos + n.level, kind="heading")
            elif t is Tag and n.wiki_markup in LIST_MARKS:
                flush(kind)
            elif t is Tag and _tname(n) in BLOCK_TAGS and not n.self_closing and not n.invalid:
                flush(kind)
                ol, _ = _tag_parts(n)
                self.walk(n.contents.nodes, pos + ol, kind="cell" if _tname(n) in ("td", "th", "caption") else kind)
            else:
                run.append(self.item_for(n, pos))
            pos += L
        flush(kind)

    def make_segment(self, run, kind):
        # bo khoang trang dau/cuoi va comment o hai dau
        def trim():
            while run:
                it = run[0]
                if it[0] == "t":
                    st = it[1].lstrip()
                    if not st:
                        run.pop(0)
                        continue
                    d = len(it[1]) - len(st)
                    run[0] = ("t", st, it[2] + d, it[3])
                elif it[0] == "o" and self.text[it[1]:it[1] + 4] == "<!--":
                    run.pop(0)
                    continue
                break
            while run:
                it = run[-1]
                if it[0] == "t":
                    st = it[1].rstrip()
                    if not st:
                        run.pop()
                        continue
                    d = len(it[1]) - len(st)
                    run[-1] = ("t", st, it[2], it[3] - d)
                elif it[0] == "o" and self.text[it[1]:it[1] + 4] == "<!--":
                    run.pop()
                    continue
                break
        trim()
        if not run:
            return
        g = Seg()
        g.kind = kind
        g.start, g.end = run[0][-2], run[-1][-1]
        out, counter = [], [0]

        def ser(items):
            for it in items:
                if it[0] == "t":
                    out.append(it[1])
                elif it[0] == "o":
                    counter[0] += 1
                    i = counter[0]
                    out.append("⟦%d/⟧" % i)
                    g.opaque[i] = (it[1], it[2])
                else:
                    counter[0] += 1
                    i = counter[0]
                    out.append("⟦%d⟧" % i)
                    g.open[i], g.close[i] = it[1], it[2]
                    ser(it[3])
                    out.append("⟦/%d⟧" % i)
        ser(run)
        g.src = "".join(out)
        plain = PH_RE.sub("", g.src)
        if not HAS_LETTERS.search(plain) or MAGIC_ONLY.match(plain.strip()):
            return
        g.id = hashlib.sha1(g.src.encode("utf-8")).hexdigest()[:10]
        self.segs.append(g)


def extract(text, cfg=None):
    assert "⟦" not in text and "⟧" not in text, "ky hieu giu cho xuat hien trong nguon"
    code = mw.parse(text)
    assert str(code) == text, "parser khong round-trip"
    ex = Extractor(cfg)
    ex.text = text
    ex.walk(code.nodes, 0)
    return ex.segs


def _slice(text, s, e, edits):
    inside = [x for x in edits if x[0] >= s and x[1] <= e]
    top = [x for x in inside if not any(y is not x and y[0] <= x[0] and x[1] <= y[1] and (y[0], y[1]) != (x[0], x[1]) for y in inside)]
    top.sort()
    out, cur = [], s
    for a, b, new in top:
        out.append(text[cur:a])
        out.append(new)
        cur = b
    out.append(text[cur:e])
    return "".join(out)


def ph_signature(s):
    return sorted(m.group(0) for m in PH_RE.finditer(s))


def apply(text, tm, cfg=None, report=None):
    """tm: {id: ban dich}. Tra ve wikitext moi."""
    segs = extract(text, cfg)
    edits = []
    for g in sorted(segs, key=lambda g: g.end - g.start):
        vi = tm.get(g.id)
        if not vi or vi == g.src:
            continue
        if ph_signature(vi) != ph_signature(g.src):
            if report is not None:
                report.setdefault("bad_placeholder", []).append(g.id)
            continue

        def rep(m):
            slash1, num, slash2 = m.group(1), int(m.group(2)), m.group(3)
            if slash2:
                s, e = g.opaque[num]
                return _slice(text, s, e, edits)
            spec = g.close[num] if slash1 else g.open[num]
            if spec[0] == "lit":
                return spec[1]
            return _slice(text, spec[1], spec[2], edits)
        edits.append((g.start, g.end, PH_RE.sub(rep, vi)))
        if report is not None:
            report["applied"] = report.get("applied", 0) + 1
    top = [x for x in edits if not any(y is not x and y[0] <= x[0] and x[1] <= y[1] and (y[0], y[1]) != (x[0], x[1]) for y in edits)]
    return _slice(text, 0, len(text), top)


def iter_pages(xml_path, namespaces=("0",)):
    for ev, el in ET.iterparse(xml_path):
        if el.tag == NS + "page":
            if el.find(NS + "ns").text in namespaces:
                tx = el.find(NS + "revision/" + NS + "text")
                yield el.find(NS + "title").text, (tx.text or "") if tx is not None else ""
            el.clear()


def load_cfg(path):
    if not path:
        return {}
    with open(path, encoding="utf-8") as f:
        return json.load(f)["templates"]


if __name__ == "__main__":
    print(__doc__)
