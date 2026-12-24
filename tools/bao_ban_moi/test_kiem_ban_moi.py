import datetime, os, sys, unittest
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kiem_ban_moi import ban_switch, tim_tin

NAY = datetime.datetime(2027, 1, 10, tzinfo=datetime.timezone.utc)
WIKI = """==[[File:PS4 logo.png|44px]] PlayStation 4==
===1.9.9===
==[[File:Switch logo.png|44px]] Nintendo Switch==
===%s===
===1.6.9===
==Xbox One==
===2.0===
"""
FEED = """<rss><channel>
<item><title>%s</title><link>https://www.stardewvalley.net/a/</link><pubDate>%s</pubDate></item>
</channel></rss>"""
BAI_THUONG = FEED % ("Crochet Book", "Fri, 08 Jan 2027 00:00:00 +0000")


class T(unittest.TestCase):
    def test_chi_lay_muc_switch_va_so_sanh_theo_so(self):
        self.assertEqual(ban_switch(WIKI % "1.6.15.13"), ["1.6.15.13", "1.6.9"])

    def test_ban_dang_co_thi_im(self):
        self.assertEqual(tim_tin(WIKI % "1.6.15.13", BAI_THUONG, "", NAY), ([], []))

    def test_ban_moi_bao_mot_lan(self):
        tin, _ = tim_tin(WIKI % "1.7.0", BAI_THUONG, "", NAY)
        self.assertEqual([t["tieu_de"] for t in tin], ["[Bản mới] Stardew Valley Switch 1.7.0"])
        self.assertEqual(tim_tin(WIKI % "1.7.0", BAI_THUONG, tin[0]["noi_dung"], NAY)[0], [])

    def test_bai_blog(self):
        moi = FEED % ("1.7 Update for Switch", "Fri, 08 Jan 2027 00:00:00 +0000")
        cu = FEED % ("1.7 Update for Switch", "Fri, 08 Jan 2026 00:00:00 +0000")
        tin, _ = tim_tin(None, moi, "", NAY)
        self.assertEqual(len(tin), 1)
        self.assertEqual(tim_tin(None, moi, tin[0]["noi_dung"], NAY)[0], [])
        self.assertEqual(tim_tin(None, cu, "", NAY)[0], [])

    def test_trang_doi_cau_truc_thi_bao_loi(self):
        self.assertTrue(tim_tin("== Khác ==", BAI_THUONG, "", NAY)[1])


if __name__ == "__main__":
    unittest.main()
