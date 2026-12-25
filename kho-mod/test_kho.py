"""Kiểm thử kho mod bằng dữ liệu giả: python3 -m unittest discover -s kho-mod -p "test_*.py" """
import argparse, hashlib, io, json, os, subprocess, sys, tempfile, unittest, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import github_tep
import xay_kho


def trang(i, ten, uid=None, loai="ContentPack", site="Nexus", ngay="2026-01-01", mo_ta="", nguoi_lon=False, tep="", **mf):
    mods = [{"Type": loai, "Id": uid, "Manifest": dict({"UniqueId": uid, "Name": ten, "Version": "1.0.0"}, **mf) if uid else None}]
    return {"Site": site, "Id": i, "Name": ten, "Author": "ai-do", "PageUrl": "https://vi-du/%s/%d" % (site, i), "Version": "1.0.0",
            "Description": mo_ta, "OtherFields": {"CategoryId": 27, "Adult": nguoi_lon},
            "Downloads": [{"Id": i, "Type": "Main", "DisplayName": ten, "Description": tep, "Uploaded": ngay + "T00:00:00", "Version": "1.0.0", "Mods": mods}]}


NEN = {"UniqueId": "Pathoschild.ContentPatcher", "MinimumVersion": "2.0.0"}
DU_LIEU = [
    trang(2400, "SMAPI", None), trang(44436, "SMAPI Android", None),
    trang(1915, "Content Patcher", "Pathoschild.ContentPatcher", "Smapi", MinimumApiVersion="4.1.0", Version="2.8.0"),
    trang(10, "Big Farm Expansion", "A.BigFarm", ContentPackFor=NEN),
    trang(11, "Big Farm Expansion - Vietnamese Translation", None),
    trang(12, "Viet hoa linh tinh", None, mo_ta="https://www.nexusmods.com/stardewvalley/mods/10"),
    trang(13, "Big Farm Expansion - French", "A.BigFarm"),
    trang(14, "BigFarm_Thai_Ai_Do", "A.BigFarm"),
    trang(20, "Needs New Smapi", "A.Moi", "Smapi", MinimumApiVersion="4.5.0"),
    trang(27, "Needs Future Smapi", "A.TuongLai", "Smapi", MinimumApiVersion="99.0.0"),
    trang(21, "Needs New Patcher", "A.MoiCP", ContentPackFor={"UniqueId": "Pathoschild.ContentPatcher", "MinimumVersion": "9.0.0"}),
    trang(22, "Code Mod", "A.Ma", "Smapi", MinimumApiVersion="4.0.0"),
    trang(23, "Old Mod", "A.Cu", "Smapi", ngay="2020-01-01"),
    trang(24, "Phone Mod", "A.May", "Smapi", tep="Works on Android"),
    trang(25, "Not Phone Mod", "A.KhongMay", "Smapi", tep="Does not work on Android"),
    trang(26, "Broken Mod", "A.Hong", "Smapi", ngay="2023-01-01"),
    trang(30, "Adult Mod", "A.Lon", nguoi_lon=True),
    dict(trang(100, "Big Farm Expansion", "A.BigFarm", site="CurseForge"), PageUrl="https://www.curseforge.com/stardewvalley/mods/Big-Farm"),
    trang(40, "Tree Of Needs", "A.Cay", "Smapi", Dependencies=[
        {"UniqueId": "A.BigFarm", "MinimumVersion": "1.0.0"}, {"UniqueId": "A.TuyChon", "IsRequired": False}, {"UniqueId": "SMAPI"}]),
    trang(31, "Vietnamese Food", "A.MonViet", ContentPackFor=NEN, UpdateKeys=["Nexus:31", "GitHub:Ai/Mon-Viet"]),
]
DU_LIEU[0]["Version"] = "4.5.2"
DU_LIEU[2]["Downloads"][0].update(FileName="CP 2.8.0.zip", SizeInBytes=9)
for i, b, s, ghi_chu in ((501, "3.0.0", "4.1.0", "Needs SMAPI 99.0 or later."), (502, "2.7.0", "4.1.0", "Old version for players on Android only.")):
    DU_LIEU[2]["Downloads"].append({"Id": i, "Type": "Main", "DisplayName": "CP " + b, "Description": ghi_chu, "Uploaded": "2026-02-01T00:00:00", "Version": b,
        "Mods": [{"Type": "Smapi", "Id": "Pathoschild.ContentPatcher", "Manifest": {"UniqueId": "Pathoschild.ContentPatcher", "Version": b, "MinimumApiVersion": s}}]})
DU_LIEU[1]["Downloads"][0]["Version"] = "4.3.2.5"


class KhoMod(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tam = tempfile.TemporaryDirectory()
        g = cls.tam.name
        for d in DU_LIEU:
            xay_kho.ghi(os.path.join(g, "dl/dataset/data", d["Site"], "0", "%d.json" % d["Id"]), d)
        for n in ("dl", "tt"):
            os.makedirs(os.path.join(g, n), exist_ok=True)
            with open(os.path.join(g, n, "LICENSE"), "w") as f:
                f.write("MIT")
        os.makedirs(os.path.join(g, "tt/data"))
        with open(os.path.join(g, "tt/data/mods.jsonc"), "w") as f:
            f.write('{ // chú thích\n "mods": [{"id": "A.Hong", "nexus": 26, "brokeIn": "Stardew Valley 1.6", "url": "http://x//y"},]}')
        with open(os.path.join(g, "tt/data/broken-content-packs.jsonc"), "w") as f:
            f.write('{"mods": []}')
        xay_kho.ghi(os.path.join(g, "kho/tieng-viet.json"), {"nexus-10": {"ten_vi": "Trại lớn", "mo_ta_vi": "Thêm trại."}})
        xay_kho.ghi(os.path.join(g, "kho/ghep-tay.json"), {"nexus-31": "mod"})
        for s, q in (("co-phep", "duoc_phep"), ("chua-phep", "chua_hoi")):
            xay_kho.ghi(os.path.join(g, "mods", s, "mod.json"), {"unique_id": "A.Ma" if q == "duoc_phep" else "A.Cu", "quyen": {"trang_thai": q}})
        xay_kho.ghi(os.path.join(g, "mods/co-phep/vi.json"), {"chao": "Chào", "trong": " "})
        xay_kho.ghi(os.path.join(g, "mods/chua-phep/vi.json"), {"chao": "Chào"})
        xay_kho.ghi(os.path.join(g, "kho/mod-nen.json"), {"goc": "https://vi.du/tep/"})
        xay_kho.ghi(os.path.join(g, "kho/mod-nen-tep.json"), [{"ma": "Pathoschild.ContentPatcher", "may": ["pc"], "sha256": "cd", "co": 1, "ban": "2.7.0", "giay_phep": "MIT"}])
        cls.ra = os.path.join(g, "ra")
        xay_kho.ghi(os.path.join(g, "gh.json"), {"khong_co": [], "mod": {
            "a.bigfarm": {"repo": "a/b", "url": "https://github.com/a/b/releases/download/1/x.zip", "sha256": "ab", "co": 1, "ban": "1.0.0", "smapi": "", "can": []},
            "a.ma": {"repo": "a/m", "url": "https://github.com/a/m/releases/download/1/x.zip", "sha256": "ab", "co": 1, "ban": "0.9.0", "smapi": "", "can": []}}})
        xay_kho.dung(argparse.Namespace(du_lieu=g + "/dl", tuong_thich=g + "/tt", ra=cls.ra, mods=g + "/mods", kho=g + "/kho", bao_cao=g + "/bc.md", toi_thieu=1, github=g + "/gh.json"))
        api = os.path.join(cls.ra, "api/v1")
        cls.ct, cls.id = {}, {}
        for n in os.listdir(api + "/trang"):
            cls.ct.update(xay_kho.doc(api + "/trang/" + n))
        for n in os.listdir(api + "/id"):
            cls.id.update(xay_kho.doc(api + "/id/" + n))
        cls.tai = {}
        for n in os.listdir(api + "/tai"):
            cls.tai.update(xay_kho.doc(api + "/tai/" + n))
        cls.vh, cls.ml, cls.tt, cls.link = (xay_kho.doc(api + "/" + n) for n in ("viet-hoa.json", "muc-luc.json", "tom-tat.json", "link.json"))

    @classmethod
    def tearDownClass(cls):
        cls.tam.cleanup()

    def test_ghep_ban_dich_theo_ten(self):
        self.assertIn("https://vi-du/Nexus/11", [b["link"] for b in self.ct["nexus-10"]["ban_dich"]])
        self.assertNotIn("nexus-11", self.ct)

    def test_ban_dich_khong_ro_goc_van_hien_rieng(self):
        self.assertEqual(self.ct["nexus-12"]["loai"], "ban_dich")   # chỉ có liên kết, tên không giống: không ghép bừa

    def test_bo_18_va_tieng_khac(self):
        self.assertNotIn("nexus-30", self.ct)
        self.assertNotIn("nexus-13", self.ct)
        self.assertNotIn("a.lon", self.id)

    def test_gop_trang_curseforge(self):
        self.assertNotIn("curseforge-100", self.ct)
        self.assertEqual(self.ct["nexus-10"]["noi_khac"][0]["noi"], "CurseForge")

    def test_bang_link(self):
        l = self.link
        self.assertEqual([l["curseforge/big-farm"], l["curseforge-100"], l["nexus-11"], l["github/ai/mon-viet"]], [["nexus-10"]] * 3 + [["nexus-31"]])
        self.assertFalse({"nexus-10", "nexus-30", "nexus-13"} & l.keys())     # có sẵn trong mục lục, 18+, bản dịch tiếng khác

    def test_nhan_android(self):
        mong = {20: "can_thu", 27: "chua_duoc", 21: "chua_duoc", 22: "can_thu", 23: "cu", 24: "co_tep", 25: "can_thu", 10: "de_chay"}
        self.assertEqual({k: self.ct["nexus-%d" % k]["android"] for k in mong}, mong)

    def test_mod_doi_smapi_moi_hon_ban_nexus(self):
        self.assertEqual([k for k in sorted(self.ct) if self.ct[k].get("android_can_smapi_moi")], ["nexus-20"])
        self.assertTrue(self.id["a.moi"]["android_can_smapi_moi"])

    def test_nhan_pc(self):
        self.assertEqual((self.ct["nexus-26"]["pc"], self.ct["nexus-23"]["pc"], self.ct["nexus-22"]["pc"]), ("loi", "cu", "chua_ro"))

    def test_mod_aowvn_chi_hien_khi_duoc_phep(self):
        self.assertEqual(self.ct["nexus-22"]["aowvn"]["slug"], "co-phep")
        self.assertNotIn("aowvn", self.ct["nexus-23"])

    def test_viet_hoa_va_id_theo_ma_mod(self):
        self.assertEqual(self.vh["a.bigfarm"]["ten_vi"], "Trại lớn")
        self.assertEqual(self.id["a.bigfarm"]["k"], "nexus-10")
        import hashlib
        n = hashlib.sha1(b"a.bigfarm").hexdigest()[:2]
        self.assertIn("a.bigfarm", xay_kho.doc(os.path.join(self.ra, "api/v1/id", n + ".json")))

    def test_ten_co_chu_vietnam_van_la_mod_thuong(self):
        self.assertEqual(self.ct["nexus-31"]["loai"], "goi")

    def test_muc_luc_va_tom_tat(self):
        self.assertEqual(len(self.ml["cot"]), len(self.ml["mod"][0]))
        self.assertEqual((self.tt["smapi_pc"], self.tt["smapi_android"], self.tt["phien_ban"]), ("4.5.2", "4.3.2.5", 1))

    def test_can_kem(self):
        self.assertEqual(self.ct["nexus-10"]["can"][0]["k"], "nexus-1915")

    def test_nguon_thieu_thi_dung(self):
        g = self.tam.name
        with self.assertRaises(SystemExit):
            xay_kho.dung(argparse.Namespace(du_lieu=g + "/dl", tuong_thich=g + "/tt", ra=g + "/x", mods=None, kho=g + "/kho", bao_cao=None, toi_thieu=999))
        self.assertFalse(os.path.exists(g + "/x"))


    def test_tieng_khac_viet_lien_bang_gach_duoi(self):
        self.assertNotIn("nexus-14", self.ct)

    def test_tai_chon_ban_chay_duoc(self):
        e = self.tai["pathoschild.contentpatcher"]
        self.assertEqual((e["tep"]["ban"], e["tep"]["ten"]), ("2.8.0", "CP 2.8.0.zip"))      # 3.0.0 đòi SMAPI 99
        self.assertEqual(e["tep_android"]["tep"], 502)                                        # tệp chỉ dành cho Android không đưa cho PC

    def test_tai_phu_thuoc(self):
        self.assertEqual(self.tai["a.cay"]["tep"]["can"], [["A.BigFarm", "1.0.0"]])
        self.assertEqual(self.tai["a.bigfarm"]["tep"]["can"], [["Pathoschild.ContentPatcher", "2.0.0"]])

    def test_tai_tu_dong_khong_lui_ban(self):
        self.assertEqual(self.tai["a.bigfarm"]["tu_dong"]["sha256"], "ab")
        self.assertNotIn("tu_dong", self.tai["a.ma"])

    def test_ban_viet_hoa_aowvn_dung_dau_va_co_tep(self):
        cot = self.ml["cot"].index("aowvn")
        self.assertEqual([m[0] for m in self.ml["mod"] if m[cot]], ["nexus-22"])
        e = self.tai["a.ma"]["aowvn"]
        with open(os.path.join(self.ra, "api/v1", e["tep"]), "rb") as f:
            b = f.read()
        self.assertEqual((json.loads(b), hashlib.sha256(b).hexdigest(), e["vao"], e["so_cau"]), ({"chao": "Chào"}, e["sha256"], "default.json", 1))
        self.assertNotIn("aowvn", self.tai["a.cu"])       # chưa được tác giả cho phép thì không phát
        self.assertFalse(os.path.exists(os.path.join(self.ra, "api/v1/aowvn/chua-phep.json")))

    def test_mod_nen_luu_san(self):
        e = self.tai["pathoschild.contentpatcher"]
        self.assertEqual(e["luu"]["url"], "https://vi.du/tep/cd.zip")
        self.assertNotIn("luu_android", e)
        self.assertEqual(xay_kho.mod_nen(HERE) == {}, not xay_kho.doc(os.path.join(HERE, "mod-nen.json"))["goc"])

    def test_mod_nen_that_khop_danh_sach(self):
        ds = {(m["ma"], m["ban"]): m for m in xay_kho.doc(os.path.join(HERE, "mod-nen.json"))["mod"]}
        tep = xay_kho.doc(os.path.join(HERE, "mod-nen-tep.json"))
        self.assertEqual(sorted(ds), sorted((t["ma"], t["ban"]) for t in tep))
        for t in tep:
            m = ds[t["ma"], t["ban"]]
            self.assertIn(m["giay_phep"], {"MIT", "GPL-3.0", "LGPL-3.0", "Apache-2.0"})
            self.assertTrue(t["nguon"].endswith(m["commit"]))

    def test_repo_chi_tin_trang_chu(self):
        chu = xay_kho.Trang(trang(1, "X", "A.X", UpdateKeys=["Nexus:1", "GitHub:chu/x@phu"]))
        gia = xay_kho.Trang(trang(2, "X fake", "A.X", UpdateKeys=["GitHub:ke-gian/x"]))
        self.assertEqual(xay_kho.tim_repo({"a.x": chu}, {chu.k, gia.k}, {}), [["chu/x", ["a.x"]]])
        self.assertEqual(xay_kho.tim_repo({"a.x": chu}, {chu.k}, {"a.x": {"github": "that/x"}}), [["that/x", ["a.x"]]])

    def test_doc_zip_github(self):
        b = io.BytesIO()
        with zipfile.ZipFile(b, "w") as z:
            z.writestr("X/manifest.json", '\ufeff{ // ghi chú\n"uniqueID": "A.X", "version": "1.2", "Dependencies": [{"UniqueID": "A.Y", "MinimumVersion": "2.0"}, {"UniqueID": "A.Z", "IsRequired": false},], }')
        e = github_tep.muc({"browser_download_url": "u"}, b.getvalue(), {"a.x", "a.khac"}, "chu/x")
        self.assertEqual(list(e), ["a.x"])
        self.assertEqual((e["a.x"]["can"], e["a.x"]["sha256"]), ([["A.Y", "2.0"]], hashlib.sha256(b.getvalue()).hexdigest()))
        self.assertEqual(github_tep.muc({"browser_download_url": "u"}, b"khong phai zip", {"a.x"}, "chu/x"), {})


class DuLieuThat(unittest.TestCase):
    def test_tep_viet_tay_dung_dang(self):
        v = xay_kho.doc(os.path.join(HERE, "tieng-viet.json"))
        for k, x in v.items():
            if k != "_ghi_chu":
                self.assertRegex(k, r"^(nexus|curseforge|moddrop)-\d+$")
                self.assertLessEqual(set(x), {"ten_vi", "mo_ta_vi", "ghi_chu_vi", "android"}, k)
        for k, x in xay_kho.doc(os.path.join(HERE, "ghep-tay.json")).items():
            if k != "_ghi_chu":
                self.assertRegex(x, r"^((nexus|curseforge|moddrop)-\d+|game|khong|mod|bo)$", k)


class DayLen(unittest.TestCase):
    """Wiki và kho mod cùng force-push một nhánh: bên này không được xóa phần của bên kia."""

    def test_hai_ben_khong_xoa_nhau(self):
        with tempfile.TemporaryDirectory() as g:
            repo = os.path.join(os.path.dirname(HERE))
            site, wiki, kho = g + "/site.git", g + "/dist", g + "/kho"
            subprocess.run(["git", "init", "-q", "--bare", "-b", "main", site], check=True)
            os.makedirs(wiki)
            os.makedirs(kho + "/api/v1")

            def viet(p, s):
                with open(p, "w") as f:
                    f.write(s)

            def chay(*a):
                return subprocess.run(list(a), check=True, capture_output=True, text=True, env=dict(os.environ, SITE_DOMAIN="vi.du")).stdout

            def xem(p):
                return subprocess.run(["git", "-C", site, "show", "main:" + p], capture_output=True, text=True).stdout
            viet(wiki + "/index.html", "wiki1")
            viet(wiki + "/cu.html", "x")
            viet(kho + "/api/v1/muc-luc.json", "kho1")
            deploy, day = repo + "/wiki/tools/site/deploy.sh", HERE + "/day_len.sh"
            chay(deploy, wiki, site)                 # lần đầu, repo trống
            chay(day, kho, site)
            self.assertEqual((xem("index.html"), xem("mod/api/v1/muc-luc.json"), xem("CNAME")), ("wiki1", "kho1", "vi.du\n"))
            viet(wiki + "/index.html", "wiki2")
            os.remove(wiki + "/cu.html")
            chay(deploy, wiki, site)                 # wiki đẩy lại: giữ kho, bỏ trang cũ
            self.assertEqual((xem("index.html"), xem("cu.html"), xem("mod/api/v1/muc-luc.json")), ("wiki2", "", "kho1"))
            truoc = chay("git", "-C", site, "rev-parse", "main")
            self.assertIn("không đổi", chay(day, kho, site))
            self.assertEqual(truoc, chay("git", "-C", site, "rev-parse", "main"))
            self.assertEqual(chay("git", "-C", site, "rev-list", "--count", "main").strip(), "1")


if __name__ == "__main__":
    unittest.main()
