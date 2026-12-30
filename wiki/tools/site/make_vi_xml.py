#!/usr/bin/env python3
"""Ghep ban dich vao XML xuat cua wiki: moi trang ns0 -> prune -> ap TM -> chen id neo EN vao tieu de muc.
Dung: python3 -I make_vi_xml.py <raw.xml> <i18n_dir> <translatable_params.json> <out.xml>
Tieu de muc da dich se doi id neo (#Tieu_de); de lien ket '#Muc' (giu ten EN) van chay, moi tieu de
duoc them <span id="Ten_EN"></span> truoc chu Viet (cach chuan cua MediaWiki)."""
import sys, os, re, json, collections
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import xml.etree.ElementTree as ET
import mwparserfromhell as mw
import wikiseg as w, prune

NS = "http://www.mediawiki.org/xml/export-0.11/"
HEAD = re.compile(r"^(={1,6})[ \t]*(.*?)[ \t]*\1[ \t]*$", re.M)


def anchor(en_title):
    t = mw.parse(en_title).strip_code().strip()
    t = re.sub(r"\s+", " ", t).replace(" ", "_")
    return t


def inject(en, vi):
    """Chen span id neo EN vao tieu de cua vi theo thu tu xuat hien."""
    ens = list(HEAD.finditer(en))
    vis = list(HEAD.finditer(vi))
    if len(ens) != len(vis):
        return vi, False
    seen = collections.Counter()
    out, last = [], 0
    for e, v in zip(ens, vis):
        a = anchor(e.group(2))
        if not a or "{{" in e.group(2) or "<" in a:
            continue
        seen[a] += 1
        aid = a if seen[a] == 1 else "%s_%d" % (a, seen[a])
        if v.group(2) == e.group(2):
            continue  # khong doi chu -> id giu nguyen
        out.append(vi[last:v.start(2)])
        out.append('<span id="%s"></span>' % aid.replace('"', "&quot;"))
        last = v.start(2)
    out.append(vi[last:])
    return "".join(out), True


def main(xml, i18n, params, outp):
    tm = {}
    for fn in os.listdir(i18n + "/tm"):
        for sid, e in json.load(open(os.path.join(i18n, "tm", fn), encoding="utf-8")).items():
            if e.get("vi"):
                tm[sid] = e["vi"]
    cfg = w.load_cfg(params)
    ET.register_namespace("", NS)
    tree = ET.parse(xml)
    n = mis = 0
    for page in tree.getroot().iter("{%s}page" % NS):
        if page.find("{%s}ns" % NS).text != "0":
            continue
        title = page.find("{%s}title" % NS).text
        te = page.find("{%s}revision/{%s}text" % (NS, NS))
        en = prune.prune(title, te.text or "")
        vi = w.apply(en, tm, cfg, {})
        vi, ok = inject(en, vi)
        mis += (not ok)
        te.text = vi
        n += 1
    tree.write(outp, encoding="utf-8", xml_declaration=True)
    print("trang", n, "so tieu de lech (khong chen neo)", mis)


if __name__ == "__main__":
    main(*sys.argv[1:5])
