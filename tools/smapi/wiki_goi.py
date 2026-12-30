#!/usr/bin/env python3
"""Làm gói wiki đọc trong game (wiki.zip của menu MOD) từ site wiki đã dựng.

  python3 -I tools/smapi/wiki_goi.py <thư mục dist hoặc site.tar.gz> [tệp ra]
  python3 -I tools/smapi/wiki_goi.py --tai [tệp ra]          # lấy bản dựng mới nhất của nhánh chính trên GitHub Actions (cần gh)

Tệp ra mặc định: /mnt/project-files/nguon-chung/wiki-game/wiki.zip, va_smapi.py và tich_hop.py tự lấy ở đó. Cần lxml.

Trong gói (UTF-8, mỗi dòng một mục):
  muc-luc.tsv   khóa trang, tên Việt, tên Anh, câu tóm tắt. Thứ tự dòng = số của trang
  tim.txt       chữ của từng trang đã bỏ dấu, dòng thứ i là trang thứ i, để tìm trong nội dung
  bai/<số>.txt  nội dung. Ký tự đầu dòng là loại:
     1 2 3  tiêu đề mục     p đoạn văn     -  gạch đầu dòng (thêm - là lùi vào)     q lời trích
     k      nhãn TAB giá trị (hộp thông tin)     s  tên phần trong hộp thông tin
     a      hàng hình lớn: tên hình TAB chữ bên cạnh, lặp lại
     t      bắt đầu bảng     h  hàng đầu bảng     r  hàng bảng (các ô cách nhau bằng TAB)
  Trong chữ: \\x01khóa#mục\\x02chữ\\x03 là liên kết, \\x04Tên ảnh\\x05 là hình, \\x06 là xuống dòng trong ô,
  \\x0b là mốc cột: các dòng trong cùng ô canh thẳng ở mốc này. Hình "_" chỉ chừa chỗ; "Crop X" là cây X lúc chín, "Farm 0".."Farm 7" là hình loại nông trại.
Bản quyền chữ: CC BY-NC-SA 3.0, Stardew Valley Wiki và AowVN.
"""
import html, json, os, re, subprocess, sys, tarfile, tempfile, unicodedata, zipfile
import lxml.html as LH

REPO = "aowvn-10diem/Stardew-Valley-Vi-t-H-a-by-AowVN"
RA = "/mnt/project-files/nguon-chung/wiki-game/wiki.zip"
BO_THE = {"style", "script", "button", "nav", "footer"}
BO_LOP = re.compile(r"\b(navbox|noprint|mw-references-wrap|reference|mw-cite-backlink|gallery|mapcontainer|pg-en)\b")
KHOI = {"p", "div", "ul", "ol", "dl", "table", "h2", "h3", "h4", "h5", "h6", "blockquote", "figure", "article", "center", "section"}
LICH_SU = {"History", "Lịch_sử", "References", "Tham_khảo", "Gallery", "Thư_viện_ảnh"}


def gon(s):
    s = re.sub(r"[ \t\r\n\xa0\u200b]+", " ", s)
    s = re.sub(r" ?\x06[ \x06]*", "\x06", s)
    return s.strip(" \x06")


def khong_dau(s):
    """Bỏ dấu, giữ nguyên số ký tự; ký tự ngoài ASCII thành dấu cách."""
    ra = []
    for c in unicodedata.normalize("NFC", s).lower():
        c = "d" if c == "đ" else unicodedata.normalize("NFD", c)[0]
        ra.append(c if " " <= c <= "~" else " ")
    return "".join(ra)


def tran(s):
    """Chữ người đọc thấy, bỏ mã liên kết và hình."""
    s = re.sub(r"\x04[^\x05]*\x05", "", s)
    s = re.sub(r"\x01[^\x02]*\x02|\x03", "", s)
    return re.sub(r"\s+", " ", s.replace("\x06", " ").replace("\t", " ")).strip()


def bo(e):
    return not isinstance(e.tag, str) or e.tag in BO_THE or BO_LOP.search((e.get("class") or "") + " " + (e.get("id") or "")) or "display:none" in (e.get("style") or "").replace(" ", "")


# Hình giao diện mà Wiki/HinhWiki.cs vẽ được (bảng GiaoDien ở đó dùng đúng các tên này)
GIAO_DIEN = {
    "Energy", "Max Energy", "Health", "Gold", "Time Icon", "HeartIconLarge", "Silver Quality", "Gold Quality", "Iridium Quality", "Spring", "Summer", "Fall", "Winter",
    "Farming Skill Icon", "Mining Skill Icon", "Fishing Skill Icon", "Foraging Skill Icon", "Combat Skill Icon",
}
# Hình chỉ có trên wiki nhưng câu văn cần: ghi bằng chữ
CHU_THAY = {
    "Left-Click": "chuột trái", "Right-Click": "chuột phải", "360 X": "X", "360 A": "A", "360 B": "B", "360 Y": "Y", "Switch Y": "Y", "Switch A": "A", "Switch B": "B", "Switch X": "X",
    "PS4 Square": "Vuông", "PS4 Cross": "Chéo", "PS4 Circle": "Tròn", "PS4 Triangle": "Tam giác", "All Seasons Icon": "Mọi mùa", "Rain": "Mưa", "Sunny": "Nắng", "QiCoin": "xu Kỳ",
    "ConcessionLove": "Yêu thích", "ConcessionLike": "Thích", "ConcessionDislike": "Không thích",
}
MAU = re.compile(r"^(?:(?:Dark|Light) )?(?:Red|Blue|Green|Yellow|Orange|Brown|Purple|Pink|White|Gray|Black|Sturgeon) (Wine|Juice|Jelly|Pickles|Roe|Aged Roe|Dried Fruit|Smoked Fish)$")
TEN_TRANG = set()       # tên Anh của mọi trang, lam() điền trước khi đọc


def hinh(e):
    ten = (e.get("title") or "").strip()
    m = re.search(r" Stage (\d+)\w?$", ten)      # giai đoạn cây lớn: game không có hình rời, ghi bằng chữ
    if m: return "GĐ%s" % m[1]
    if ten in CHU_THAY: return CHU_THAY[ten]
    m = MAU.match(ten)
    ten = re.sub(r"^((?:Silver|Gold|Iridium) Quality) Icon$", r"\1", m[1] if m else re.sub(r"^Warp Totem (?=\w)", "Warp Totem: ", ten))
    return "\x04%s\x05" % ten if ten in GIAO_DIEN or ten in TEN_TRANG or ten.endswith(" Icon") and ten[:-5] in TEN_TRANG else ""


def chu(e, duoi=False):
    """Chữ của một phần tử, giữ liên kết và hình. Khối con thì xuống dòng."""
    if bo(e):
        return ""
    if e.tag == "img":
        return hinh(e)
    if e.tag == "br":
        return "\x06"
    s = (e.text or "") + "".join(chu(c) + (c.tail or "") for c in e)
    if e.tag == "a":
        m = re.match(r"(?:\.\./)?w/(.+?)\.html(?:#(.*))?$", e.get("href") or "")
        if m and tran(s):
            dau = "".join(re.findall(r"\x04[^\x05]*\x05", s))
            return "%s\x01%s%s\x02%s\x03" % (dau, m[1], "#" + m[2] if m[2] else "", tran(s))
        return s
    if {"parent", "backimage", "foreimage", "backimagetransparent"} & set((e.get("class") or "").split()):      # hình chồng hình: món và sao chất lượng
        return s
    if e.tag in ("th", "td"):       # bảng nhỏ nằm trong ô: mỗi hàng một dòng
        return gon(s) + " "
    if e.tag in KHOI or e.tag in ("li", "tr", "dd", "dt"):
        return "\x06" + s + "\x06"
    if "nametemplate" in (e.get("class") or "").split():       # mỗi món một dòng trên wiki
        return "\x06" + s + "\x06"
    return s


def cac_hang(tb):
    return [r for p in tb for r in (p if p.tag in ("tbody", "thead", "tfoot") else [p]) if r.tag == "tr"]


def luoi(tb):
    """Trải rowspan, colspan thành lưới đều. Trả về [(là hàng đầu, [ô])]."""
    ra, treo = [], {}
    for tr in cac_hang(tb):
        o, cot, dau = [], 0, True
        cac = [c for c in tr if c.tag in ("td", "th")]
        if not cac:
            continue
        for c in cac:
            while cot in treo:
                o.append(treo[cot][1]); treo[cot][0] -= 1
                if not treo[cot][0]: del treo[cot]
                cot += 1
            s = gon(chu(c))
            so = lambda k: max(1, min(60, int(re.sub(r"\D", "", c.get(k) or "") or 1)))
            for i in range(so("colspan")):
                o.append(s if i == 0 else "")
                if so("rowspan") > 1: treo[cot] = [so("rowspan") - 1, s if i == 0 else ""]
                cot += 1
            dau &= c.tag == "th"
        while cot in treo:
            o.append(treo[cot][1]); treo[cot][0] -= 1
            if not treo[cot][0]: del treo[cot]
            cot += 1
        ra.append((dau, o))
    return ra


CAP = re.compile("\x05\x04(?:Silver|Gold|Iridium) Quality\x05")


def canh(o):
    """Ô ghi giá hay năng lượng theo 4 cấp chất lượng: chừa chỗ ngôi sao ở mức thường, đặt mốc cột trước hình thứ hai để các mức thẳng hàng."""
    d = o.split("\x06")
    if sum(bool(CAP.search(x)) for x in d) < 2: return o
    return "\x06".join(re.sub(r" (?=\x04)", "\x0b", re.sub(r"\x05(?= ?\d)", lambda m: "\x05\x04_\x05" if x[x.rfind("\x04", 0, m.start()) - 1:][:1] != "\x05" else "\x05", x)) for x in d)


def cay(hang, ra):
    """Bảng của trang Cây trồng: mỗi cây hai hàng (hình từng giai đoạn, số ngày) và 8 đến 12 cột. Đổi thành hàng hình lớn và các dòng nhãn, giá trị."""
    ten = [tran(x) for x in hang[0][1]]
    than = [o for d, o in hang if not d]
    if ten[0] != "Hạt giống" or "Giai đoạn 1" not in ten or len(than) % 2: return False
    n = len(ten)
    i_gd = [i for i in range(n) if ten[i].startswith("Giai đoạn")]
    i_thu, i_gia = ten.index("Thu hoạch"), ten.index("Giá bán")
    if not all(re.fullmatch(r"GĐ\d+", o[i_gd[0]]) for o in than[::2]): return False
    for a, b in zip(than[::2], than[1::2]):
        b = [re.sub(r"(ngày|g/d) (\d)(?=$|[\x06,])", r"\1 (\2)", x) for x in b]       # số ghi chú
        hat = re.search("\x04([^\x05]+)\x05", a[0])
        nong = re.search("\x04([^\x05]+)\x05", a[i_gia])
        if hat and nong: ra.append("a%s\tHạt giống\tCrop %s\tKhi chín" % (hat[1], nong[1]))
        ra.append("kHạt giống\t" + re.sub("\x05\x06(?=\x01)", "\x05 ", a[0]))
        ngay = [b[i] for i in i_gd]
        tong = re.sub("^Tổng: ", "", b[i_thu])
        if all(re.fullmatch(r"\d+ ngày", x) for x in ngay) and re.fullmatch(r"\d+ ngày", tong):
            ra.append("kThời gian lớn\t%s = %s" % (" + ".join(x.split()[0] for x in ngay), tong))
        else:       # lúa: hai số ngày tùy chỗ trồng, có ghi chú
            ra.append("kThời gian lớn\t" + "\x06".join("%s: %s" % (ten[i], b[i].replace("\x06", ", ")) for i in i_gd) + "\x06Tổng: " + tong.replace("\x06Tổng: ", ", "))
        lai = [b[i] for i in range(i_thu + 1, i_gia) if tran(b[i])]
        if lai: ra.append("kMọc lại sau\t" + re.sub("^Mọc lại: ", "", lai[0]))
        ra.append("kGiá bán\t" + a[i_gia])
        if tran(b[i_gia]): ra.append("kVàng mỗi ngày\t" + re.sub(r"(?<=\d)g/d\b", "g", b[i_gia]))
        for i in range(i_gia + 1, n):
            if tran(a[i]): ra.append("k%s\t%s" % (ten[i], a[i]))
    return True


def trai(hang, ra):
    """Bảng các loại nông trại (trang Nông Trại, Bản đồ nông trại): mỗi loại một mục riêng có hình, mỗi ý một gạch đầu dòng."""
    ten = [tran(x) for x in hang[0][1]]
    if ten[0] != "Tên" or "Mô tả" not in ten or "Kỹ năng liên quan" not in ten or not tran(hang[1][1][0]).startswith("Nông Trại"): return False
    if len(hang) != 9: sys.exit("LỖI: bảng nông trại có %d loại, cần 8. Xem lại hàm trai() và bảng Farm trong HinhWiki.cs." % (len(hang) - 1))
    for so, (_, o) in enumerate(hang[1:]):      # thứ tự hàng trùng số loại nông trại của game
        ra.append(Tieu("2" + tran(o[0])))
        ra.append("aFarm %d\t" % so)
        ra.extend("- " + x for x in o[ten.index("Mô tả")].split("\x06") if tran(x))
        ra.append("kKỹ năng liên quan\t" + o[ten.index("Kỹ năng liên quan")])
    return True


def cong_thuc(doc):
    """Các dòng "Dùng trong" của bảng cây: món nào có trang ghi nguyên liệu thì viết luôn công thức."""
    nl = {}
    for k, (_, _, _, dong) in doc.items():
        for d in dong:
            if d.startswith("kNguyên liệu\t") and "(" in d:
                nl.setdefault(k, " + ".join(re.sub("\x01[^\x02]*\x02|\x03", "", x) for x in d.split("\t", 1)[1].split("\x06")))
    for _, _, _, dong in doc.values():
        for i, d in enumerate(dong):
            if d.startswith("kDùng trong\t"):
                dong[i] = "kDùng trong\t" + "\x06".join(x + (" = " + nl[m[1]] if (m := re.fullmatch("(?:\x04[^\x05]*\x05 ?)?\x01([^\x02#]*)\x02[^\x03]*\x03", x)) and m[1] in nl else "") for x in d.split("\t", 1)[1].split("\x06"))


def bang(tb, ra):
    if tb.get("id") == "infoboxtable":
        return hop(tb, ra)
    lop = " ".join(c.get("class") or "" for c in tb.iter("td"))
    if "quotetext" in lop or "squotetext" in lop:
        for c in tb.iter("td"):
            if re.search(r"quotetext|quotesource", c.get("class") or "") and gon(chu(c)):
                ra.append("q" + gon(chu(c)).replace("\x06", " "))
        return
    hang = [(d, o) for d, o in luoi(tb) if any(tran(x) or "\x04" in x for x in o)]
    if len(hang) > 1 and hang[0][0] and (cay(hang, ra) or trai(hang, ra)): return
    # hàng chỉ có hình từng giai đoạn của cây: không có hình thì vô nghĩa
    hang = [(d, o) for d, o in hang if not all(re.fullmatch(r"(GĐ\d+)?", tran(x)) for x in o)]
    if not hang:
        return
    n = max(len(o) for _, o in hang)
    if n == 1 or len(hang) == 1 and not hang[0][0] and any(c.tag in KHOI for td in tb.iter("td") for c in td):     # bảng chỉ để dàn trang
        for c in tb.iter("td", "th"):
            if next(x for x in c.iterancestors("table")) is tb: khoi(c, ra)
        return
    # cột trống hết thì bỏ
    giu = [i for i in range(n) if any(i < len(o) and o[i] for _, o in hang)]
    ra.append("t")
    for d, o in hang:
        ra.append(("h" if d else "r") + "\t".join((o[i] if i < len(o) else "") for i in giu))


def hop(tb, ra):
    for tr in cac_hang(tb):
        o = [c for c in tr if c.tag in ("td", "th")]
        con = tr.xpath(".//table[.//td[@id='infoboxsection']]")
        if con:
            for t in con:
                if not any(a in con for a in t.iterancestors("table")): hop(t, ra)
            continue
        if not o or o[0].get("id") == "infoboxheader":
            continue
        s = [gon(chu(c)) for c in o]
        if len(o) == 1:
            if o[0].get("id") == "infoboxsection": ra.append("s" + s[0])
            elif tran(s[0]): ra.append("p" + s[0].replace("\x06", " "))
        elif all(c.get("id") == "infoboxsection" for c in o):
            ra.append("k\t" + "\x06".join(s))
        elif o[0].get("id") == "infoboxsection":
            if any(s[1:]): ra.append("k%s\t%s" % (s[0].replace("\x06", " "), "\x06".join(x for x in s[1:] if x)))
        elif any(s):
            ra.append("k\t" + "\x06".join(x for x in s if x))


def khoi(e, ra, sau=1):
    """Đi qua các khối của trang theo thứ tự đọc."""
    dong = [e.text or ""]

    def xa():
        s = gon("".join(dong))
        dong.clear()
        if tran(s): ra.extend("p" + x for x in s.split("\x06") if tran(x))
    for c in e:
        if isinstance(c.tag, str) and not bo(c):
            m = re.fullmatch(r"h([2-6])", c.tag)
            if m:
                xa()
                ra.append("%d%s" % (min(3, int(m[1]) - 1), gon(chu(c)).replace("\x06", " ")))
                ra[-1] = Tieu(ra[-1]); ra[-1].neo = [c.get("id")] + [x.get("id") for x in c.iter("span")]
            elif c.tag == "table":
                xa(); bang(c, ra)
            elif c.tag in ("ul", "ol"):
                xa(); ds(c, ra, 1)
            elif c.tag == "dl" or c.tag in KHOI and any(x.tag in KHOI for x in c.iter() if x is not c):
                xa(); khoi(c, ra)
            elif c.tag in KHOI or c.tag in ("dd", "dt"):
                xa()
                s = gon(chu(c))
                if tran(s): ra.extend("p" + x for x in s.split("\x06") if tran(x))
            else:
                dong.append(chu(c))
        dong.append(c.tail or "")
    xa()


class Tieu(str):
    neo = ()


def ds(ul, ra, sau):
    for li in ul:
        if li.tag != "li" or bo(li): continue
        con = [c for c in li if c.tag in ("ul", "ol")]
        s = li.text or ""
        for c in li:
            s += ("" if c in con else chu(c)) + (c.tail or "")
        if tran(s): ra.append("-" * sau + " " + gon(s).replace("\x06", " "))
        for c in con: ds(c, ra, min(3, sau + 1))


def trang(chu_html):
    goc = LH.fromstring(chu_html)
    bai = goc.xpath("//article")[0]
    h1 = bai.find("h1")
    en = h1.find("small")
    ten = gon(h1.text or "")
    than = bai.xpath(".//div[contains(@class,'mw-parser-output')]")
    ra = []
    khoi(than[0], ra)
    # bỏ các mục không cần khi đang chơi: Lịch sử (chữ Anh), tham khảo, ảnh
    loc, bo_muc = [], False
    for d in ra:
        if isinstance(d, Tieu) and d[0] == "1": bo_muc = any(x in LICH_SU for x in d.neo)
        if not bo_muc: loc.append(d)
    # tiêu đề không còn gì bên dưới thì bỏ
    sach = []
    for d in reversed(loc):
        if isinstance(d, Tieu) and (not sach or isinstance(sach[-1], Tieu) and sach[-1][0] <= d[0]): continue
        sach.append(d)
    sach.reverse()
    # hộp giá bán: hàng trên là tên từng cột (Cơ bản, Nhà Canh Tác), hàng dưới là giá của các cột nối nhau. Ghép tên với đúng phần giá của nó
    for i in range(len(sach) - 1):
        a, b = sach[i], sach[i + 1]
        if a.startswith("k\t") and b.startswith("k\t") and not re.search(r"\d+g", a):
            n, g = a[2:].replace("\x06(", " (").split("\x06"), b[2:].split("\x06")
            if len(n) > 1 and len(g) % len(n) == 0 and all(re.search(r"\d+g", x) for x in g):
                c = len(g) // len(n)
                sach[i:i + 2] = ["k%s\t%s" % (x, "\x06".join(g[j * c:j * c + c])) for j, x in enumerate(n)]
    # trang của một cây trồng: hình hạt giống và cây lúc chín ở đầu trang
    ten_en = gon(en.text or "") if en is not None else ten
    hat = next((m[1] for d in sach if (m := re.match("kHạt giống\t\x04([^\x05]+)\x05", d))), None)
    if hat and any(d[0] == "h" and "Giai đoạn 1" in d for d in sach):
        sach.insert(next((i for i, d in enumerate(sach) if d[0] == "s"), 0), "a%s\tHạt giống\tCrop %s\tKhi chín" % (hat, ten_en))
    muc = [d for d in sach if d[0] == "p" and len(tran(d[1:])) > 20 and not re.match(r"(Để xem|Về .{0,90}, xem |Xem thêm|Bài viết này|Trang này|For )", tran(d[1:]))]
    tom = tran(muc[0][1:]) if muc else ""
    sach = [d if isinstance(d, Tieu) or d[0] not in "kr" else d[0] + "\t".join(map(canh, d[1:].split("\t"))) for d in sach]
    dong = []
    for d in sach:      # neo của mục, để liên kết mở đúng chỗ
        dong.append(d + "".join("\x07" + x for x in dict.fromkeys(filter(None, d.neo))) if isinstance(d, Tieu) else d)
    return ten, ten_en, tom if len(tom) <= 200 else tom[:200].rsplit(" ", 1)[0].rstrip(",.;:") + "...", [unicodedata.normalize("NFC", d.replace("\n", " ")) for d in dong]


def lam(dist, ra):
    w = os.path.join(dist, "w")
    muc, tim, bai, doc = [], [], [], {}
    for f in sorted(os.listdir(w)):
        with open(os.path.join(w, f), encoding="utf-8") as h: doc[f] = h.read()
        m = re.search(r'<h1 class="pg-title"[^>]*>(.*?)(?: <small[^>]*>(.*?)</small>)?</h1>', doc[f])
        if m: TEN_TRANG.add(html.unescape(m[2] or m[1]).strip())
    trg = {f[:-5]: trang(h) for f, h in doc.items()}
    cong_thuc(trg)
    for f, (ten, en, tom, dong) in trg.items():
        if not dong: continue
        muc.append("\t".join((f, ten, en, tom)))
        tim.append(khong_dau(" | ".join(tran(re.sub(r"(^|\t)[^\t]*\t", r"\1", d[1:]) if d[0] == "a" else d[1:].split("\x07")[0]) for d in dong if not d.startswith("aFarm"))))
        bai.append("\n".join(dong))
    khoa = {m.split("\t")[0] for m in muc}
    if len(muc) < 1500: sys.exit("LỖI: chỉ đọc được %d trang, site có đổi cấu trúc?" % len(muc))
    gay = {x for b in bai for x in re.findall(r"\x01([^\x02#]*)", b) if x not in khoa}
    m = re.search(r'<time datetime="([^"]+)"', open(os.path.join(dist, "index.html"), encoding="utf-8").read())
    os.makedirs(os.path.dirname(os.path.abspath(ra)), exist_ok=True)
    with zipfile.ZipFile(ra + ".tam", "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        def ghi(t, s): z.writestr(zipfile.ZipInfo(t, (2026, 1, 1, 0, 0, 0)), s, zipfile.ZIP_DEFLATED)
        ghi("ban.txt", m[1] if m else "")
        ghi("muc-luc.tsv", "\n".join(muc))
        ghi("tim.txt", "\n".join(tim))
        for i, b in enumerate(bai): ghi("bai/%d.txt" % i, b)
    os.replace(ra + ".tam", ra)
    print("%s: %d trang, %.1f MB, wiki cập nhật %s, %d liên kết ra ngoài gói" % (ra, len(muc), os.path.getsize(ra) / 1e6, m[1] if m else "?", len(gay)))


def main():
    a = sys.argv[1:]
    if not a or a[0] in ("-h", "--help"): sys.exit(__doc__)
    ra = a[1] if len(a) > 1 else RA
    with tempfile.TemporaryDirectory() as t:
        nguon = a[0]
        if nguon == "--tai":
            ds = json.loads(subprocess.check_output(["gh", "api", "repos/%s/actions/artifacts?name=site&per_page=30" % REPO]))["artifacts"]
            moi = next((x for x in ds if not x["expired"] and x["workflow_run"]["head_branch"] == "claude/project-thread-xi5cml"), None)
            if not moi: sys.exit("LỖI: không còn bản dựng nào của nhánh chính (Actions giữ 7 ngày). Chạy lại workflow site.yml rồi thử lại.")
            with open(t + "/a.zip", "wb") as f: subprocess.check_call(["gh", "api", "repos/%s/actions/artifacts/%d/zip" % (REPO, moi["id"])], stdout=f)
            with zipfile.ZipFile(t + "/a.zip") as z: nguon = z.extract("site.tar.gz", t)
        if os.path.isfile(nguon):
            with tarfile.open(nguon) as z: z.extractall(t + "/s", filter="data")
            nguon = t + "/s/dist"
        lam(nguon, ra)


if __name__ == "__main__":
    main()
