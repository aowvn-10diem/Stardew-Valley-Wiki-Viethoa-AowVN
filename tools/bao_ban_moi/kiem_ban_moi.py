#!/usr/bin/env python3
"""Báo khi Stardew Valley bản Nintendo Switch có phiên bản mới.

Chỉ đọc chữ từ ba nguồn công khai, KHÔNG tải tệp game nào:
  blog   stardewvalley.net/feed/: bài của tác giả
  steam  thông báo của tác giả trên Steam (bản PC thường ra trước, là tin báo sớm)
  switch Perfectly Nintendo: bài theo dõi mọi bản cập nhật Switch, tiêu đề đổi khi có bản mới
Không đọc wiki stardewvalleywiki.com: trang đó chặn máy tự động (Cloudflare).

Dùng:
  python3 tools/bao_ban_moi/kiem_ban_moi.py --da-bao da_bao.txt --ra tin_moi.json
da_bao.txt: nội dung các issue đã mở (dấu "<!-- ban-moi:MÃ -->"), để không báo trùng.
Thoát 0 khi đọc được mọi nguồn, 1 khi có nguồn lỗi (vẫn ghi tin tìm được).
"""
import argparse, datetime, email.utils, json, re, sys, urllib.request
import xml.etree.ElementTree as ET

NGUON = {
    "blog": "https://www.stardewvalley.net/feed/",
    "steam": "https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=413150&count=20&maxlength=1&feeds=steam_community_announcements",
    "switch": "https://www.perfectly-nintendo.com/tag/stardew-valley/feed/",
}
# Tiêu đề bài theo dõi lúc dựng luồng (24/12/2026); khác đi là có tin mới
MOC_SWITCH = "Stardew Valley (Switch, Switch 2): all the updates (latest: Ver. ??? / Next: Ver. 1.7)"
TUOI_BAI = 30  # ngày; bài blog/Steam cũ hơn thì bỏ qua
TU_KHOA = re.compile(r"\bswitch\b|\bconsoles?\b|\bpatch\b|\bupdate\b|\b1\.\d+(\.\d+)*\b", re.I)


def bai_rss(chu):
    items = ET.fromstring(chu).findall("./channel/item")
    if not items:
        raise ValueError("feed không có bài nào")
    return [(i.findtext("title", "").strip(), i.findtext("link", "").strip(),
             email.utils.parsedate_to_datetime(i.findtext("pubDate"))) for i in items]


def bai_steam(chu):
    ra = [(i["title"].strip(), i["url"], datetime.datetime.fromtimestamp(i["date"], datetime.timezone.utc))
          for i in json.loads(chu)["appnews"]["newsitems"]]
    if not ra:
        raise ValueError("Steam không trả thông báo nào")
    return ra


def tin_cua(ten, chu, nay):
    """[(mã chống trùng, tiêu đề, link, câu mô tả)]"""
    if ten == "switch":
        bai = [b for b in bai_rss(chu) if "all the updates" in b[0].lower()]
        if not bai:
            raise ValueError("không thấy bài theo dõi bản cập nhật Switch, trang có thể đã đổi")
        td, link, _ = bai[0]
        return [] if td == MOC_SWITCH else [(td, td, link, "Bài theo dõi bản cập nhật Switch vừa đổi")]
    bai = bai_rss(chu) if ten == "blog" else bai_steam(chu)
    return [(link, td, link, f"Bài của tác giả ngày {ngay:%d/%m/%Y}") for td, link, ngay in bai
            if (nay - ngay).days <= TUOI_BAI and TU_KHOA.search(td)]


def tim_tin(chu, da_bao, nay):
    """chu: {tên nguồn: nội dung}. Trả (danh sách tin, danh sách lỗi)."""
    tin, loi = [], []
    for ten, c in chu.items():
        try:
            for ma, td, link, mo_ta in tin_cua(ten, c, nay):
                dau = f"<!-- ban-moi:{ma} -->"
                if dau in da_bao:
                    continue
                tin.append({"tieu_de": f"[Bản mới?] {td}", "noi_dung":
                    f"{mo_ta}: {link}\n\n"
                    "Xem số phiên bản Switch ở https://stardewvalleywiki.com/Console_Version_History#Switch "
                    "rồi làm (không liên quan bản Switch thì đóng issue):\n"
                    "- [ ] Cập nhật game trên máy Switch, trích romfs từ bản của mình\n"
                    "- [ ] So text theo mục 3 của `docs/QUY_TRINH_DONG_BO.md` (`--nen-tang switch`)\n"
                    "- [ ] Dịch chuỗi mới, dựng lại bản Việt hóa Switch\n\n" + dau})
        except (ValueError, KeyError, TypeError, ET.ParseError) as e:
            loi.append(f"{ten}: {e}")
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
    da_bao = ""
    if a.da_bao:
        with open(a.da_bao, encoding="utf-8") as f:
            da_bao = f.read()
    chu, loi = {}, []
    for ten, url in NGUON.items():
        try:
            chu[ten] = tai(url)
        except (OSError, ValueError) as e:
            loi.append(f"{ten}: không đọc được ({e})")
    tin, loi2 = tim_tin(chu, da_bao, datetime.datetime.now(datetime.timezone.utc))
    loi += loi2
    with open(a.ra, "w", encoding="utf-8") as f:
        json.dump(tin, f, ensure_ascii=False, indent=1)
    print("Đọc được:", ", ".join(chu), "| tin mới:", len(tin))
    for t in tin:
        print(" -", t["tieu_de"])
    for l in loi:
        print("::error::" + l)
    return 1 if loi else 0


if __name__ == "__main__":
    sys.exit(main())
