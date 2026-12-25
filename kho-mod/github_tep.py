#!/usr/bin/env python3
"""Tìm bản phát hành trên GitHub Releases của các mod trong kho: loại nguồn duy nhất cho phép tải tự động, không cần tài khoản.

  GITHUB_TOKEN=... python3 -I kho-mod/github_tep.py --repo <tệp của xay_kho.py --xuat-repo> --cu <github.json lần trước> --ra github.json

Mỗi tệp zip được tải về
đọc manifest và tính SHA-256 một lần; lần sau cùng đường dẫn và cùng cỡ thì dùng lại kết quả cũ. Không lưu lại tệp mod nào.
Hết hạn mức hoặc mạng lỗi giữa chừng thì giữ kết quả cũ của những repo chưa hỏi được.
"""
import argparse, concurrent.futures, hashlib, io, json, os, re, sys, urllib.error, urllib.request, zipfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xay_kho  # noqa: E402

TOI_DA_MOT_TEP = 60 << 20      # tệp lớn hơn thì để người chơi tải ở trang mod
TOI_DA_REPO = 950              # GITHUB_TOKEN của Actions được 1.000 lượt hỏi mỗi giờ


def doc_manifest(t):
    """manifest.json của mod hay có chú thích và dấu phẩy thừa như SMAPI cho phép."""
    return json.loads(xay_kho.bo_chu_thich(t.decode("utf-8-sig")))


def doc_zip(b):
    """Dữ liệu một tệp zip -> [manifest] viết hoa khóa như StardewModDataset. [] nếu không phải gói mod."""
    ra = []
    try:
        z = zipfile.ZipFile(io.BytesIO(b))
    except zipfile.BadZipFile:
        return ra
    for i in z.infolist():
        if i.filename.replace("\\", "/").split("/")[-1].lower() == "manifest.json" and i.file_size < 1 << 20:
            try:
                k = {a.lower(): v for a, v in doc_manifest(z.read(i)).items()}
            except (ValueError, AttributeError, UnicodeDecodeError):
                continue
            hoa = lambda d: {{"uniqueid": "UniqueId", "minimumversion": "MinimumVersion", "isrequired": "IsRequired"}.get(a.lower(), a): v for a, v in d.items()}
            if k.get("uniqueid"):
                ra.append({"UniqueId": str(k["uniqueid"]), "Version": str(k.get("version") or ""), "MinimumApiVersion": k.get("minimumapiversion"),
                           "ContentPackFor": hoa(k["contentpackfor"]) if isinstance(k.get("contentpackfor"), dict) else None,
                           "Dependencies": [hoa(x) for x in k.get("dependencies") or [] if isinstance(x, dict)]})
    return ra


def muc(tep, b, uids, repo):
    """{mã mod: mục} cho những mã mod mà repo này là chủ."""
    ms = doc_zip(b)
    trong = {m["UniqueId"].strip().lower() for m in ms}
    ra = {}
    for m in ms:
        u = m["UniqueId"].strip().lower()
        if u in uids and u not in ra:
            w = {"Mods": [{"Manifest": x} for x in ms]}
            ra[u] = {"repo": repo, "url": tep["browser_download_url"], "sha256": hashlib.sha256(b).hexdigest(), "co": len(b), "ban": m["Version"],
                     "smapi": xay_kho.smapi_can(w, ms), "co_ma": sorted(trong), "can": [list(x) for _, x in sorted(xay_kho.phu_thuoc(w).items())]}
    return ra


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--repo", required=True)
    p.add_argument("--cu")
    p.add_argument("--ra", required=True)
    a = p.parse_args()
    cu = xay_kho.doc(a.cu, {}) if a.cu else {}
    khong_co = set(cu.get("khong_co") or [])      # tệp đã tải về xem và không chứa mod nào cần
    cu, theo_url = cu.get("mod") or {}, {}
    for u, e in cu.items():
        theo_url.setdefault(e["url"], {})[u] = e
    token = os.environ.get("GITHUB_TOKEN")

    def lay(url, api):
        h = {"User-Agent": "aowvn-kho-mod"}
        if api:
            h["Accept"] = "application/vnd.github+json"
            if token:
                h["Authorization"] = "Bearer " + token
        with urllib.request.urlopen(urllib.request.Request(url, headers=h), timeout=60) as r:
            return r.read(TOI_DA_MOT_TEP + 1)

    def mot(x):
        repo, uids = x
        try:
            ph = json.loads(lay("https://api.github.com/repos/%s/releases?per_page=10" % repo, True))
        except urllib.error.HTTPError as e:
            return repo, ({} if e.code == 404 else None), "HTTP %d" % e.code
        except Exception as e:
            return repo, None, type(e).__name__
        ra = {}
        for r in ph:                      # mới trước cũ; repo nhiều mod thì mỗi mod nằm ở một bản phát hành khác nhau
            if r.get("draft") or r.get("prerelease"):
                continue
            for t in r.get("assets") or []:
                if not t["name"].lower().endswith(".zip") or t["size"] > TOI_DA_MOT_TEP or re.search(r"android|debug|source", t["name"], re.I):
                    continue
                url = t["browser_download_url"]
                if not url.lower().startswith("https://github.com/" + repo.lower() + "/releases/download/") or url in khong_co:
                    continue                     # repo đã đổi chủ/đổi tên thì không còn đáng tin
                e = theo_url.get(url)
                bam = (t.get("digest") or "").removeprefix("sha256:")
                if not e or any(m["co"] != t["size"] or bam and m["sha256"] != bam for m in e.values()):
                    try:
                        e = muc(t, lay(url, False), uids, repo)
                    except Exception:
                        continue
                    if not e:
                        bo.append(url)
                for u, m in e.items():
                    if u in uids and u not in ra or u in ra and xay_kho.lon_hon(m["ban"], ra[u]["ban"]):
                        ra[u] = m
            if uids <= ra.keys():
                break
        return repo, ra, ""

    repos = [(r, set(u)) for r, u in xay_kho.doc(a.repo)][:TOI_DA_REPO]
    ra, loi, bo = {}, [], []
    with concurrent.futures.ThreadPoolExecutor(8) as ex:
        for repo, m, vi_sao in ex.map(mot, repos):
            if m is None:
                loi.append("%s (%s)" % (repo, vi_sao))
                m = {u: e for u, e in cu.items() if e.get("repo", "").lower() == repo.lower()}
            for u, e in m.items():
                if u not in ra or xay_kho.lon_hon(e["ban"], ra[u]["ban"]):
                    ra[u] = e
    xay_kho.ghi(a.ra, {"mod": ra, "khong_co": sorted(khong_co | set(bo))})
    print("%d repo, %d mod tải tự động được, %d repo lỗi%s" % (len(repos), len(ra), len(loi), ": " + ", ".join(loi[:10]) if loi else ""))


if __name__ == "__main__":
    main()
