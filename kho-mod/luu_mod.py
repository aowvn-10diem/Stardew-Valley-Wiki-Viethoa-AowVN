#!/usr/bin/env python3
"""Dựng các mod nền có giấy phép cho phát lại từ mã nguồn gốc của tác giả, để game tự tải mà không phải bấm trên Nexus.

  python3 -I kho-mod/luu_mod.py --game <game PC đã có SMAPI> --lam <thư mục làm việc> --ra <thư mục ra> [--chi Ma.Mod ...]

Danh sách ở kho-mod/mod-nen.json: repo, commit của đúng bản phát hành, giấy phép. Không sửa mã của tác giả; chỗ phải chỉnh để dựng được
trên Linux (tên thư mục sai hoa thường, số bản) ghi rõ trong danh sách. Mỗi gói kèm nguyên văn giấy phép và NGUON.txt.
Cần dotnet SDK 10 (biến DOTNET trỏ tới tệp chạy, mặc định "dotnet") và DLL game nên không chạy trên Actions.
Xong thì ghi kho-mod/mod-nen-tep.json (mã băm, cỡ, mod phụ thuộc) để xay_kho.py dùng, và <ra>/<sha256>.zip để đưa lên R2 (lệnh ở README, mục Máy phát).
"""
import argparse, glob, hashlib, io, json, os, subprocess, sys, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import github_tep, xay_kho  # noqa: E402

DUOC_PHAT_LAI = {"MIT", "GPL-3.0", "Apache-2.0", "LGPL-3.0"}


def chay(*a, **k):
    r = subprocess.run(list(a), capture_output=True, text=True, errors="replace", **k)
    if r.returncode:
        sys.exit("LỖI: %s\n%s" % (" ".join(a), (r.stdout + r.stderr)[-3000:]))
    return r.stdout


def lay_nguon(lam, m):
    """Mỗi mod một bản mã nguồn sạch đúng commit, để mod trước không để lại gì cho mod sau."""
    d = os.path.join(lam, m["ma"] + "-" + m["commit"][:8])
    if not os.path.isdir(os.path.join(d, ".git")):
        chay("git", "init", "-q", d)
        chay("git", "-C", d, "fetch", "-q", "--depth", "1", "https://github.com/%s.git" % m["repo"], m["commit"])
    chay("git", "-C", d, "checkout", "-q", "-f", m["commit"])
    chay("git", "-C", d, "clean", "-q", "-fdx")
    for ten, toi in (m.get("lien_ket") or {}).items():      # mã viết trên Windows, không phân biệt hoa thường
        os.symlink(toi, os.path.join(d, ten))
    for tep, (cu, moi) in (m.get("thay") or {}).items():
        with open(os.path.join(d, tep), encoding="utf-8-sig") as f:
            s = f.read()
        if s.count(cu) != 1:
            sys.exit("LỖI: %s không còn đúng một chỗ %s" % (tep, cu))
        with open(os.path.join(d, tep), "w", encoding="utf-8") as f:
            f.write(s.replace(cu, moi))
    return d


def dong_goi(b, m, giay_phep):
    """Zip do ModBuildConfig làm -> zip lặp lại được, thêm giấy phép và nguồn vào thư mục mod."""
    ra = io.BytesIO()
    with zipfile.ZipFile(io.BytesIO(b)) as z, zipfile.ZipFile(ra, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as o:
        muc = {i.filename.replace("\\", "/"): z.read(i) for i in z.infolist() if not i.is_dir()}
        goc = min((n for n in muc if n.endswith("manifest.json")), key=len).rpartition("/")[0]
        muc[goc + "/LICENSE.txt"] = giay_phep
        muc[goc + "/NGUON.txt"] = ("%s, giấy phép %s.\nMã nguồn: https://github.com/%s/tree/%s\nAowVN dựng từ mã nguồn này, không sửa tính năng.\n"
                                   % (m["ten"], m["giay_phep"], m["repo"], m["commit"])).encode()
        for n, d in sorted(muc.items()):
            i = zipfile.ZipInfo(n, (2026, 1, 1, 0, 0, 0))
            i.external_attr = 0o644 << 16
            o.writestr(i, d, zipfile.ZIP_DEFLATED, 9)
    return ra.getvalue()


def main():
    p = argparse.ArgumentParser()
    for t in ("game", "lam", "ra"):
        p.add_argument("--" + t, required=True)
    p.add_argument("--chi", nargs="*", help="chỉ dựng những mã mod này, các mod khác giữ kết quả cũ")
    a = p.parse_args()
    game, lam, ra = (os.path.abspath(x) for x in (a.game, a.lam, a.ra))
    os.makedirs(ra, exist_ok=True)
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1", DOTNET_ROLL_FORWARD="Major")
    tep_ra = os.path.join(HERE, "mod-nen-tep.json")
    kq = [x for x in xay_kho.doc(tep_ra, []) if a.chi and x["ma"].lower() not in {c.lower() for c in a.chi}]
    for m in xay_kho.doc(os.path.join(HERE, "mod-nen.json"))["mod"]:
        if a.chi and m["ma"].lower() not in {c.lower() for c in a.chi}:
            continue
        if m["giay_phep"] not in DUOC_PHAT_LAI:
            sys.exit("LỖI: %s có giấy phép %s, không được phát lại." % (m["ma"], m["giay_phep"]))
        d = lay_nguon(lam, m)
        zr = os.path.join(d, "_aowvn")
        chay(os.environ.get("DOTNET", "dotnet"), "build", os.path.join(d, m["du_an"]), "-c", "Release", "-v", "q", "-p:GamePath=" + game, "-p:EnableModDeploy=false",
             "-p:EnableModZip=true", "-p:ModZipPath=" + zr, "-p:SolutionDir=" + d + "/", "-p:WarningLevel=0", "-p:RunAnalyzers=false", *m.get("tuy_chon", []), env=env, cwd=d)
        z = [x for x in glob.glob(zr + "/*.zip") if any(mf["UniqueId"].lower() == m["ma"].lower() for mf in github_tep.doc_zip(open(x, "rb").read()))]
        if len(z) != 1:
            sys.exit("LỖI: %s dựng ra %s" % (m["ma"], os.listdir(zr) if os.path.isdir(zr) else "không có gói nào"))
        with open(z[0], "rb") as f, open(os.path.join(d, m.get("tep_giay_phep", "LICENSE")), "rb") as g:
            b = dong_goi(f.read(), m, g.read())
        sha = hashlib.sha256(b).hexdigest()
        ms = github_tep.doc_zip(b)
        ban = next(x["Version"] for x in ms if x["UniqueId"].lower() == m["ma"].lower())
        if ban != m["ban"]:
            sys.exit("LỖI: %s dựng ra bản %s, danh sách ghi %s" % (m["ma"], ban, m["ban"]))
        w = {"Mods": [{"Manifest": x} for x in ms]}
        with open(os.path.join(ra, sha + ".zip"), "wb") as f:
            f.write(b)
        kq.append({"ma": m["ma"], "may": m.get("may", ["pc", "android"]), "sha256": sha, "co": len(b), "ban": ban, "smapi": m.get("smapi") or xay_kho.smapi_can(w, ms),
                   "co_ma": sorted(x["UniqueId"] for x in ms), "can": [list(x) for _, x in sorted(xay_kho.phu_thuoc(w).items())], "giay_phep": m["giay_phep"],
                   "nguon": "https://github.com/%s/tree/%s" % (m["repo"], m["commit"])})
        print("%s %s  %d KB  %s" % (m["ma"], ban, len(b) // 1024, sha[:12]), flush=True)
    kq.sort(key=lambda x: (x["ma"].lower(), x["ban"]))
    with open(tep_ra, "w", encoding="utf-8") as f:
        json.dump(kq, f, ensure_ascii=False, indent=1)
        f.write("\n")


if __name__ == "__main__":
    main()
