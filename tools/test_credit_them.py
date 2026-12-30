"""Dòng ghi công thêm vào Credits: kiểm định chỉ chấp nhận dòng đã khai, bộ dựng Android và bộ dựng bốn máy đều đưa đủ dòng vào game."""
import io, json, os, sys, tempfile, unittest, zipfile
from unittest import mock

GOC = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [GOC, os.path.join(GOC, 'dung_ban')]
import build_apk_vi as B
import credit_them as C
import dung_ban as D

EN = ['[3]Translation:', 'Someone', '', '[link] https://x Site']
VI = ['[3]Dịch thuật:', 'Someone', 'DÒNG THỬ', '', '[link] https://x Trang']
TEP = 'assets/Content/Strings/credits.xnb'


def xnb(ds):
    rd = ['Microsoft.Xna.Framework.Content.ListReader`1[[System.String, mscorlib]]', B.SR]
    dau = B.w7(2) + b''.join(B.wstr(r) + b'\0' * 4 for r in rd) + B.w7(0)
    return B.xnb_pack(B.build(dau, 'list', 2, [[None, x] for x in ds]))


class Thu(unittest.TestCase):
    def setUp(self):
        t = tempfile.TemporaryDirectory(); self.addCleanup(t.cleanup); self.t = t.name
        os.makedirs(self.t + '/source/Strings'); self.ghi(VI)
        with zipfile.ZipFile(self.t + '/goc.apk', 'w') as z: z.writestr(TEP, xnb(EN))

    def ghi(self, ds):
        with open(self.t + '/source/Strings/credits.json', 'w', encoding='utf8') as f: json.dump(ds, f, ensure_ascii=False)

    def apk(self):
        with mock.patch('sys.stdout', io.StringIO()): B.main(self.t + '/source', self.t + '/goc.apk', self.t + '/ra.apk')
        with zipfile.ZipFile(self.t + '/ra.apk') as z: return [e[1] for e in B.parse(B.xnb_load(z.read(TEP))[1])[3]]

    def bon_may(self):
        with zipfile.ZipFile(self.t + '/goc.apk') as z: ra, bc = D.dich_chuoi(self.t + '/source', z)
        return ([e[1] for e in B.parse(ra['Strings/credits'])[3]] if ra else None), bc

    def test_du_dong_khi_da_khai(self):
        with mock.patch.object(C, 'DONG_THEM', ('DÒNG THỬ',)):
            self.assertEqual(self.apk(), VI)
            ds, bc = self.bon_may()
        self.assertEqual(ds, VI); self.assertEqual(bc['kieu_rieng_giu_nguyen'], [])

    def test_chua_khai_thi_bo_qua_nhu_cu(self):
        with mock.patch.object(C, 'DONG_THEM', ()):
            self.assertEqual(self.apk(), EN)
            ds, bc = self.bon_may()
        self.assertIsNone(ds); self.assertEqual(bc['kieu_rieng_giu_nguyen'], ['Strings/credits'])

    def test_lech_khac_van_la_loi(self):
        self.assertEqual(C.bo_dong_them(VI, ['DÒNG THỬ']), [VI[0], *VI[1:2], *VI[3:]])
        for j in (EN, VI + ['DÒNG THỬ']):
            with self.assertRaises(ValueError): C.bo_dong_them(j, ['DÒNG THỬ'])
        self.assertFalse(C.noi_cho_du('Strings/credits', [[None, x] for x in EN], VI + ['lạ'], ['DÒNG THỬ']))
        self.assertFalse(C.noi_cho_du('Strings/khac', [[None, x] for x in EN], VI, ['DÒNG THỬ']))

    def test_credits_that_khop_ban_goc(self):
        def doc(n):
            with open(os.path.join(os.path.dirname(GOC), 'source', 'Strings', n), encoding='utf-8-sig') as f: return json.load(f)
        vi, goc = C.bo_dong_them(doc('credits.json')), doc('credits.fr-FR.json')
        self.assertEqual(len(vi), len(goc))
        self.assertEqual([x for x in vi if x.startswith('[image]')], [x for x in goc if x.startswith('[image]')])


if __name__ == '__main__': unittest.main()
