#!/usr/bin/env python3
"""Dung site tinh tu HTML MediaWiki da render (ban dich) -> thu muc dist/.
Dung: python3 -I build_site.py <vi.xml> <thu_muc_html> <i18n_dir> <site_dir> <dist_dir>
  <site_dir> chua: assets/ (css, js), site.config.json
Ban dich them trong <i18n_dir> (neu co):
  labels.json   {chu EN: chu Viet}: ap cho ca o/khoi va tung nut chu (hop thong tin, khung dieu huong, mo ta, cau mau);
                khoi co lien ket thi giu nguyen lien ket (tim chu Viet cua tung lien ket trong cau moi), khong khop thi bo qua.
  titles.json   {tieu de EN: tieu de Viet}: H1 (kem ten EN nho), the <title>, trang Tat ca bai viet, tim kiem. Ten tep giu EN.
  sua_cau.json  {chu dang hien: chu moi}: sua ca cau dich do (vd mau 'For X, see Y').
Bien moi truong: IMG_BASE (mac dinh lay tu site.config.json: image_base);
  WIKI_UPDATED (ISO 8601, mac dinh = gio commit HEAD cua repo, khong co git thi gio dung) -> ngay gio cap nhat tren header."""
import sys, os, re, json, html, hashlib, shutil, collections, urllib.parse, subprocess, datetime
import xml.etree.ElementTree as ET
import lxml.html as LH
from lxml import etree

NS = "http://www.mediawiki.org/xml/export-0.11/"
# Font khong co chu Viet dung san (o, e, a + dau thanh): trinh duyet ghep dau tach roi, vd "so´ng" (TemplateStyles Quote cua wiki goc dung Georgia nghieng)
FONT_THIEU_VIET = re.compile(r"""\s*(?:"(?:Georgia|Trebuchet MS)"|'(?:Georgia|Trebuchet MS)'|&quot;(?:Georgia|Trebuchet MS)&quot;|Georgia|Trebuchet MS)\s*,""", re.I)


def sua_font_viet(h):
    """Bo font thieu chu Viet khoi moi khai bao font-family; chuan hoa NFC. Tra (html moi, so khai bao da sua)."""
    import unicodedata
    n = [0]

    def fix(m):
        decl, k = FONT_THIEU_VIET.subn("", m.group(0))
        n[0] += 1 if k else 0
        return decl
    h = re.sub(r"font-family\s*:(?:&quot;|[^;}<])*", fix, h)
    return unicodedata.normalize("NFC", h), n[0]
ORIG = "https://stardewvalleywiki.com/"
SKIP_PREFIX = ("File:", "Category:", "Special:", "Template:", "Module:", "Help:", "MediaWiki:", "User:", "Talk:")


# Hat giong o Sieu Thi Joja: wiki goc chi ghi gia chua co the thanh vien. Co the thi ngang gia Tiem Pierre (rieng Hat Huong Duong 100g),
# tuc la bo phan tang 25% (trang JojaMart). Gia Joja da lam tron xuong nen lam tron len khi doi nguoc.
JOJA = re.compile(r'(w/JojaMart\.html">[^<]*</a>(?:\s|:|<[^>]*>)*)(\d[\d.]*)g(?! \(thành viên)')


def gia_thanh_vien(title, h):
    if title in ("Crops", "The Cave"):
        h = h.replace("(Loved gift)", "(quà yêu thích)")
    if title != "Crops" and not re.search(r" (Seeds|Starter|Bulb)$", title):
        return h
    return JOJA.sub(lambda m: "%s%sg (thành viên %dg)" % (m[1], m[2], -(-int(m[2].replace(".", "")) * 4 // 5)), h)


def slug(title):
    s = title.replace(" ", "_")
    return re.sub(r"[^A-Za-z0-9_.\-()]", lambda m: "~%x" % ord(m.group(0)), s)


def sprite_url(base, name):
    n = name.replace(" ", "_")
    h = hashlib.md5(n.encode("utf-8")).hexdigest()
    return "%s/%s/%s" % (h[0], h[:2], urllib.parse.quote(n))


def load_titles(xml):
    out = []
    for ev, el in ET.iterparse(xml):
        if el.tag == "{%s}page" % NS:
            if el.find("{%s}ns" % NS).text == "0":
                out.append(el.find("{%s}title" % NS).text)
            el.clear()
    return out


def render_name(t):  # trung voi render_sweep.py
    return re.sub(r"[^\w.-]", "_", t)[:100] + ".html"


def fold(s):
    import unicodedata
    s = s.replace("đ", "d").replace("Đ", "D")
    return "".join(c for c in unicodedata.normalize("NFD", s) if unicodedata.category(c) != "Mn")


RX_CO_DAU = re.compile(r"[àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ]", re.I)

class Site:
    def __init__(self, titles, labels, cfg, vtitles=None, fixes=None, manh=None):
        self.titles = set(titles)
        # dich tung manh chu trong mot khoi sinh tu mau (sua_manh.json): {khoa: {chu manh EN: chu Viet}}
        # khoa = cac manh tieng Anh cua khoi noi bang "|" (khong doi khi phan tieng Viet cua khoi doi)
        self.manh = manh or {}
        self.manh_vocab = {p for s in self.manh for p in s.split("|")}
        self.vtitles = vtitles or {}  # tieu de bai: {ten EN: ten Viet} (titles.json, goi G2)
        self.fixes = fixes or {}  # sua ca cau: {chu dang hien: chu moi} (sua_cau.json, goi G6)
        # khop loi: chu dang hien co the doi hoa/thuong hoac dau cau sau khi sua TM, nen tra them theo dang rut gon
        self.fixes_cf = {self._cf(k): v for k, v in self.fixes.items()}
        self.stat = collections.Counter()
        self.tnorm = {t.replace(" ", "_"): t for t in titles}
        self.labels = labels
        self.cfg = cfg
        self.base = cfg.get("image_base", "img").rstrip("/")

    # ---- lien ket ----
    def href_to_title(self, href):
        h = html.unescape(href)
        if h.startswith("/index.php/"):
            t, _, frag = h[len("/index.php/"):].partition("#")
            return urllib.parse.unquote(t), frag
        if h.startswith("#"):
            return None, h[1:]
        return None, None

    def transform(self, frag_html, title, en_html=None):
        frag_html = re.sub(r"\{\{#seo:.*?\}\}", "", frag_html, flags=re.S)
        root = LH.fragment_fromstring(frag_html, create_parent="div")
        en_ids = re.findall(r'<h[2-6][^>]*><span class="mw-headline" id="([^"]+)"', en_html) if en_html else []
        # bo muc luc MW, nut sua, khung lien ket ngon ngu
        for el in root.xpath('//*[@id="toc"] | //*[contains(@class,"mw-editsection")] | //link[@rel="mw-deduplicated-inline-style"] | //meta'):
            el.getparent().remove(el)
        for a in root.xpath('//a[contains(@class,"new")]'):
            t = a.get("title", "")
            if re.match(r"^(De|Es|Fr|It|Ja|Ko|Hu|Pt|Ru|Tr|Zh|Pl|Cs|Nl|Sv|Uk):", t):
                a.set("data-lang", "1")
        for p in root.xpath('//p[.//a[@data-lang]]'):
            others = [x for x in p.iter("a") if x.get("data-lang") is None]
            txt = re.sub(r"\s+", "", "".join(p.itertext()))
            lang = "".join(re.sub(r"\s+", "", "".join(x.itertext())) for x in p.iter("a") if x.get("data-lang"))
            if not others and txt == lang and p.getparent() is not None:
                p.getparent().remove(p)
        # tieu de: h2/h3.. dung id tren span.mw-headline
        for hd in root.xpath("//h2|//h3|//h4|//h5|//h6"):
            sp = hd.find('span[@class="mw-headline"]')
            if sp is not None and sp.get("id"):
                hd.set("id", sp.get("id"))
                inner = html.escape(sp.text or "", quote=False) + "".join(LH.tostring(c, encoding="unicode") for c in sp)
                for c in list(hd):
                    hd.remove(c)
                tmp = LH.fragment_fromstring("<x>" + inner + "</x>")
                hd.text = tmp.text
                for c in list(tmp):
                    hd.append(c)
        # giu id neo cua ban EN (lien ket #Muc tu bai khac va tu wiki goc van chay)
        hds = root.xpath("//h2[@id]|//h3[@id]|//h4[@id]|//h5[@id]|//h6[@id]")
        if en_ids and len(en_ids) == len(hds):
            have = set(root.xpath("//@id"))
            for hd, eid in zip(hds, en_ids):
                eid = html.unescape(eid)
                if hd.get("id") != eid and eid not in have:
                    sp = etree.Element("span"); sp.set("id", eid)
                    sp.tail = hd.text; hd.text = None
                    hd.insert(0, sp); have.add(eid)
        # nhan giao dien (N7): khop ca phan tu
        for el in root.xpath("//th|//td[@id='infoboxsection']"):
            if el.find(".//img") is not None:
                continue
            raw = re.sub(r"\s+", " ", el.text_content()).strip()
            vi = self.labels.get(raw)
            if vi and not len(el.xpath(".//a")) and not len(el.xpath(".//*[not(self::span)]")):
                for c in list(el):
                    el.remove(c)
                el.text = vi
        # hinh anh
        for sp in root.xpath('//span[contains(@class,"mw-broken-media")]'):
            name = self.file_name(sp) or re.sub(r"^File:", "", (sp.text_content() or "").strip())
            if not name:
                continue
            img = etree.Element("img")
            img.set("data-img", sprite_url(self.base, name))  # JS ghep voi image_base trong site.config.json
            img.set("alt", "")
            img.set("title", re.sub(r"\.\w+$", "", name))
            img.set("loading", "lazy")
            img.set("decoding", "async")
            img.set("class", "spr")
            w = sp.get("data-width")
            if w and w.isdigit():
                img.set("width", w)
            h = sp.get("data-height")
            if h and h.isdigit():
                img.set("height", h)
            outer = sp
            par = sp.getparent()
            if par is not None and par.tag == "a":
                outer = par
                par = par.getparent()
            if par is not None and par.tag == "span" and (par.get("typeof") or "").find("mw:") >= 0:
                outer = par
                par = par.getparent()
            img.tail = outer.tail
            par.replace(outer, img)
        # lien ket
        for a in root.xpath("//a[@href]"):
            href = a.get("href")
            if href.startswith("http"):
                a.set("rel", "noopener")
                a.set("target", "_blank")
                continue
            if href.startswith("#"):
                continue
            t, frag = self.href_to_title(href)
            if t is None and href.startswith("/index.php?"):
                self.unwrap(a); continue
            if t is None:
                self.unwrap(a); continue
            t = t.replace("_", " ")
            if t.startswith(SKIP_PREFIX) or t not in self.titles:
                self.unwrap(a)
                continue
            a.set("href", "{{ROOT}}w/%s.html%s" % (slug(t), ("#" + frag) if frag else ""))
            for k in ("title", "class"):
                if k in a.attrib and k != "class":
                    del a.attrib[k]
        # doan <p> chi co khoang trang (vd ngay sau hop thong tin) tao khoang trong thua -> bo (sua giao dien 12/2026 #7)
        for p in root.xpath("//p[not(*)]"):
            if not (p.text or "").strip() and p.getparent() is not None:
                prev = p.getprevious()
                if p.tail:
                    if prev is not None:
                        prev.tail = (prev.tail or "") + p.tail
                    else:
                        p.getparent().text = (p.getparent().text or "") + p.tail
                p.getparent().remove(p)
        # bang
        for tb in root.xpath("//table"):
            self.table(tb)
        # khoa sap xep cua mau lot ra thanh chu an (data-sort-value=...): bo han, khong de pagefind lap chi muc
        for sp in root.xpath('//span[contains(@style,"display: none") or contains(@style,"display:none")]'):
            if sp.text_content().lstrip().startswith("data-sort-value=") and sp.getparent() is not None:
                par = sp.getparent()
                if sp.tail:
                    prev = sp.getprevious()
                    if prev is not None:
                        prev.tail = (prev.tail or "") + sp.tail
                    else:
                        par.text = (par.text or "") + sp.tail
                par.remove(sp)
        self.apply_text(root)
        self.quy_uoc(root, title)
        self.apply_manh(root)
        self.mau_tieng_anh(root)
        return root

    # ---- quy uoc trinh bay (12/2026): so 1.000, gio 24h, tien "g"; bo qua muc Lich su (giu tieng Anh, TN26) ----
    TRANG_LICH_SU = ("Version History", "Mobile Version History", "Console Version History")
    RX_THAP_PHAN = re.compile(r"(?<![\d.,])(\d+)\.(\d{1,2})(?=\s?(?:%|x\b|×))")
    RX_NGHIN = re.compile(r"(?<![\d.,\w])([1-9]\d{0,2})((?:,\d{3})+)(?![\d,]|\.\d)")
    RX_GIO = re.compile(r"\b(\d{1,2})(?::(\d\d))? ?(SA|CH|AM|PM|am|pm|a\.m\.|p\.m\.)(?![\w.])")
    RX_DONG = re.compile(r"(\d[\d.,]*)\s?đ(?![\wÀ-ỹ])")

    @staticmethod
    def _gio24(m):
        h = int(m.group(1)); mi = m.group(2) or "00"; ap = m.group(3).upper().replace(".", "")
        if h > 12:
            return m.group(0)
        pm = ap in ("PM", "CH")
        if pm and h != 12:
            h += 12
        if not pm and h == 12:
            h = 0
        return "%d:%s" % (h, mi)

    def _qu(self, s):
        if not s or not any(ch.isdigit() for ch in s):
            return s
        t = self.RX_THAP_PHAN.sub(r"\1,\2", s)
        t = self.RX_NGHIN.sub(lambda m: m.group(1) + m.group(2).replace(",", "."), t)
        t = self.RX_GIO.sub(self._gio24, t)
        t = self.RX_DONG.sub(r"\1g", t)
        if t != s:
            self.stat["quy_uoc"] += 1
        return t

    MANH_KHOI = ("p", "li", "td", "th", "dd", "dt", "caption", "blockquote", "figcaption", "div", "span", "h2", "h3", "h4")
    MANH_BO = ("code", "pre", "kbd", "style", "script")

    def _manh_nodes(self, el):
        """Cac nut chu (phan tu, 'text'|'tail') trong khoi, theo thu tu, bo qua ma/style."""
        out = []
        def walk(e):
            if e.tag in self.MANH_BO:
                return
            if e.text:
                out.append((e, "text"))
            for c in e:
                if isinstance(c.tag, str):
                    walk(c)
                if c.tail:
                    out.append((c, "tail"))
        walk(el)
        return out

    def apply_manh(self, root):
        if not self.manh:
            return
        for el in root.iter():
            if not isinstance(el.tag, str) or el.tag not in self.MANH_KHOI:
                continue
            if el.xpath(".//p|.//li|.//td|.//th|.//table|.//div|.//ul|.//ol|.//dl"):
                continue
            nodes = self._manh_nodes(el)
            keys = [self._ws(getattr(n, a)) for n, a in nodes]
            sig = "|".join(k for k in keys if k in self.manh_vocab)
            d = self.manh.get(sig)
            if d is None:
                continue
            for (n, a), k in zip(nodes, keys):
                if k in d:
                    s = getattr(n, a)
                    lead = s[:len(s) - len(s.lstrip())]
                    trail = s[len(s.rstrip()):]
                    v = d[k]
                    setattr(n, a, (lead + v + trail) if v else (lead if lead else trail))
            self.stat["manh_khoi"] += 1
        # nut don le nam trong khoi co the con (vd loi thoai co <p> ben trong): chi khop nguyen ca nut
        for el in root.iter():
            if not isinstance(el.tag, str) or el.tag in self.MANH_BO:
                continue
            if any(a.tag in self.MANH_BO for a in el.iterancestors()):
                continue
            for attr in ("text", "tail"):
                s = getattr(el, attr)
                if not s:
                    continue
                k = self._ws(s)
                d = self.manh.get(k)
                if not d or "|" in k or k not in d:
                    continue
                lead = s[:len(s) - len(s.lstrip())]
                trail = s[len(s.rstrip()):]
                setattr(el, attr, lead + d[k] + trail)
                self.stat["manh_nut"] += 1

    # chu tieng Anh do mau cua wiki goc sinh ra (khong nam trong ban dich): dich theo khuon
    RX_SUA_LAN_CUOI = re.compile(r"Last edited by \[\[User:(?:imported>)?([^|\]]+)\|[^\]]*\]\] on (\d{4})-(\d\d)-(\d\d) (\d\d:\d\d):\d\d\.")
    RX_SAP_RA = re.compile(r"As of the upcoming Stardew Valley ([\d.]+):")
    def mau_tieng_anh(self, root):
        for sp in root.xpath('//*[contains(concat(" ",normalize-space(@class)," ")," mw-ext-cite-error ")]'):
            par = sp.getparent()
            if par is None:
                continue
            if sp.tail:
                prev = sp.getprevious()
                if prev is not None:
                    prev.tail = (prev.tail or "") + sp.tail
                else:
                    par.text = (par.text or "") + sp.tail
            par.remove(sp)
            if par.tag == "p" and not len(par) and not (par.text or "").strip() and par.getparent() is not None:
                par.getparent().remove(par)
            self.stat["bo_loi_cite"] += 1
        for el in root.iter():
            if not isinstance(el.tag, str) or el.tag in self.MANH_BO:
                continue
            for attr in ("text", "tail"):
                s = getattr(el, attr)
                if not s:
                    continue
                t = self.RX_SUA_LAN_CUOI.sub(lambda m: "Sửa lần cuối bởi %s lúc %s ngày %s/%s/%s." % (m.group(1), m.group(5), m.group(4), m.group(3), m.group(2)), s)
                t = self.RX_SAP_RA.sub(lambda m: "Từ bản Stardew Valley %s sắp ra mắt:" % m.group(1), t)
                if t.strip() == "Under Construction":
                    t = t.replace("Under Construction", "Đang hoàn thiện")
                if t != s:
                    setattr(el, attr, t)
                    self.stat["mau_tieng_anh"] += 1
        # mao tu "The" con sot truoc lien ket da dich trong cau tieng Viet (vd chu thich anh "The <a>Tay Sai</a> ben trong ...")
        lich_su = self._muc_lich_su(root)
        for a in root.iter("a"):
            par = a.getparent()
            if par is None or par in lich_su or a.getprevious() is not None:
                continue
            if (par.text or "").strip() != "The" or not RX_CO_DAU.search(a.tail or ""):
                continue
            par.text = par.text[:len(par.text) - len(par.text.lstrip())]
            self.stat["mau_tieng_anh"] += 1

    def quy_uoc(self, root, title):
        if title in self.TRANG_LICH_SU:
            return
        skip = False
        box = root.xpath("//div[contains(concat(' ', @class, ' '), ' mw-parser-output ')]")
        box = box[0] if box else root
        for top in list(box):
            if not isinstance(top.tag, str):
                continue
            if top.tag == "h2":
                txt = re.sub(r"\s+", " ", top.text_content()).strip().lower()
                skip = txt in ("lịch sử", "history", "lịch sử phiên bản", "lịch sử cập nhật")
            if skip:
                continue
            for el in top.iter():
                if not isinstance(el.tag, str):
                    continue
                if el.tag in ("script", "style", "code", "pre", "kbd") or el.xpath("ancestor::code|ancestor::pre|ancestor::kbd"):
                    el_tail_only = True
                else:
                    el_tail_only = False
                if not el_tail_only:
                    el.text = self._qu(el.text)
                if el is not top:
                    par = el.getparent()
                    if par is not None and not par.xpath("ancestor-or-self::code|ancestor-or-self::pre|ancestor-or-self::kbd"):
                        el.tail = self._qu(el.tail)
        box.text = self._qu(box.text)

    # ---- nhan / cau sua (labels.json, sua_cau.json) tren nut chu va ca khoi ----
    BLOCKS = ("p", "li", "td", "th", "dd", "dt", "caption", "div", "blockquote", "span")
    INLINE = ("a", "b", "i", "span", "small", "sup", "sub", "em", "strong", "abbr", "font", "br", "code")

    @staticmethod
    def _ws(s):
        return re.sub(r"\s+", " ", s).strip()

    @staticmethod
    def _cf(s):
        return re.sub(r"[^\w]+", "", (s or "").casefold())

    def _swap(self, s, table):
        k = self._ws(s)
        v = table.get(k) if k else None
        if v is None or v == k:
            return None
        lead = s[:len(s) - len(s.lstrip())]
        trail = s[len(s.rstrip()):]
        return lead + v + trail

    def _muc_lich_su(self, root):
        """Tap phan tu nam trong muc Lich su (TN26: giu cau tieng Anh, chi doi ten rieng)."""
        out = set()
        for h in root.xpath('.//h2[span[@id="History"]]'):
            sib = h.getnext()
            while sib is not None and sib.tag != "h2":
                out.update(e for e in sib.iter() if isinstance(e.tag, str))
                sib = sib.getnext()
        return out

    def apply_text(self, root):
        ls = self._muc_lich_su(root)
        # 1) ca khoi: khop chu cua ca phan tu (gom chu cac the con dang dong)
        for el in list(root.iter()):
            if not isinstance(el.tag, str) or el.tag not in self.BLOCKS or el.get("data-tx"):
                continue
            if any(isinstance(c.tag, str) and c.tag not in self.INLINE for c in el.iter() if c is not el):
                continue
            if el.xpath("ancestor::*[@data-tx]"):
                continue
            full = self._ws(el.text_content())
            if not full:
                continue
            vi = self.fixes.get(full) or self.labels.get(full) or self.fixes_cf.get(self._cf(full))
            if not vi or vi == full:
                continue
            if el in ls and full[:1].islower():
                continue
            kids = [c for c in el if isinstance(c.tag, str)]
            if not kids:
                el.text = vi; el.set("data-tx", "1"); self.stat["khoi"] += 1
                continue
            if self.relink(el, kids, vi) or self.relink_rest(el, full, vi):
                self.stat["khoi_giu_lien_ket"] += 1
            else:
                self.stat["khoi_bo_qua_lien_ket"] += 1
        # 2) tung nut chu
        for el in root.iter():
            if not isinstance(el.tag, str) or el.tag in ("script", "style"):
                continue
            if el.get("data-tx") or el.xpath("ancestor::*[@data-tx]"):
                continue
            if el in ls and ((el.text or "").strip()[:1].islower()):
                pass
            elif el.text:
                v = self._swap(el.text, self.labels)
                if v is not None:
                    el.text = v; self.stat["nut"] += 1
            if el.tail and el.getparent() is not None and not el.getparent().get("data-tx") and not (el in ls and el.tail.strip()[:1].islower()):
                v = self._swap(el.tail, self.labels)
                if v is not None:
                    el.tail = v; self.stat["nut"] += 1
        for el in root.xpath("//*[@data-tx]"):
            del el.attrib["data-tx"]

    def relink_rest(self, el, full, vi):
        """Khoi co phan dau giong nhau (vd '↑ 2.0 2.1 ' cua chu thich): dich phan con lai trong the con chua no."""
        n = 0
        while n < min(len(full), len(vi)) and full[n] == vi[n]:
            n += 1
        n = full.rfind(" ", 0, n + 1) + 1 if n < len(full) else n
        rest_en, rest_vi = full[n:].strip(), vi[n:].strip()
        if not rest_en or not rest_vi:
            return False
        for d in el.iter():
            if d is el or not isinstance(d.tag, str) or self._ws(d.text_content()) != rest_en:
                continue
            kids = [c for c in d if isinstance(c.tag, str)]
            if not kids:
                d.text = rest_vi
            elif not self.relink(d, kids, rest_vi):
                return False
            el.set("data-tx", "1")
            return True
        return False

    def relink(self, el, kids, vi):
        """Thay chu ca khoi nhung giu cac the con (lien ket...): tim chu Viet cua tung the con trong cau moi.
        Lam tren ban sao, chi ghi vao khi khop het (khong bao gio lam mat lien ket)."""
        import copy
        cp = copy.deepcopy(el)
        if not self._relink(cp, [c for c in cp if isinstance(c.tag, str)], vi):
            return False
        for c in list(el):
            el.remove(c)
        el.text = cp.text
        for c in list(cp):
            el.append(c)
        el.set("data-tx", "1")
        return True

    def _cands(self, c, vi, pos):
        en = self._ws(c.text_content())
        cands = [x for x in (self.vtitles.get(en), self.labels.get(en), self.fixes.get(en), en) if x]
        if c.tag == "a" and "w/" in c.get("href", ""):
            t = urllib.parse.unquote(c.get("href").split("w/", 1)[1].split(".html")[0]).replace("_", " ")
            t = re.sub(r"~([0-9a-f]{2})", lambda m: chr(int(m.group(1), 16)), t)
            tv = self.vtitles.get(t)
            if tv:
                if "#" in en:
                    m = re.compile(re.escape(tv) + r"#[^.,;:!?)]*", re.I).search(vi, pos)
                    if m:
                        cands.insert(0, m.group(0).rstrip())
                cands.append(tv)
        return cands

    def _relink(self, el, kids, vi):
        pos, parts = 0, []
        for c in kids:
            if c.tag == "br":
                return False
            hit = None
            vl = vi.lower()
            for x in self._cands(c, vi, pos):
                i = vi.find(x, pos)
                if i < 0 and len(x.lower()) == len(x):
                    i = vl.find(x.lower(), pos)  # khong phan biet hoa thuong, lay dung chu trong cau moi
                    x = vi[i:i + len(x)] if i >= 0 else x
                if i >= 0 and (hit is None or i < hit[0] or (i == hit[0] and len(x) > len(hit[1]))):
                    hit = (i, x)
            if hit is None:
                return False
            parts.append((hit[0], hit[1], c)); pos = hit[0] + len(hit[1])
        el.text = vi[:parts[0][0]]
        for n, (i, x, c) in enumerate(parts):
            sub = [g for g in c if isinstance(g.tag, str)]
            if sub:
                if not self._relink(c, sub, x):
                    return False
            else:
                c.text = x
            end = parts[n + 1][0] if n + 1 < len(parts) else len(vi)
            c.tail = vi[i + len(x):end]
        return True

    @staticmethod
    def file_name(sp):
        """Ten tep that cua anh hong (sua giao dien 12/2026).
        Chu trong span.mw-broken-media la CHU THICH/alt neu bai co ghi (vd gallery 'Clinic Interior.png|Clinic Interior'
        hay [[File:Recipe.png|48]] -> '48'), khong phai ten tep -> data-img thieu duoi .png, anh loi va bi an
        (147 trang, 535 anh). Ten that nam o the <a> cha: href ...&wpDestFile=Ten.png hoac title="File:Ten.png"."""
        a = sp.getparent()
        if a is None or a.tag != "a":
            return None
        q = urllib.parse.parse_qs(urllib.parse.urlsplit(html.unescape(a.get("href", ""))).query)
        if q.get("wpDestFile"):
            return q["wpDestFile"][0].replace("_", " ").strip()
        t = a.get("title", "")
        if t.startswith("File:"):
            return t[5:].strip()
        return None

    def unwrap(self, a):
        par = a.getparent()
        if par is None:
            return
        idx = par.index(a)
        txt = a.text or ""
        kids = list(a)
        tail = a.tail or ""
        prev = a.getprevious()
        if txt:
            if prev is None:
                par.text = (par.text or "") + txt
            else:
                prev.tail = (prev.tail or "") + txt
        for i, c in enumerate(kids):
            par.insert(idx + i, c)
        if kids:
            kids[-1].tail = (kids[-1].tail or "") + tail
        else:
            if txt:
                if prev is None:
                    par.text = (par.text or "") + tail
                else:
                    prev.tail = (prev.tail or "") + tail
            else:
                if prev is None:
                    par.text = (par.text or "") + tail
                else:
                    prev.tail = (prev.tail or "") + tail
        par.remove(a)

    def table(self, tb):
        cls = tb.get("class", "")
        # Chi lay hang cua CHINH bang nay (sua giao dien 12/2026): truoc day ".//tr" lay ca hang cua bang con long ben trong,
        # va ".//table//table" chi bat bang long 2 tang -> bang bo cuc (vd "Lich kham benh" xep 4 mua thanh 4 cot, moi o
        # chua 1 bang con) bi gan nham "cards" + nhan "Ngay/Dan lang/Thoi gian" cua bang con, vo hoan toan tren dien thoai.
        rows = tb.xpath("./tr|./tbody/tr|./thead/tr|./tfoot/tr")
        nested = bool(tb.xpath(".//table"))
        simple = bool(rows) and not tb.xpath(".//*[@rowspan or @colspan]") and not nested \
            and "infobox" not in cls and not tb.xpath("ancestor::table")
        head = None
        if simple:
            hr = [r for r in rows if r.xpath("./th") and not r.xpath("./td")]
            if hr:
                head = [re.sub(r"\s+", " ", th.text_content()).strip() for th in hr[0].xpath("./th")]
        if head and len([r for r in rows if r.xpath("./td")]) < 3:
            head = None  # bang it dong: giu dang bang, cuon ngang neu rong
        wrap = etree.Element("div")
        # "layout": bang chi dung de xep cac bang con canh nhau (khong phai bang du lieu) -> tren dien thoai xep doc (site.css)
        layout = nested and "wikitable" not in cls and not tb.xpath("ancestor::table") and "infobox" not in cls \
            and tb.get("id") not in ("infoboxtable", "navbox") and not tb.xpath("ancestor::*[@id='infoboxborder']")
        wrap.set("class", "tbl-wrap" + (" cards" if head else "") + (" layout" if layout else ""))
        par = tb.getparent()
        if par is None:
            return
        wrap.tail = tb.tail
        tb.tail = None
        par.replace(tb, wrap)
        wrap.append(tb)
        if head:
            for r in rows:
                tds = r.xpath("./td")
                if not tds:
                    continue
                if len(tds) == len(head):
                    for td, lab in zip(tds, head):
                        td.set("data-label", lab)
                else:
                    wrap.set("class", "tbl-wrap")  # khong dong nhat -> cuon ngang
                    break

    # ---- muc luc ----
    def toc(self, root):
        items = []
        for hd in root.xpath("//h2|//h3"):
            i = hd.get("id")
            if not i:
                continue
            txt = re.sub(r"\s+", " ", hd.text_content()).strip()
            items.append((int(hd.tag[1]), i, txt))
        return items


def main(xml, htmldir, i18n, sitedir, dist, enhtml=None):
    cfg = json.load(open(os.path.join(sitedir, "site.config.json"), encoding="utf-8"))
    if os.environ.get("IMG_BASE"):
        cfg["image_base"] = os.environ["IMG_BASE"]
    labels = json.load(open(os.path.join(i18n, "labels.json"), encoding="utf-8"))
    titles = load_titles(xml)
    opt = lambda n: json.load(open(os.path.join(i18n, n), encoding="utf-8")) if os.path.exists(os.path.join(i18n, n)) else {}
    vt = opt("titles.json")
    site = Site(titles, labels, cfg, vt, opt("sua_cau.json"), opt("sua_manh.json"))
    if os.path.exists(dist):
        shutil.rmtree(dist)
    os.makedirs(os.path.join(dist, "w"))
    shutil.copytree(os.path.join(sitedir, "assets"), os.path.join(dist, "assets"))
    shell = open(os.path.join(sitedir, "shell.html"), encoding="utf-8").read()
    upd = updated_at(sitedir)
    vh = hashlib.sha1(upd[0].encode())
    for n in ("site.css", "site.js", "game/chicken.png"):
        vh.update(open(os.path.join(sitedir, "assets", n), "rb").read())
    ver = vh.hexdigest()[:10]
    shell = fill_common(shell, ver, upd)
    seen = {}
    wc = collections.Counter()
    outpages, pageids = {}, {}
    index = []
    missing = 0
    fontfix = 0
    for t in titles:
        f = os.path.join(htmldir, render_name(t))
        if not os.path.exists(f):
            missing += 1
            continue
        s = slug(t)
        if s in seen:
            print("TRUNG slug", t, seen[s])
        seen[s] = t
        fe = os.path.join(enhtml, render_name(t)) if enhtml else None
        en_h = open(fe, encoding="utf-8").read() if fe and os.path.exists(fe) else None
        root = site.transform(open(f, encoding="utf-8").read(), t, en_h)
        toc = site.toc(root)
        body = "".join(LH.tostring(c, encoding="unicode") if not isinstance(c, str) else c for c in root)
        body = (root.text or "") + body
        body, k = sua_font_viet(body)
        fontfix += k
        tochtml = ""
        if len(toc) >= 3:
            tochtml = toc_html(toc)
        plain = re.sub(r"\s+", " ", root.text_content()).strip()
        wc.update(w.lower() for w in re.findall(r"[^\W\d_]+", plain))
        tv = vt.get(t) or t
        ent = {"t": tv, "u": "w/%s.html" % s, "x": plain[:160]}
        if tv != t:
            ent["e"] = t
        index.append(ent)
        orig = ORIG + urllib.parse.quote(t.replace(" ", "_"))
        h1 = html.escape(tv) + ((' <small class="pg-en" lang="en">%s</small>' % html.escape(t)) if tv != t else "")
        body = '<h1 class="pg-title" data-pagefind-meta="title">%s</h1>\n%s' % (h1, body)
        page = (shell.replace("{{PFATTR}}", "data-pagefind-body").replace("{{TITLE}}", html.escape(tv if tv == t else "%s (%s)" % (tv, t))).replace("{{BODY}}", body).replace("{{TOC}}", tochtml)
                .replace("{{ORIG}}", orig).replace("{{PAGEKIND}}", "article"))
        page = gia_thanh_vien(t, page.replace("{{ROOT}}", "../"))
        outpages[s + ".html"] = page
        pageids[s + ".html"] = {html.unescape(x) for x in re.findall(r'\bid="([^"]+)"', page)}
    # neo khong con (do cat lich su phien ban, hoac loi san co cua wiki goc) -> ve dau trang thay vi neo chet
    fixed = [0, 0]
    def fixlink(m):
        tgt, frag = m.group(1), m.group(2)
        fixed[0] += 1
        if urllib.parse.unquote(html.unescape(frag)) in pageids.get(tgt, ()):
            return m.group(0)
        fixed[1] += 1
        return 'href="../w/%s"' % tgt
    for fn, page in outpages.items():
        page = re.sub(r'href="\.\./w/([^"#]+\.html)#([^"]+)"', fixlink, page)
        open(os.path.join(dist, "w", fn), "w", encoding="utf-8").write(page)
    print("lien ket neo lien bai", fixed[0], "-> ve dau trang", fixed[1])
    print("nhan/cau sua da ap:", dict(site.stat), "tieu de Viet:", sum(1 for t in seen.values() if vt.get(t)))
    # A-Z
    by = collections.defaultdict(list)
    for t in sorted(seen.values(), key=lambda x: fold(vt.get(x) or x).lower()):
        c = fold((vt.get(t) or t)[0]).upper()
        by[c if c.isalpha() else "#"].append(t)
    az = ['<h1 class="pg-title">Tất cả bài viết</h1><p class="lead">%d bài, xếp theo tên tiếng Việt; tên tiếng Anh ghi kèm để dễ tra (đường dẫn trang giữ nguyên tiếng Anh nên liên kết không gãy).</p>' % len(seen)]
    az.append('<nav class="azbar">' + "".join('<a href="#az-%s">%s</a>' % (k, k) for k in sorted(by)) + "</nav>")
    for k in sorted(by):
        az.append('<h2 id="az-%s">%s</h2><ul class="azlist">' % (k, k) + "".join(
            '<li><a href="w/%s.html">%s</a>%s</li>' % (slug(t), html.escape(vt.get(t) or t), (' <small lang="en">%s</small>' % html.escape(t)) if vt.get(t) and vt[t] != t else "") for t in by[k]) + "</ul>")
    write_simple(dist, "tat-ca.html", "Tất cả bài viết", "\n".join(az), shell, "")
    # trang chu
    home = open(os.path.join(sitedir, "home.html"), encoding="utf-8").read()
    home = re.sub(r"\{\{LINK:([^}]+)\}\}", lambda m: "w/%s.html" % slug(m.group(1)) if m.group(1) in seen.values() else "tat-ca.html", home)
    write_simple(dist, "index.html", "", home, shell, "home")
    dl = open(os.path.join(sitedir, "tai-ve.html"), encoding="utf-8").read()
    write_simple(dist, "tai-ve.html", "Tải bản Việt hóa", dl, shell, "")
    write_simple(dist, "tim-kiem.html", "Tìm kiếm", open(os.path.join(sitedir, "tim-kiem.html"), encoding="utf-8").read(), shell, "search")
    write_simple(dist, "404.html", "Không tìm thấy trang", '<h1 class="pg-title">Không tìm thấy trang</h1><p>Trang này không có trong wiki. Hãy thử <a href="{{ROOT}}tim-kiem.html">tìm kiếm</a> hoặc xem <a href="{{ROOT}}tat-ca.html">danh sách tất cả bài viết</a>.</p>', shell, "")
    json.dump(index, open(os.path.join(dist, "assets", "pages.json"), "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    vocab = collections.defaultdict(list)
    for wd, n in wc.most_common():
        f = fold(wd)
        if len(vocab[f]) < 6:
            vocab[f].append(wd)
    vocab = {k: v for k, v in vocab.items() if len(v) > 1 or v[0] != k}
    json.dump(vocab, open(os.path.join(dist, "assets", "vocab.json"), "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    # goi y khi go (o tim kiem tren header): chi tieu de Viet, tieu de EN, duong dan -> nhe hon pages.json nhieu
    sug = [[e["t"], e["u"][2:-5]] + ([e["e"]] if "e" in e else []) for e in index]
    json.dump(sug, open(os.path.join(dist, "assets", "suggest.json"), "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
    # service worker o goc site (pham vi toan site), ma phien ban doi moi lan dung -> cache cu tu xoa
    sw = open(os.path.join(sitedir, "sw.js"), encoding="utf-8").read().replace("{{VER}}", ver)
    open(os.path.join(dist, "sw.js"), "w", encoding="utf-8").write(sw)
    shutil.copy(os.path.join(sitedir, "site.config.json"), os.path.join(dist, "site.config.json"))
    open(os.path.join(dist, ".nojekyll"), "w").write("")
    print("font thieu chu Viet da bo (khai bao):", fontfix)
    print("trang", len(seen), "thieu html", missing, "cap nhat", upd[1], "ver", ver, "-> ", dist)


def updated_at(sitedir):
    """Gio cap nhat wiki (gio Viet Nam): env WIKI_UPDATED > gio commit HEAD > gio dung."""
    iso = os.environ.get("WIKI_UPDATED", "").strip()
    if not iso:
        try:
            iso = subprocess.run(["git", "-C", sitedir, "log", "-1", "--format=%cI"], capture_output=True, text=True, timeout=20).stdout.strip()
        except Exception:
            iso = ""
    try:
        d = datetime.datetime.fromisoformat(iso.replace("Z", "+00:00"))
    except ValueError:
        d = datetime.datetime.now(datetime.timezone.utc)
    if d.tzinfo is None:
        d = d.replace(tzinfo=datetime.timezone.utc)
    vn = d.astimezone(datetime.timezone(datetime.timedelta(hours=7)))
    return vn.isoformat(timespec="minutes"), vn.strftime("%H:%M, %d/%m/%Y")


def fill_common(page, ver, upd):
    return page.replace("{{VER}}", ver).replace("{{UPDATED_ISO}}", upd[0]).replace("{{UPDATED}}", upd[1])


def toc_html(toc):
    """Muc luc kieu wiki: so muc 1, 1.1, 1.2 ... nut an/hien, muc dang doc to sang (site.js)."""
    out, n2, n3, open3 = [], 0, 0, False
    for lv, i, x in toc:
        a = '<a href="#%s"><span class="tn">%%s</span><span class="tt">%s</span></a>' % (html.escape(i, quote=True), html.escape(x))
        if lv == 2 or n2 == 0:
            if open3:
                out.append("</ol>")
                open3 = False
            if n2:
                out.append("</li>")
            n2 += 1
            n3 = 0
            out.append('<li class="l2">' + a % n2)
        else:
            if not open3:
                out.append("<ol>")
                open3 = True
            n3 += 1
            out.append('<li class="l3">' + a % ("%d.%d" % (n2, n3)) + "</li>")
    if open3:
        out.append("</ol>")
    if n2:
        out.append("</li>")
    return ('<nav class="toc" aria-label="Mục lục"><div class="toc-h"><b class="toc-t">Mục lục</b>'
            '<button type="button" class="toc-tg" aria-expanded="true">ẩn</button></div><ol>' + "".join(out) + "</ol></nav>")


def write_simple(dist, name, title, body, shell, kind):
    page = (shell.replace("{{PFATTR}}", "").replace("{{TITLE}}", html.escape(title) or "Wiki Stardew Valley Việt hóa").replace("{{BODY}}", body)
            .replace("{{TOC}}", "").replace("{{ORIG}}", ORIG).replace("{{PAGEKIND}}", kind or "page"))
    page = page.replace("{{ROOT}}", "")
    open(os.path.join(dist, name), "w", encoding="utf-8").write(page)


if __name__ == "__main__":
    main(*sys.argv[1:7])
