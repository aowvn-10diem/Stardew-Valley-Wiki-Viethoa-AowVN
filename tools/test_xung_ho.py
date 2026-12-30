"""Thoại đổi xưng hô theo tim: đúng cú pháp $query, hai vế chỉ khác xưng hô, vế gốc cùng khung lệnh với tiếng Anh."""
import json, re, sys, unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent / "xung_ho"))
import theo_tim as t

MAU = re.compile(r"\$query PLAYER_HEARTS Current (\w+) (\d+)#([^|]*)\|([^|]*)", re.S)
LENH = re.compile(r"\$[a-z]\b|\$\d+\b|#")


class XungHo(unittest.TestCase):
    def test_cac_cau_boc(self):
        dem = 0
        for thu_muc in ("Dialogue", "Strings/schedules", "Data/Festivals", "Data/Events", "Strings", "Data"):
            for rel in t.viet(thu_muc):
                d = json.loads((t.SRC / rel).read_text(encoding="utf-8-sig"))
                en = json.loads((t.SRC / rel.replace(".json", ".es-ES.json")).read_text(encoding="utf-8-sig")) if d else {}
                for k, v in d.items() if isinstance(d, dict) else []:
                    if not isinstance(v, str) or "$query PLAYER_HEARTS" not in v:
                        continue
                    dem += 1
                    m = MAU.fullmatch(v)
                    self.assertTrue(m, (rel, k))
                    self.assertIn(m[1], t.NGUOI)
                    self.assertTrue(rel.endswith(f"/{m[1]}.json") or k.split("_")[0] == m[1], (rel, k))
                    self.assertEqual(m[3], t.sang_con(m[4]), (rel, k))
                    self.assertEqual(LENH.findall(m[3]), LENH.findall(m[4]), (rel, k))
                    self.assertEqual(m[4].count("#"), en[k].count("#"), (rel, k))
        self.assertGreater(dem, 300)

    def test_chay_lai_khong_doi(self):
        self.assertEqual(t.chay(False), {})


if __name__ == "__main__":
    unittest.main()
