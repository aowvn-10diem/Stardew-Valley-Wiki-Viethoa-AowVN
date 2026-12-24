import datetime, json, os, sys, unittest
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kiem_ban_moi import MOC_SWITCH, tim_tin

NAY = datetime.datetime(2027, 1, 10, tzinfo=datetime.timezone.utc)
MOI, CU = "Fri, 08 Jan 2027 00:00:00 +0000", "Wed, 08 Jan 2025 00:00:00 +0000"


def rss(tieu_de, ngay):
    return (f"<rss><channel><item><title>{tieu_de}</title><link>https://vi.du/a/</link>"
            f"<pubDate>{ngay}</pubDate></item></channel></rss>")


class T(unittest.TestCase):
    def bao_mot_lan(self, chu):
        tin, loi = tim_tin(chu, "", NAY)
        self.assertEqual((len(tin), loi), (1, []))
        self.assertEqual(tim_tin(chu, tin[0]["noi_dung"], NAY), ([], []))

    def test_switch_tieu_de_nhu_moc_thi_im(self):
        self.assertEqual(tim_tin({"switch": rss(MOC_SWITCH, CU)}, "", NAY), ([], []))

    def test_switch_tieu_de_doi_thi_bao_mot_lan(self):
        self.bao_mot_lan({"switch": rss("Stardew Valley (Switch): all the updates (latest: Ver. 1.7)", CU)})

    def test_blog(self):
        self.bao_mot_lan({"blog": rss("1.7 Update is out", MOI)})
        self.assertEqual(tim_tin({"blog": rss("1.7 Update is out", CU)}, "", NAY), ([], []))
        self.assertEqual(tim_tin({"blog": rss("Crochet Book", MOI)}, "", NAY), ([], []))

    def test_steam(self):
        self.bao_mot_lan({"steam": json.dumps({"appnews": {"newsitems": [
            {"title": "1.7 is here", "url": "https://vi.du/s", "date": NAY.timestamp() - 86400}]}})})

    def test_nguon_hong_van_giu_tin_nguon_khac(self):
        tin, loi = tim_tin({"switch": "<html>", "blog": rss("1.7 Update", MOI)}, "", NAY)
        self.assertEqual((len(tin), len(loi)), (1, 1))


if __name__ == "__main__":
    unittest.main()
