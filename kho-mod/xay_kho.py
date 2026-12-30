#!/usr/bin/env python3
"""Dựng kho dữ liệu mod Stardew Valley (JSON tĩnh + trang tra cứu). Không gọi AI, không cần khóa API.

Dùng:
  python3 -I kho-mod/xay_kho.py --du-lieu <StardewModDataset> --tuong-thich <SmapiCompatibilityList> --ra <thư mục ra>
                                [--mods mods] [--bao-cao <tệp .md>]

Nguồn:
  StardewModDataset       trang mod Nexus/CurseForge/ModDrop (MIT hoặc CC BY-SA 4.0)
  SmapiCompatibilityList  tình trạng mod trên game mới nhất (chỉ lấy trạng thái và bản làm hỏng, không chép lời văn)
  kho-mod/tieng-viet.json tên, mô tả tiếng Việt và ghi chú do AowVN viết
  kho-mod/ghep-tay.json   ghép tay bản dịch tiếng Việt <-> mod gốc khi máy ghép sai hoặc không ra
Định dạng JSON đầu ra: xem kho-mod/README.md. Không đổi tên/ý nghĩa trường đã có trong v1.
"""
import argparse, collections, datetime, difflib, hashlib, html, json, os, re, shutil, sys

HERE = os.path.dirname(os.path.abspath(__file__))
PHIEN_BAN_API = 1
NEXUS_SMAPI_PC, NEXUS_SMAPI_ANDROID = 2400, 44436
SMAPI_ANDROID_AOWVN = "4.5.2.5"      # SMAPI gắn sẵn trong APK Việt hóa, tự dựng từ mã nguồn (tools/smapi). Đổi khi APK đổi bản
NGAY_GAME_16 = "2024-03-19"          # Stardew Valley 1.6 trên PC
NGAY_GAME_16_ANDROID = "2024-11-04"  # Stardew Valley 1.6 trên Android
CO_SAN = {"smapi", "smapi.consolecommands", "smapi.savebackup", "aowvn.menumod"}   # đi kèm SMAPI, không phải tải
TOI_THIEU_TRANG = 20000              # nguồn hỏng/tải thiếu thì dừng, không đẩy kho rỗng lên

DANH_MUC = {  # mã danh mục Nexus của Stardew Valley, đối chiếu bằng tên mod trong từng mã
    2: "Linh tinh", 3: "Lối chơi", 4: "Người chơi", 5: "Nhân vật", 6: "Chân dung", 7: "Vật nuôi", 8: "Thú cưng, ngựa",
    9: "Công cụ làm mod", 10: "Giao diện", 11: "Gian lận", 12: "Âm thanh", 13: "Quần áo", 14: "Cây trồng", 15: "Vật phẩm",
    16: "Địa điểm", 17: "Công trình", 18: "Sự kiện", 19: "Nội thất nhà", 20: "Lời thoại", 21: "Bản đồ", 22: "Chế tạo",
    23: "Đồ đạc", 24: "Nhân vật mới", 25: "Hình ảnh", 26: "Câu cá", 27: "Mở rộng lớn"}

VIET = re.compile(r"vietnam|việt|viet ?hoa|\(VH\)|\bvietsub\b", re.I)
NHAC_VIET = re.compile(r"\bvietnamese\b|tiếng việt|việt h[oó]a", re.I)
NGON_NGU_KHAC = re.compile(
    r"\b(chinese|china|cn|zh|schinese|tchinese|korean|kr|japanese|jp|jpn|russian|rus?|ukrainian|spanish|espa[nñ]ol|spa|esp|"
    r"portugu[eê]se?|portugu[eê]s|pt[-_ ]?br|brazilian|brasil(eiro)?|french|fran[cç]ais|fr|vf|german|deutsch|de|italian|italiano|ita|"
    r"turkish|t[uü]rk[cç]e|tr|polish|polski|pl|thai|th|(bahasa )?indonesian?|bahasa|hungarian|magyar|czech|arabic|dutch|swedish|finnish|"
    r"romanian|belarusian|greek|catalan|malay|filipino|tagalog|persian|hebrew|bulgarian|latam|chs|cht|ukr|rus|eng ?(\+|&|/) ?\w+)\b|-\s*ja$|[\u4e00-\u9fff]|[\uac00-\ud7a3]|[\u0400-\u04ff]", re.I)
CUOI_LA_NGON_NGU = re.compile(r"[-–—(\[|:]\s*(?:%s)\W*$" % NGON_NGU_KHAC.pattern, re.I)
DICH = re.compile(r"transl|traduc|traduz|tradu[cç]|übersetz|[cç]eviri|перевод|翻译|汉化|漢化|번역|한글|t[lł]umacz|spolszcz|terjemah|locali[sz]", re.I)
BO_TU = re.compile(
    r"\b(vietnam(ese)?|vietnames|viet ?hoa|việt ?hóa|tiếng việt|vietsub|vh|vi|translat(ion|ions|ed|e|or)|trans|updated?|outdated?|"
    r"new|version|ver|unofficial|for 1 6|by|the|a|mod|cp|official|remake|reupload)\b", re.I)


def doc(p, mac_dinh=None):
    if not os.path.exists(p):
        return mac_dinh
    with open(p, encoding="utf-8-sig") as f:
        return json.load(f)


def bo_chu_thich(t):
    """JSONC -> JSON: bỏ // và /* */ ngoài chuỗi, bỏ dấu phẩy thừa."""
    t = re.sub(r'("(?:\\.|[^"\\])*")|//[^\n]*|/\*.*?\*/', lambda m: m.group(1) or "", t, flags=re.S)
    return re.sub(r'("(?:\\.|[^"\\])*")|,(\s*[}\]])', lambda m: m.group(1) or m.group(2), t)


def ghi(p, o):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "w", encoding="utf-8") as f:
        json.dump(o, f, ensure_ascii=False, separators=(",", ":"), sort_keys=isinstance(o, dict))


def so(v):
    """'4.1.10-beta' -> (4, 1, 10). None -> ()"""
    return tuple(int(x) for x in re.findall(r"\d+", re.split(r"[-+]", v or "")[0])[:4])


def lon_hon(a, b):
    a, b = so(a), so(b)
    n = max(len(a), len(b))
    return a + (0,) * (n - len(a)) > b + (0,) * (n - len(b))


def chuan_ten(t):
    t = re.sub(r"(?<=[a-z])(?=[A-Z][a-z])", " ", html.unescape(t or ""))   # MythicWeapons -> Mythic Weapons
    t = re.sub(r"\bv?\d+(\.\d+)+\w*", " ", t.lower())
    t = re.sub(r"['’`]s\b", "s", t).replace("_", " ")
    t = re.sub(r"[^\w]+", " ", t)
    t = BO_TU.sub(" ", t)
    return " ".join(t.split())


def giong(a, b):
    """Độ giống 0..1 giữa hai tên đã chuẩn hóa."""
    if not a or not b:
        return 0.0
    if a == b:
        return 1.0
    x, y = set(a.split()), set(b.split())
    chung = len(x & y)
    phu = chung / min(len(x), len(y)) if min(len(x), len(y)) >= 2 or max(len(x), len(y)) <= 3 else chung / max(len(x), len(y))
    return max(difflib.SequenceMatcher(None, a, b).ratio(), 0.55 * phu + 0.45 * chung / len(x | y))


def gon(t, n=180):
    t = " ".join(re.sub(r"\[/?[^\]]{1,80}\]|<[^>]{1,200}>", " ", html.unescape(t or "")).split())
    return t if len(t) <= n else t[:n].rsplit(" ", 1)[0].rstrip(",.;:") + "…"


def doc_trang(goc):
    ds = []
    for site in ("Nexus", "CurseForge", "ModDrop"):
        for thu_muc, _, teps in os.walk(os.path.join(goc, "dataset", "data", site)):
            for t in teps:
                if t.endswith(".json"):
                    ds.append(doc(os.path.join(thu_muc, t)))
    return ds


class Trang:
    """Một trang mod, rút gọn về đúng phần kho cần."""

    def __init__(self, d):
        self.site, self.id = d["Site"], d["Id"]
        self.k = "%s-%d" % (self.site.lower(), self.id)
        self.ten = html.unescape(d.get("Name") or "").strip() or self.k
        self.tac_gia = html.unescape(d.get("AuthorLabel") or d.get("Author") or "").strip()
        self.nguoi_dang = d.get("Author") or self.tac_gia   # AuthorLabel là chữ tự do, nhiều người điền tên mod
        self.link, self.ban = d.get("PageUrl"), d.get("Version")
        khac = d.get("OtherFields") or {}
        self.danh_muc = khac.get("CategoryId") if self.site == "Nexus" else None
        self.nguoi_lon = bool(khac.get("Adult"))
        self.mo_ta_day_du = d.get("Description") or ""
        self.tai = d.get("Downloads") or []
        self.cap_nhat = max([(w.get("Uploaded") or "")[:10] for w in self.tai] or [(d.get("Updated") or "")[:10]])
        self.mods = [(w, m) for w in self.tai for m in w.get("Mods") or []]
        self.uids = {}
        for w, m in self.mods:
            mf = m.get("Manifest") or {}
            u = (mf.get("UniqueId") or m.get("Id") or "").strip()
            if u:
                self.uids.setdefault(u.lower(), u)
        self._chinh()
        self.mo_ta = gon(d.get("TagLine") or (self.mf.get("Description") if self.mf else "") or "")
        self.ten_xet = self.ten.replace("_", " ")   # "TractorMod_Thai": \b không coi _ là ranh giới từ
        self.viet = bool(VIET.search(self.ten_xet))
        self.chuan = chuan_ten(self.ten)
        self.noi = []       # trang cùng mod ở nơi khác
        self.ban_dich = []  # trang bản dịch tiếng Việt
        self.goc = None     # nếu là bản dịch: khóa mod gốc
        self.so_can = 0

    def _chinh(self):
        """Chọn mod chính của trang: tệp Main trước, mod SMAPI/gói nội dung có tên giống tên trang nhất."""
        ung = [(w, m) for w, m in self.mods if m.get("Type") in ("Smapi", "ContentPack") and m.get("Manifest")]
        ten = chuan_ten(self.ten)
        ung.sort(key=lambda x: (x[0].get("Type") != "Main", -giong(chuan_ten(x[1]["Manifest"].get("Name")), ten),
                                x[1]["Type"] != "Smapi", x[0].get("Id") or 0))
        self.mf = ung[0][1]["Manifest"] if ung else None
        self.uid = (self.mf.get("UniqueId") or "").strip() if self.mf else ""
        loai = {m.get("Type") for _, m in self.mods}
        self.loai = ("smapi" if ung and ung[0][1]["Type"] == "Smapi" else "goi" if ung else "xnb" if "Xnb" in loai else "khac")
        self.khung = ((self.mf or {}).get("ContentPackFor") or {}).get("UniqueId") or ""

    def can(self):
        """Mã các mod phải cài kèm (từ tệp Main), không tính mod nằm sẵn trong trang."""
        chon = [m for w, m in self.mods if w.get("Type") == "Main"] or [m for _, m in self.mods]
        ra = {}
        for m in chon:
            mf = m.get("Manifest") or {}
            for d in ([mf["ContentPackFor"]] if mf.get("ContentPackFor") else []) + [
                    x for x in mf.get("Dependencies") or [] if x.get("IsRequired", True)]:
                u = (d.get("UniqueId") or "").strip()
                if u and u.lower() not in self.uids and u.lower() != "smapi":
                    ra.setdefault(u.lower(), u)
        return ra


def trang_nexus(t, chu):
    """Trang CurseForge/ModDrop -> trang Nexus của chính mod đó (cùng mã mod chính), nếu có."""
    c = chu.get(t.uid.lower()) if t.uid and t.site != "Nexus" else None
    return c if c and c.site == "Nexus" and c.uid.lower() == t.uid.lower() else None


def ghep_ban_dich(trang, tay):
    """Gán t.goc cho mỗi trang bản dịch tiếng Việt. Trả về danh sách (trang, điểm, cách ghép)."""
    theo_k = {t.k: t for t in trang}
    goc_co_the = [t for t in trang if not t.viet and not t.la_dich_khac]
    theo_ten = collections.defaultdict(list)
    theo_tu = collections.defaultdict(set)
    for t in goc_co_the:
        theo_ten[t.chuan].append(t)
        for w in set(t.chuan.split()):
            theo_tu[w].add(t.k)
    bc = []
    for t in (x for x in trang if x.viet):
        if t.k in tay:
            v = tay[t.k]
            t.goc = v if v in theo_k else None                  # "khong": mod gốc không còn trên các trang mod
            t.dich_game = v == "game"
            t.an = v == "bo"
            bc.append((t, 1.0, "tay"))
            continue
        # liên kết trong mô tả trỏ tới mod gốc là bằng chứng mạnh, nhưng trang hay liên kết cả mod nền nên vẫn phải so tên
        lk = {"nexus-%s" % i for i in re.findall(r"nexusmods\.com/stardewvalley/mods/(\d+)", t.mo_ta_day_du)} - {t.k}
        ung = {x.k for x in theo_ten.get(t.chuan, [])} | (lk & theo_k.keys())
        hiem = sorted((w for w in set(t.chuan.split()) if w in theo_tu), key=lambda w: len(theo_tu[w]))[:3]
        for w in hiem:
            if len(theo_tu[w]) <= 400:
                ung |= theo_tu[w]
        tot = (0.0, None, "")
        for k in sorted(ung):
            g = theo_k[k]
            if g.viet or g.la_dich_khac:
                continue
            d = giong(t.chuan, g.chuan)
            if g.uid and g.uid.lower() in t.uids:
                d += 0.3
            if k in lk:
                d += 0.35
            d += min(g.so_can, 50) / 5000 + (0.02 if g.site == "Nexus" else 0)  # hòa điểm: mod nhiều nơi dùng, trên Nexus
            if d > tot[0]:
                tot = (d, g, "link" if k in lk else "tên")
        if tot[1] and tot[0] >= (0.8 if tot[2] == "link" else 0.86):
            t.goc = tot[1].k
        bc.append((t, tot[0], tot[2] + (" ? " + tot[1].ten if tot[1] and not t.goc else "")))
    return bc


def doc_tuong_thich(goc):
    ra = {}
    for tep in ("mods.jsonc", "broken-content-packs.jsonc"):
        p = os.path.join(goc, "data", tep)
        with open(p, encoding="utf-8-sig") as f:
            d = json.loads(bo_chu_thich(f.read()))
        for m in next(v for k, v in d.items() if isinstance(v, list)):
            st = m.get("status") or ("unofficial" if m.get("unofficialUpdate") else "broken" if m.get("brokeIn") else "ok")
            e = {"st": st, "hong_tu": m.get("brokeIn"), "nexus": m.get("nexus"), "github": m.get("github"),
                 "va": (m.get("unofficialUpdate") or {}).get("url")}
            for u in (m.get("id") or "").split(","):
                if u.strip() and u.strip().lower() != "none":
                    ra.setdefault(u.strip().lower(), e)
    return ra


PC = {"ok": "chay", "optional": "chay", "unofficial": "ban_va", "workaround": "thay_the", "broken": "loi",
      "abandoned": "bo", "obsolete": "bo", "unknown": "chua_ro"}


def tinh_pc(t, tt):
    if t.loai == "xnb":
        return "xnb", None
    e = tt.get(t.uid.lower()) if t.uid else None
    if e and (e["nexus"] in (None, t.id) or t.site != "Nexus"):
        # danh sách không còn được cập nhật đều: tác giả đã ra tệp mới sau game 1.6 thì không kết luận là hỏng vì lỗi thời trước 1.6
        if e["st"] == "broken" and t.cap_nhat >= NGAY_GAME_16 and not lon_hon((re.findall(r"[\d.]+$", e["hong_tu"] or "") or [""])[0], "4.0") \
                and "1.6." not in (e["hong_tu"] or ""):
            return "chua_ro", e
        return PC.get(e["st"], "chua_ro"), e
    return ("cu" if t.cap_nhat < NGAY_GAME_16 else "chua_ro"), None


def tinh_android(t, smapi_android, khung_moi_nhat):
    """Nhận định cho Android, suy từ manifest và lời tác giả. Không phải kết quả chạy thử."""
    if t.loai in ("xnb", "khac"):
        return "xnb" if t.loai == "xnb" else "chua_ro"
    moi = [w for w in t.tai if (w.get("Uploaded") or "")[:10] >= NGAY_GAME_16_ANDROID]
    chu = " \n".join("%s %s" % (w.get("DisplayName") or "", w.get("Description") or "") for w in moi)
    am = re.search(r"(\bnot\b|n['’]t\b|\bno\b|incompatible|unsupported)[^.\n<]{0,40}\bandroid|android[^.\n<]{0,25}(\bnot\b|n['’]t\b|unsupported|incompatible)|\bpc only\b", chu, re.I)
    if re.search(r"android", chu, re.I) and not am:
        return "co_tep"

    def chay_duoc(w):
        ms = [m["Manifest"] for m in w.get("Mods") or [] if m.get("Manifest")]
        for mf in ms:
            if mf.get("MinimumApiVersion") and lon_hon(mf["MinimumApiVersion"], smapi_android):
                return False
            nen = mf.get("ContentPackFor") or {}
            cao = khung_moi_nhat.get((nen.get("UniqueId") or "").lower())
            if cao and nen.get("MinimumVersion") and lon_hon(nen["MinimumVersion"], cao):
                return False
        return bool(ms)
    chinh = [w for w in t.tai if w.get("Type") == "Main"] or t.tai
    if not any(chay_duoc(w) for w in chinh):
        return "chua_duoc"
    if t.cap_nhat < NGAY_GAME_16:
        return "cu"
    return "can_thu" if t.loai == "smapi" else "de_chay"


def phu_thuoc(w):
    """{mã mod viết thường: (mã mod, bản tối thiểu hoặc "")} mà tệp tải về cần, không tính mod nằm sẵn trong tệp."""
    trong, ra = set(), {}
    ms = [m["Manifest"] for m in w.get("Mods") or [] if m.get("Manifest")]
    for mf in ms:
        trong.add((mf.get("UniqueId") or "").strip().lower())
    for mf in ms:
        for d in ([mf["ContentPackFor"]] if mf.get("ContentPackFor") else []) + [
                x for x in mf.get("Dependencies") or [] if x.get("IsRequired", True)]:
            u, b = (d.get("UniqueId") or "").strip(), (d.get("MinimumVersion") or "").strip()
            if u and u.lower() not in trong and u.lower() not in CO_SAN and (u.lower() not in ra or lon_hon(b, ra[u.lower()][1])):
                ra[u.lower()] = (u, b)
    return ra


def smapi_can(w, ms):
    """Bản SMAPI tối thiểu của một tệp: lấy số lớn hơn giữa manifest và lời tác giả ("Needs SMAPI 4.4.0 or later")."""
    noi = re.findall(r"(?:needs?|requires?)\s+(?:at least\s+)?SMAPI\s+v?(\d+(?:\.\d+)+)", w.get("Description") or "", re.I)
    return max([mf.get("MinimumApiVersion") or "" for mf in ms] + noi[:1], key=so)


def chon_tep(t, uid, smapi, android):
    """Tệp tải về mới nhất trên trang t có chứa mod uid và chạy được với bản SMAPI này. None nếu không có."""
    ung = []
    for w in t.tai:
        ms = [m["Manifest"] for m in w.get("Mods") or [] if m.get("Manifest")]
        minh = [mf for mf in ms if (mf.get("UniqueId") or "").strip().lower() == uid]
        if not minh or lon_hon(smapi_can(w, ms), smapi):
            continue
        chu = "%s %s" % (w.get("DisplayName") or "", w.get("FileName") or "")
        co_android = bool(re.search(r"android|mobile", chu, re.I)) and not re.search(r"android|mobile", t.ten, re.I) \
            or bool(re.search(r"\bandroid (users? |players? )?only\b|\bonly for android\b", w.get("Description") or "", re.I))
        if co_android and not android:
            continue
        # tệp riêng cho Android trước (khi chọn cho Android), rồi tệp chính, rồi bản mới nhất
        ung.append(((co_android, w.get("Type") == "Main", so(minh[0].get("Version")), w.get("Uploaded") or ""), w, minh[0]))
    if not ung:
        return None
    _, w, mf = max(ung, key=lambda x: x[0])
    ms = [m["Manifest"] for m in w["Mods"] if m.get("Manifest")]
    can_smapi = smapi_can(w, ms)
    e = {"noi": t.site.lower(), "mod": t.id, "tep": w.get("Id"), "ten": w.get("DisplayName") if "/" in (w.get("FileName") or "/") else w["FileName"], "co": w.get("SizeInBytes"),
         "ban": mf.get("Version") or w.get("Version"), "smapi": can_smapi, "co_ma": sorted({(m.get("UniqueId") or "").strip() for m in ms} - {""}),
         "can": [list(x) for _, x in sorted(phu_thuoc(w).items())]}
    return {k: v for k, v in e.items() if v not in (None, "", [])}


def ban_tu_dong(gh, uid, ban_trang, smapi):
    """Bản trên GitHub Releases (tải tự động được). Bỏ nếu cũ hơn bản trên trang mod hoặc đòi SMAPI mới hơn."""
    e = (gh or {}).get(uid)
    if not e or lon_hon(e.get("smapi"), smapi) or lon_hon(ban_trang, e.get("ban")):
        return None
    return {k: e[k] for k in ("url", "sha256", "co", "ban", "smapi", "co_ma", "can") if e.get(k)}


def mod_nen(kho):
    """{mã mod: {"pc"|"android": mục}} các mod nền AowVN lưu sẵn (luu_mod.py). Rỗng khi chưa có chỗ phát (mod-nen.json > goc)."""
    goc, ra = (doc(os.path.join(kho, "mod-nen.json")) or {}).get("goc"), collections.defaultdict(dict)
    for x in doc(os.path.join(kho, "mod-nen-tep.json")) or [] if goc else []:
        e = {k: x[k] for k in ("sha256", "co", "ban", "smapi", "co_ma", "can", "giay_phep", "nguon") if x.get(k)}
        for m in x["may"]:
            ra[x["ma"].lower()][m] = dict(e, url="%s%s.zip" % (goc, x["sha256"]))
    return ra


def tim_repo(chu, co, tt):
    """[[chủ/repo, [mã mod]]], mod được cần nhiều đứng trước. Chỉ lấy nguồn đáng tin: danh sách SMAPI ghi, hoặc chính trang chủ của mod ghi trong UpdateKeys.
    Không tin UpdateKeys ở trang khác, vì ai cũng có thể đăng bản sửa mang mã của Content Patcher rồi trỏ về repo của mình."""
    ra, can = collections.defaultdict(set), collections.Counter()
    for u, t in chu.items():
        if t.k not in co or t.cap_nhat < NGAY_GAME_16 or t.viet:
            continue
        repo = (tt.get(u) or {}).get("github")
        for _, m in t.mods if not repo else []:
            mf = m.get("Manifest") or {}
            if (mf.get("UniqueId") or "").strip().lower() == u:
                for k in mf.get("UpdateKeys") or []:
                    z = re.match(r"\s*github:\s*([^@\s]+)", str(k), re.I)
                    repo = repo or (z and z.group(1))
        repo = (repo or "").strip().removesuffix(".git")
        if re.fullmatch(r"[\w.-]+/[\w.-]+", repo):
            ra[repo.lower()].add(u)
            can[repo.lower()] += t.so_can
    return [[r, sorted(x)] for r, x in sorted(ra.items(), key=lambda x: (-can[x[0]], x[0]))]


def bang_link(tatca, chu, co, tt):
    """{khóa link: [khóa trang trong kho]} cho link mà khóa trang không nằm sẵn trong đó: tên trên CurseForge, repo GitHub, trang trùng ở nơi khác, trang bản dịch tiếng Việt.
    Link Nexus và ModDrop ghi thẳng số trang nên bên đọc tự ra khóa, chỉ tra bảng này khi khóa đó không có trong mục lục."""
    ra = {}
    for t in tatca:
        g = None if t.nguoi_lon or t.an or t.la_dich_khac else t.k if t.k in co else t.goc if t.viet else (trang_nexus(t, chu) or t).k
        if g not in co:
            continue
        ten = re.search(r"curseforge\.com/stardewvalley/[\w-]+/([\w-]+)", t.link or "")
        for k in ([] if t.k == g else [t.k]) + (["curseforge/" + ten.group(1).lower()] if ten else []):
            ra[k] = [g]
    for repo, us in tim_repo(chu, co, tt):
        ra["github/" + repo] = sorted({chu[u].k for u in us}, key=lambda k: (-max(chu[u].so_can for u in us if chu[u].k == k), k))
    return ra


def dung(a):
    tho = doc_trang(a.du_lieu)
    if len(tho) < a.toi_thieu:
        sys.exit("Nguồn chỉ có %d trang mod (< %d): nghi tải thiếu, dừng." % (len(tho), a.toi_thieu))
    tatca = [Trang(d) for d in tho]
    theo_k = {t.k: t for t in tatca}
    vi_tay = doc(os.path.join(a.kho, "tieng-viet.json"), {})
    tay = doc(os.path.join(a.kho, "ghep-tay.json"), {})
    tt = doc_tuong_thich(a.tuong_thich)
    s_pc = theo_k["nexus-%d" % NEXUS_SMAPI_PC].ban
    s_an_day_du = max((w.get("Version") or "" for w in theo_k["nexus-%d" % NEXUS_SMAPI_ANDROID].tai), key=so)
    # Nhãn Android tính theo SMAPI gắn trong APK AowVN; bản tác giả đăng trên Nexus có thể cũ hơn nên tính riêng.
    # 4.3.2.5: số cuối là bản đóng gói Android, API là 4.3.2
    api = lambda v: ".".join(map(str, so(v)[:3]))
    s_an_nexus, s_an = api(s_an_day_du), api(max(s_an_day_du, SMAPI_ANDROID_AOWVN, key=so))

    # chủ của mỗi mã mod: không phải bản dịch, có UpdateKeys trỏ về chính nó, trên Nexus, ID nhỏ nhất
    ung = collections.defaultdict(list)
    for t in tatca:
        for w, m in t.mods:
            mf = m.get("Manifest") or {}
            u = (mf.get("UniqueId") or "").strip().lower()
            if u:
                tro = any(re.match(r"(nexus|curseforge|moddrop):\s*%d\b" % t.id, str(x), re.I) and str(x).lower().startswith(t.site.lower())
                          for x in mf.get("UpdateKeys") or [])
                dich = bool(t.viet or CUOI_LA_NGON_NGU.search(t.ten_xet) or DICH.search(t.ten_xet) or NGON_NGU_KHAC.search(t.ten_xet))
                ung[u].append((dich, not tro, t.nguoi_lon, t.site != "Nexus", t.id, t.k))
    chu = {u: theo_k[min(v)[-1]] for u, v in ung.items()}

    can = {t.k: t.can() for t in tatca}
    dem = collections.Counter(u for t in tatca if not t.nguoi_lon for u in can[t.k])
    for u, n in dem.items():
        if u in chu:
            chu[u].so_can = max(chu[u].so_can, n)
    dem_ten = collections.Counter(t.chuan for t in tatca)
    for t in tatca:
        # bản dịch sang tiếng khác: tên có tên ngôn ngữ, và (có chữ "translation" hoặc không tự có mod riêng)
        t.dich_game = t.an = False
        t.la_dich_khac = not t.viet and bool(NGON_NGU_KHAC.search(t.ten_xet) and (DICH.search(t.ten_xet) or (t.uid and chu.get(t.uid.lower()) is not t) or t.loai == "khac")
                                             or CUOI_LA_NGON_NGU.search(t.ten_xet) or DICH.search(t.ten_xet) and t.loai == "khac")
        if tay.get(t.k) == "mod":   # có chữ Vietnamese trong tên nhưng là mod thường (món ăn Việt...)
            t.viet = False
    bao = ghep_ban_dich(tatca, tay)
    for t, _, _ in bao:
        if t.goc:
            g = theo_k[t.goc]
            g = trang_nexus(g, chu) or g
            t.goc = g.k
            g.ban_dich.append(t)

    # khung (Content Patcher...) mới nhất còn chạy được với SMAPI Android, để biết gói nội dung nào đòi bản quá mới
    def khung_cho(smapi):
        ra = {}
        for u, t in chu.items():
            if t.so_can:
                bs = [m["Manifest"]["Version"] for _, m in t.mods if m.get("Manifest") and (m["Manifest"].get("UniqueId") or "").lower() == u
                      and not lon_hon(m["Manifest"].get("MinimumApiVersion"), smapi)]
                if bs:
                    ra[u] = max(bs, key=so)
        return ra
    khung, khung_nexus = khung_cho(s_an), khung_cho(s_an_nexus)

    lay = []
    for t in tatca:
        if t.nguoi_lon or t.an or t.la_dich_khac or not t.tai:
            continue
        if t.viet and t.goc:                                   # đã gắn vào mod gốc
            continue
        if not t.viet and trang_nexus(t, chu):                 # cùng mod đăng ở nơi khác
            trang_nexus(t, chu).noi.append(t)
            continue
        lay.append(t)
    co = {t.k for t in lay}

    aow, aow_tep = {}, {}
    for s in sorted(os.listdir(a.mods)) if a.mods and os.path.isdir(a.mods) else []:
        m = doc(os.path.join(a.mods, s, "mod.json")) if not s.startswith("_") else None
        if m and (m.get("quyen") or {}).get("trang_thai") == "duoc_phep":
            x = {"slug": s, "phien_ban_goc": m.get("phien_ban_goc") or None}
            vi = {k: v for k, v in (doc(os.path.join(a.mods, s, "vi.json")) or {}).items() if isinstance(v, str) and v.strip()}
            if vi:      # game tải tệp này rồi ghép vào i18n của mod, nên không cần bản đóng gói riêng
                b = json.dumps(vi, ensure_ascii=False, separators=(",", ":"), sort_keys=True).encode("utf-8")
                aow_tep[s] = b
                x.update(tep="aowvn/%s.json" % s, sha256=hashlib.sha256(b).hexdigest(), so_cau=len(vi), vao=(m.get("dong_goi") or {}).get("ten_tep") or "default.json")
            aow[(m.get("unique_id") or "").lower()] = x

    vi_thua = set(vi_tay) - {"_ghi_chu"}
    muc, chi_tiet, id_ = [], collections.defaultdict(dict), collections.defaultdict(dict)
    viet_hoa, tk = {}, collections.Counter()
    tai, tep_gh = collections.defaultdict(dict), doc(getattr(a, "github", None) or "", {})
    gh = tep_gh.get("mod") or {}
    nen, nen_cu = mod_nen(a.kho), []
    danh_muc = sorted(set(DANH_MUC.values())) + [""]
    for t in sorted(lay, key=lambda t: (-t.so_can, t.k)):
        v = vi_tay.get(t.k) or {}
        vi_thua.discard(t.k)
        pc, e = tinh_pc(t, tt)
        an = v.get("android") or tinh_android(t, s_an, khung)
        an_moi = not v.get("android") and an != "chua_duoc" and tinh_android(t, s_an_nexus, khung_nexus) == "chua_duoc"
        loai = "dich_game" if t.dich_game else "ban_dich" if t.viet else t.loai
        t.ban_dich.sort(key=lambda b: b.cap_nhat, reverse=True)
        bd = [{"ten": b.ten, "tac_gia": b.nguoi_dang, "ban": b.ban, "ngay": b.cap_nhat, "link": b.link} for b in t.ban_dich if not b.nguoi_lon and not b.an]
        dm = DANH_MUC.get(t.danh_muc, "")
        aw = aow.get(t.uid.lower()) if t.uid and chu[t.uid.lower()] is t else None
        ct = {"ten": t.ten, "ten_vi": v.get("ten_vi"), "tac_gia": t.tac_gia, "loai": loai, "danh_muc": dm or None, "id": t.uid or None,
              "ban": t.ban or (t.mf or {}).get("Version"), "ngay": t.cap_nhat, "link": t.link, "mo_ta_vi": v.get("mo_ta_vi"), "mo_ta_goc": t.mo_ta or None,
              "ghi_chu_vi": v.get("ghi_chu_vi"), "pc": pc, "android": an, "android_can_smapi_moi": an_moi or None, "hong_tu": (e or {}).get("hong_tu") if pc not in ("chay", "chua_ro") else None,
              "ban_va": (e or {}).get("va"), "smapi_toi_thieu": (t.mf or {}).get("MinimumApiVersion"), "game_toi_thieu": (t.mf or {}).get("MinimumGameVersion"),
              "duoc_can": t.so_can or None, "ban_dich": bd, "nhac_viet": bool(not t.viet and NHAC_VIET.search(t.mo_ta_day_du)) or None, "aowvn": aw,
              "noi_khac": [{"noi": x.site, "link": x.link} for x in t.noi],
              "can": [{"id": u0, "ten": chu[u].ten if u in chu else None, "k": chu[u].k if u in chu and chu[u].k in co else None,
                       "link": chu[u].link if u in chu and not chu[u].nguoi_lon else None} for u, u0 in sorted(can[t.k].items())]}
        ct = {k: x for k, x in ct.items() if x not in (None, [], "")}
        chi_tiet[tep_chi_tiet(t.k)][t.k] = ct
        muc.append([t.k, t.ten, t.tac_gia, loai, danh_muc.index(dm), t.cap_nhat, t.so_can, pc, an, len(bd) + (1 if aw else 0), v.get("ten_vi") or "",
                    v.get("mo_ta_vi") or "", 1 if aw else 0])
        tk["tong"] += 1
        tk["loai_" + loai] += 1
        tk["pc_" + pc] += 1
        tk["android_" + an] += 1
        tk["android_can_smapi_moi"] += an_moi
        tk["co_ban_dich"] += bool(bd or aw)
        tk["aowvn_viet_hoa"] += bool(aw)
        tk["co_mo_ta_vi"] += bool(v.get("mo_ta_vi"))
        gon_ = {k: ct[k] for k in ("ten", "ten_vi", "mo_ta_vi", "ghi_chu_vi", "ban", "link", "pc", "android", "android_can_smapi_moi", "ban_dich", "aowvn") if k in ct}
        gon_["k"] = t.k
        for u, u0 in t.uids.items():
            if chu.get(u) is t:
                tep, tep_an = chon_tep(t, u, s_pc, False), chon_tep(t, u, s_an, True)
                if tep or tep_an:
                    y = {"ten": t.ten, "k": t.k, "link": t.link, "tep": tep, "tep_android": tep_an if tep_an != tep else None, "chua_duoc_android": not tep_an or None,
                         "tu_dong": ban_tu_dong(gh, u, (tep or tep_an).get("ban"), s_pc),
                         "luu": (nen.get(u) or {}).get("pc"), "luu_android": (nen.get(u) or {}).get("android"),
                         "aowvn": aow[u] if (aow.get(u) or {}).get("tep") else None}
                    tai[tep_id(u)][u] = {k: z for k, z in y.items() if z}
                    tk["tai_duoc"] += 1
                    tk["tai_tu_dong"] += "tu_dong" in tai[tep_id(u)][u] or "luu" in tai[tep_id(u)][u]
                    if y["luu"] and lon_hon((tep or {}).get("ban"), y["luu"]["ban"]):
                        nen_cu.append("- Mod nền lưu sẵn đã cũ: %s có bản %s, đang lưu %s" % (u0, tep["ban"], y["luu"]["ban"]))
                x = dict(gon_)
                if u != t.uid.lower():     # mod phụ nằm chung trang: tên trang không phải tên của nó
                    x.pop("mo_ta_vi", None); x.pop("ten_vi", None); x.pop("ghi_chu_vi", None); x["chinh"] = t.uid
                    x["ten"] = next(m["Manifest"].get("Name") or u0 for _, m in t.mods if m.get("Manifest") and (m["Manifest"].get("UniqueId") or "").strip().lower() == u) \
                        if any(m.get("Manifest") and (m["Manifest"].get("UniqueId") or "").strip().lower() == u for _, m in t.mods) else u0
                id_[tep_id(u)][u] = x
                if u == t.uid.lower() and (bd or v or aw):
                    viet_hoa[u] = x
    tk["trang_ban_dich_viet"] = sum(1 for t in tatca if t.viet and not t.nguoi_lon and t.tai)

    if getattr(a, "xuat_repo", None):
        ghi(a.xuat_repo, tim_repo(chu, co, tt))
        return tk, bao, vi_thua

    # ghi ra
    ra = a.ra
    if os.path.exists(ra):
        shutil.rmtree(ra)
    api = os.path.join(ra, "api", "v%d" % PHIEN_BAN_API)
    for n, o in chi_tiet.items():
        ghi(os.path.join(api, "trang", n + ".json"), o)
    for n, o in id_.items():
        ghi(os.path.join(api, "id", n + ".json"), o)
    for n, o in tai.items():
        ghi(os.path.join(api, "tai", n + ".json"), o)
    for s, b in aow_tep.items():
        os.makedirs(os.path.join(api, "aowvn"), exist_ok=True)
        with open(os.path.join(api, "aowvn", s + ".json"), "wb") as f:
            f.write(b)
    if gh:
        ghi(os.path.join(api, "github.json"), tep_gh)      # lần chạy sau dùng lại, khỏi tải lại tệp đã kiểm
    ghi(os.path.join(api, "viet-hoa.json"), viet_hoa)
    ghi(os.path.join(api, "gui-loi.json"), doc(os.path.join(a.kho, "gui-loi.json"), {"may": ""}))      # địa chỉ máy nhận log lỗi của game (tools/nhan-loi)
    ngay_nguon = doc_ngay_nguon(a.du_lieu, tatca)
    ghi(os.path.join(api, "muc-luc.json"), {"cot": ["k", "ten", "tac_gia", "loai", "danh_muc", "ngay", "duoc_can", "pc", "android", "so_ban_dich", "ten_vi", "mo_ta_vi", "aowvn"],
                                            "danh_muc": danh_muc, "mod": muc})
    ghi(os.path.join(api, "link.json"), bang_link(tatca, chu, co, tt))
    ghi(os.path.join(api, "tom-tat.json"), {
        "phien_ban": PHIEN_BAN_API, "ngay_nguon": ngay_nguon, "smapi_pc": s_pc, "smapi_android": s_an_day_du, "smapi_android_aowvn": SMAPI_ANDROID_AOWVN,
        "thong_ke": dict(tk),
        "nguon": [{"ten": "StardewModDataset", "tac_gia": "Pathoschild", "link": "https://github.com/Pathoschild/StardewModDataset", "giay_phep": "MIT"},
                  {"ten": "SMAPI compatibility list", "tac_gia": "Pathoschild và cộng đồng", "link": "https://github.com/Pathoschild/SmapiCompatibilityList", "giay_phep": "MIT; phần cũ CC BY-NC-SA 3.0"}]})
    ma = hashlib.sha1()
    for g, _, teps in sorted(os.walk(os.path.join(HERE, "trang"))):
        for n in sorted(teps):
            with open(os.path.join(g, n), "rb") as f:
                ma.update(f.read())
    for n in sorted(os.listdir(os.path.join(HERE, "trang"))):
        with open(os.path.join(HERE, "trang", n), encoding="utf-8") as f:
            s = f.read()
        with open(os.path.join(ra, n), "w", encoding="utf-8") as f:
            f.write(s.replace("{{VER}}", ma.hexdigest()[:10]).replace("{{NGAY}}", ngay_nguon))
    giay = []
    for ten, p in (("StardewModDataset", a.du_lieu), ("SmapiCompatibilityList", a.tuong_thich)):
        with open(os.path.join(p, "LICENSE"), encoding="utf-8") as f:
            giay.append("===== %s =====\n%s" % (ten, f.read().strip()))
    with open(os.path.join(ra, "GIAY-PHEP-DU-LIEU.txt"), "w", encoding="utf-8") as f:
        f.write("\n\n".join(giay) + "\n")

    if a.bao_cao:
        chua = sorted((x for x in bao if x[2] != "tay" and not x[0].goc and not x[0].dich_game and not x[0].an and not x[0].nguoi_lon and x[0].tai), key=lambda x: -x[1])
        with open(a.bao_cao, "w", encoding="utf-8") as f:
            f.write("# Báo cáo kho mod (%s)\n\n" % ngay_nguon)
            f.write("| Mục | Số |\n|---|---|\n" + "".join("| %s | %d |\n" % x for x in sorted(tk.items())))
            f.write("\n## Bản dịch tiếng Việt chưa ghép được mod gốc: %d\n\nThêm vào `kho-mod/ghep-tay.json`.\n\n" % len(chua))
            f.write("| Khóa | Tên | Điểm | Gợi ý |\n|---|---|---|---|\n" + "".join("| %s | %s | %.2f | %s |\n" % (t.k, t.ten.replace("|", "/"), d, c.replace("|", "/")) for t, d, c in chua))
            if nen_cu:
                f.write("\n## Mod nền cần dựng lại\n\n" + "\n".join(nen_cu) + "\n")
            if vi_thua:
                f.write("\n## Mục tiếng Việt không còn mod tương ứng\n\n" + "\n".join("- " + k for k in sorted(vi_thua)) + "\n")
    return tk, bao, vi_thua


def doc_ngay_nguon(goc, tatca):
    # ngày mới nhất trong dữ liệu, không lấy giờ chạy, để nguồn không đổi thì đầu ra không đổi
    return max(t.cap_nhat for t in tatca if t.cap_nhat <= (datetime.date.today() + datetime.timedelta(1)).isoformat())


def tep_chi_tiet(k):
    s, i = k.rsplit("-", 1)
    return "%s-%d" % (s, int(i) // (500 if s == "nexus" else 200000))


def tep_id(u):
    return hashlib.sha1(u.lower().encode("utf-8")).hexdigest()[:2]


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--du-lieu", required=True)
    p.add_argument("--tuong-thich", required=True)
    p.add_argument("--ra")
    p.add_argument("--xuat-repo", help="chỉ ghi danh sách repo GitHub cần hỏi (cho github_tep.py) rồi dừng")
    p.add_argument("--mods", default=os.path.join(os.path.dirname(HERE), "mods"))
    p.add_argument("--kho", default=HERE, help="thư mục chứa tieng-viet.json, ghep-tay.json")
    p.add_argument("--github", help="tệp của github_tep.py: mod tải tự động được từ GitHub Releases")
    p.add_argument("--bao-cao")
    p.add_argument("--toi-thieu", type=int, default=TOI_THIEU_TRANG)
    a = p.parse_args()
    if not a.ra and not a.xuat_repo:
        p.error("cần --ra hoặc --xuat-repo")
    tk, bao, _ = dung(a)
    print(json.dumps(tk, ensure_ascii=False, indent=1, sort_keys=True))


if __name__ == "__main__":
    main()
