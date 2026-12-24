#!/usr/bin/env python3
"""Báo khi Stardew Valley bản Nintendo Switch có phiên bản mới.

Chỉ đọc hai nguồn chữ công khai, KHÔNG tải tệp game nào:
  1. stardewvalleywiki.com, trang Console Version History, mục Switch (wiki chính thức của game)
  2. stardewvalley.net/feed/ (blog của tác giả): bài có nhắc bản cập nhật/console

Dùng:
  python3 tools/bao_ban_moi/kiem_ban_moi.py --da-bao da_bao.txt --ra tin_moi.json
da_bao.txt: nội dung các issue đã mở (dấu "<!-- ban-moi:MÃ -->"), để không báo trùng.
Thoát 0 khi đọc được cả hai nguồn, 1 khi có nguồn lỗi (vẫn ghi tin tìm được).
"""
import argparse, datetime, email.utils, json, re, sys, urllib.request
import xml.etree.ElementTree as ET

WIKI_API = "https://stardewvalleywiki.com/mediawiki/api.php?action=parse&page=Console_Version_History&prop=wikitext&format=json"
WIKI_TRANG = "https://stardewvalleywiki.com/Console_Version_History#Switch"
FEED = "https://www.stardewvalley.net/feed/"
MOC = "1.6.15.13"        # bản Switch mới nhất lúc dựng luồng (24/12/2026); chỉ báo bản cao hơn
TUOI_BAI = 30            # ngày; bài blog cũ hơn thì bỏ qua
TU_KHOA = re.compile(r"\bswitch\b|\bconsoles?\b|\bpatch\b|\bupdate\b|\b1\.\d+(\.\d+)*\b", re.I)


def so(ver):
    """'1.6.15.13' -> (1, 6, 15, 13), để 1.6.9 < 1.6.15."""
    return tuple(int(x) for x in ver.split("."))


def ban_switch(wikitext):
    """Các phiên bản trong mục Switch, mới nhất trước. Lỗi nếu trang đổi cấu trúc."""
    trong, ra = False, []
    for dong in wikitext.splitlines():
        m = re.match(r"^==([^=].*?)==\s*$", dong)
        if m:
            chu = re.sub(r"\[\[File:.*?\]\]", "", m.group(1))
            trong = "switch" in chu.lower()
            continue
        m = re.match(r"^===\s*(\d+(?:\.\d+)+)\b.*===\s*$", dong)
        if trong and m:
            ra.append(m.group(1))
    if not ra:
        raise ValueError("không thấy phiên bản nào ở mục Switch, trang wiki có thể đã đổi cấu trúc")
    return sorted(set(ra), key=so, reverse=True)


def bai_moi(xml, nay):
    """Bài blog gần đây có tiêu đề nhắc cập nhật/console: [(tiêu đề, link, ngày)]."""
    ra = []
    items = ET.fromstring(xml).findall("./channel/item")
    if not items:
        raise ValueError("feed không có bài nào")
    for it in items:
        td, link = it.findtext("title", "").strip(), it.findtext("link", "").strip()
        ngay = email.utils.parsedate_to_datetime(it.findtext("pubDate"))
        if (nay - ngay).days <= TUOI_BAI and TU_KHOA.search(td):
            ra.append((td, link, ngay.strftime("%d/%m/%Y")))
    return ra


def tim_tin(wikitext, xml, da_bao, nay):
    """Trả (danh sách tin, danh sách lỗi). Nguồn nào None thì bỏ qua."""
    tin, loi = [], []
    if wikitext is not None:
        try:
            v = ban_switch(wikitext)[0]
            ma = "switch-" + v
            if so(v) > so(MOC) and f"<!-- ban-moi:{ma} -->" not in da_bao:
                tin.append({"tieu_de": f"[Bản mới] Stardew Valley Switch {v}", "noi_dung":
                    f"Wiki chính thức ghi bản Switch mới nhất là **{v}**: {WIKI_TRANG}\n\n"
                    "Việc cần làm:\n"
                    "- [ ] Cập nhật game trên máy Switch, trích romfs từ bản của mình\n"
                    f"- [ ] So text theo mục 3 của `docs/QUY_TRINH_DONG_BO.md` (`--nen-tang switch --phien-ban {v}`)\n"
                    "- [ ] Dịch chuỗi mới, dựng lại bản Việt hóa Switch\n\n"
                    f"<!-- ban-moi:{ma} -->"})
        except ValueError as e:
            loi.append(f"wiki: {e}")
    if xml is not None:
        try:
            for td, link, ngay in bai_moi(xml, nay):
                if f"<!-- ban-moi:{link} -->" not in da_bao:
                    tin.append({"tieu_de": f"[Tin tác giả] {td}", "noi_dung":
                        f"Bài ngày {ngay} trên stardewvalley.net: {link}\n\n"
                        "Xem có nói tới bản Switch không. Không liên quan thì đóng issue.\n\n"
                        f"<!-- ban-moi:{link} -->"})
        except (ValueError, TypeError, ET.ParseError) as e:
            loi.append(f"blog: {e}")
    return tin, loi


def tai(url):
    r = urllib.request.Request(url, headers={"User-Agent": "sdv-version-watch/1.0"})
    with urllib.request.urlopen(r, timeout=30) as f:
        return f.read().decode("utf-8")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--da-bao")
    ap.add_argument("--ra", required=True)
    a = ap.parse_args()
    da_bao = open(a.da_bao, encoding="utf-8").read() if a.da_bao else ""
    wikitext = xml = None
    loi = []
    try:
        wikitext = json.loads(tai(WIKI_API))["parse"]["wikitext"]["*"]
    except (OSError, ValueError, KeyError) as e:
        loi.append(f"wiki: không đọc được ({e})")
    try:
        xml = tai(FEED)
    except (OSError, ValueError) as e:
        loi.append(f"blog: không đọc được ({e})")
    tin, loi2 = tim_tin(wikitext, xml, da_bao, datetime.datetime.now(datetime.timezone.utc))
    loi += loi2
    with open(a.ra, "w", encoding="utf-8") as f:
        json.dump(tin, f, ensure_ascii=False, indent=1)
    if wikitext and not any(l.startswith("wiki") for l in loi):
        print("Bản Switch mới nhất trên wiki:", ban_switch(wikitext)[0], "| mốc:", MOC)
    print("Tin mới:", len(tin))
    for t in tin:
        print(" -", t["tieu_de"])
    for l in loi:
        print("::error::" + l)
    return 1 if loi else 0


if __name__ == "__main__":
    sys.exit(main())
