#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AowVN.MenuMod.Wiki
{
    /// <summary>Phần đọc một trang wiki: chữ, bảng, hình của game, liên kết bấm được, lùi về trang trước.</summary>
    internal sealed partial class MenuWiki
    {
        private static readonly Color MauLien = new(143, 59, 18);
        private static int Nac => (Game1.smallFont.LineSpacing + 6) / 2;      // nửa dòng chữ, để cuộn mịn hơn

        private TrangWiki? TrangDang;
        private string[] ChuBai = Array.Empty<string>();
        private XepTrang? Bai;
        private int RongBai;
        private Dictionary<int, List<DongDoc>> TheoNac = new();
        private readonly Stack<(TrangWiki Trang, int Dau)> DaQua = new();
        private int DauDoc;
        private bool MoThang;           // mở thẳng một trang từ túi đồ, cửa hàng: đọc xong là đóng, về lại menu đó
        private DongDoc? DongSang;      // dòng có chữ vừa tìm

        private void MoTrang(TrangWiki t, string neo = "", string doan = "", int dau = -1)
        {
            if (this.Kho is not { } kho) return;
            try { this.ChuBai = kho.NoiDung(t).Append("pNguồn: Stardew Valley Wiki tiếng Việt, sv.aow.vn. Bài viết theo giấy phép CC BY-NC-SA 3.0.").Select(DocDuoc).ToArray(); }
            catch (Exception e)
            {
                WikiTrongGame.NhatKy("Không đọc được trang wiki " + t.Khoa + ": " + e);
                this.Nhac = "Không mở được trang này.";
                Game1.playSound("cancel");
                return;
            }
            this.OTim.Bo();
            (this.TrangDang, this.Bai, this.DongSang) = (t, null, null);
            WikiTrongGame.DaDoc(t);
            this.Sang(Che.Doc, 0);
            if (dau >= 0) this.DenDong(dau, tieng: false);
            else if (neo != "") this.DenDong(this.Bai!.CuaNeo(DocDuoc(neo)), tieng: false);
            else if (doan != "" && this.TimDoan(doan) is { } d) { this.DongSang = d; this.DenDong(d.Y - 2, tieng: false); }
        }

        /// <summary>Quay lại trang trước, hết thì về danh sách. False khi không còn gì để lùi (mở thẳng từ túi đồ).</summary>
        private bool TrangTruoc()
        {
            if (this.DaQua.TryPop(out var t)) { this.MoTrang(t.Trang, dau: t.Dau); return true; }
            if (this.MoThang) return false;
            this.Sang(Che.Tim, this.DauTim);
            return true;
        }

        private void MoLien(string lien)
        {
            string[] o = lien.Split('#', 2);
            if (this.Kho?.Theo(o[0]) is not { } t) { this.Nhac = "Trang này không có trong gói wiki."; return; }
            if (t == this.TrangDang) { this.DenDong(o.Length > 1 ? this.Bai!.CuaNeo(o[1]) : 0, tieng: false); return; }
            this.DaQua.Push((this.TrangDang!, this.Dau));
            this.MoTrang(t, o.Length > 1 ? o[1] : "");
        }

        // ===== Xếp chữ =====

        private static readonly Dictionary<char, string> Thay = new()
        {
            ['–'] = "-", ['—'] = "-", ['−'] = "-", ['‑'] = "-", ['“'] = "\"", ['”'] = "\"", ['„'] = "\"", ['‘'] = "'", ['’'] = "'", ['…'] = "...", ['≈'] = "~", ['≥'] = ">=", ['≤'] = "<=", ['×'] = "x", ['÷'] = "/", ['•'] = "-", ['→'] = ">", ['½'] = "1/2", ['¼'] = "1/4", ['¾'] = "3/4", ['✓'] = "có", ['✔'] = "có", ['✗'] = "không", ['✘'] = "không", ['°'] = " độ", ['\u00a0'] = " ",
        };

        /// <summary>Trong phông của game ba dấu này là hình ngôi sao, tim, mũi tên; dấu thật nằm ở mã khác (tools/apk_font/ttf_font.py). Mod thay phông thì có thể không có.</summary>
        private static readonly (char Hinh, char Dau)[] DauToan = { ('=', '＝'), ('<', '＜'), ('>', '＞') };

        /// <summary>Đổi các ký tự phông của game không có sang chữ gần nghĩa, còn lại thì bỏ. Mã điều khiển của gói wiki giữ nguyên.</summary>
        private static string DocDuoc(string s)
        {
            bool Co(char c) => c < ' ' || Game1.smallFont.Characters.Contains(c) && Game1.dialogueFont.Characters.Contains(c);
            if (!s.All(Co)) s = string.Concat(s.Select(c => Co(c) ? c.ToString() : Thay.TryGetValue(c, out string? t) && t.All(Co) ? t : ""));
            foreach (var (hinh, dau) in DauToan)
                if (Co(dau)) s = s.Replace(hinh, dau);
            return s;
        }

        private static SpriteFont Phong(KieuDong k) => k == KieuDong.Tieu1 ? Game1.dialogueFont : Game1.smallFont;

        private void XepBai()
        {
            if (this.TrangDang == null || this.Dang == Che.Tim) return;
            int rong = this.Giua(28).Width;
            if (this.Bai != null && this.RongBai == rong) return;
            // xoay màn hình: giữ đúng đoạn đang đọc
            MucDoc? muc = this.Bai?.Muc.LastOrDefault(m => m.Y <= this.Dau);
            int thu = muc == null ? -1 : this.Bai!.Muc.IndexOf(muc);
            this.RongBai = rong;
            this.Bai = new XepTrang(this.ChuBai, rong, (k, s) => Phong(k).MeasureString(s).X, HinhWiki.Co);
            this.TheoNac = this.Bai.Dong.GroupBy(d => d.Y).ToDictionary(g => g.Key, g => g.ToList());
            if (thu >= 0) this.Dau = this.Bai.Muc[thu].Y;
        }

        /// <summary>Dòng đầu tiên có cụm từ đang tìm (chữ không dấu), các từ rời cách nhau bằng dấu |.</summary>
        private DongDoc? TimDoan(string doan)
        {
            string[] tu = doan.Split('|');
            DongDoc? tot = null;
            int nhieu = 0;
            foreach (DongDoc d in this.Bai!.Dong)
            {
                string s = " " + KhoMod.Kho.BoDau(string.Join(' ', d.Manh.Where(m => !m.LaHinh).Select(m => m.Chu)));
                int n = tu.Count(t => s.Contains(" " + t, StringComparison.Ordinal));
                if (n > nhieu) (tot, nhieu) = (d, n);
                if (nhieu == tu.Length) break;
            }
            // cụm từ bị ngắt giữa hai dòng: tìm theo từ đầu
            return tot ?? (doan.Contains(' ') ? this.TimDoan(doan.Replace(' ', '|')) : null);
        }

        // ===== Vẽ =====

        private void VeDauBai(SpriteBatch b)
        {
            if (this.TrangDang is not { } t || this.Bai is not { } bai) return;
            int x = this.xPositionOnScreen + 28, y = this.yPositionOnScreen + 16;
            if (!HinhWiki.Ve(b, t.En, new Rectangle(x, y, 64, 64))) GiaoDien.Do(b, SachWiki, x, y);
            int rong = this.width - 56 - 80;
            string ten = GiaoDien.Cat(Game1.dialogueFont, t.Ten, rong);
            Utility.drawTextWithShadow(b, ten, Game1.dialogueFont, new Vector2(x + 80, y + 8), Game1.textColor);
            int con = rong - (int)Game1.dialogueFont.MeasureString(ten).X - 20;
            if (t.En != t.Ten && con > 80) GiaoDien.Chu(b, GiaoDien.Cat(t.En, con), x + 80 + rong - con, y + 20, Game1.textColor * 0.5f);
            if (this.Dang != Che.Doc) return;

            Rectangle v = this.VungDs;
            int cuoi = this.Dau + this.SoDong;
            foreach (NenDoc n in bai.Nen)
            {
                int tu = Math.Max(n.Y, this.Dau), den = Math.Min(n.Y + n.Cao, cuoi);
                if (den <= tu) continue;
                Rectangle r = new(v.X + n.X, v.Y + (tu - this.Dau) * Nac, n.Rong, (den - tu) * Nac);
                switch (n.Loai)
                {
                    case 0: b.Draw(Game1.staminaRect, r, new Color(120, 60, 10) * 0.10f); break;
                    case 1: b.Draw(Game1.staminaRect, r, new Color(120, 60, 10) * 0.26f); break;
                    case 2: b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, r.Width, 3), new Color(120, 60, 10) * 0.55f); break;
                    case 3: b.Draw(Game1.staminaRect, r, new Color(120, 60, 10) * 0.45f); break;
                    case 4: b.Draw(Game1.staminaRect, new Rectangle(r.X, v.Y + (n.Y - this.Dau) * Nac + Nac - 4, 8, 8), n.Y >= this.Dau && n.Y + n.Cao <= cuoi ? Game1.textColor * 0.7f : Color.Transparent); break;
                    case 5: b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, r.Width, 1), new Color(120, 60, 10) * 0.35f); break;
                }
            }
            // hình lớn cao nhiều nấc: vẽ cả khi mới lộ một phần
            foreach (DongDoc d in bai.Dong)
                if (d.Cao > 3 && d.Y < cuoi && d.Y + d.Cao > this.Dau)
                    foreach (ManhDoc m in d.Manh)
                        if (m.LaHinh) HinhWiki.Ve(b, m.Chu, new Rectangle(v.X + m.X, v.Y + (d.Y - this.Dau) * Nac, m.Rong, d.Cao * Nac), khung: new Rectangle(v.X, v.Y, v.Width, this.SoDong * Nac));
            if (this.DongSang is { } s && s.Y >= this.Dau && s.Y + s.Cao <= cuoi) b.Draw(Game1.staminaRect, new Rectangle(v.X, v.Y + (s.Y - this.Dau) * Nac, v.Width, s.Cao * Nac), Color.Yellow * 0.35f);
        }

        /// <summary>Vẽ các dòng bắt đầu ở nấc này. Dòng chỉ lộ một nửa ở mép dưới thì để lần cuộn sau.</summary>
        private void VeNac(SpriteBatch b, int nac)
        {
            if (!this.TheoNac.TryGetValue(nac, out List<DongDoc>? ds)) return;
            Rectangle v = this.VungDs;
            Point chuot = new(Game1.getMouseX(), Game1.getMouseY());
            foreach (DongDoc d in ds)
            {
                if (d.Y + d.Cao > this.Dau + this.SoDong) continue;
                int y = v.Y + (d.Y - this.Dau) * Nac, cao = d.Cao * Nac;
                SpriteFont f = Phong(d.Kieu);
                foreach (ManhDoc m in d.Manh)
                {
                    int x = v.X + m.X;
                    if (m.LaHinh && (d.Cao > 3 || m.Chu == XepTrang.Trong)) continue;
                    if (m.LaHinh) { HinhWiki.Ve(b, m.Chu, new Rectangle(x, y + (cao - XepTrang.CoHinh) / 2, XepTrang.CoHinh, XepTrang.CoHinh)); continue; }
                    bool tren = m.Lien != null && this.OCuaManh(d, m).Contains(chuot);
                    Color mau = m.Lien != null ? (tren ? Color.OrangeRed : MauLien) : d.Kieu == KieuDong.Phu ? GiaoDien.ChuPhu : Game1.textColor;
                    int chuY = y + (cao - f.LineSpacing) / 2 + 2;
                    if (d.Kieu is KieuDong.Nhan or KieuDong.Tieu2 or KieuDong.Tieu1) Utility.drawTextWithShadow(b, m.Chu, f, new Vector2(x, chuY), mau);
                    else b.DrawString(f, m.Chu, new Vector2(x, chuY), mau);
                    if (m.Lien != null) b.Draw(Game1.staminaRect, new Rectangle(x, y + cao - 5, m.Rong, 2), mau * 0.6f);
                }
            }
        }

        // ===== Liên kết =====

        private Rectangle OCuaManh(DongDoc d, ManhDoc m)
        {
            Rectangle v = this.VungDs;
            return new(v.X + m.X, v.Y + (d.Y - this.Dau) * Nac, m.Rong, d.Cao * Nac);
        }

        private IEnumerable<(Rectangle O, string Lien)> LienHien()
        {
            for (int n = this.Dau; n < this.Dau + this.SoDong; n++)
                if (this.TheoNac.TryGetValue(n, out List<DongDoc>? ds))
                    foreach (DongDoc d in ds)
                        if (d.Y + d.Cao <= this.Dau + this.SoDong)
                            foreach (ManhDoc m in d.Manh)
                                if (m.Lien != null) yield return (this.OCuaManh(d, m), m.Lien);
        }

        private IEnumerable<Rectangle> OLien() => this.LienHien().Select(l => l.O);

        /// <summary>Liên kết ở điểm này. Ngón tay to hơn chữ nên lệch vài điểm vẫn nhận, lấy cái gần nhất.</summary>
        private string? LienTai(int x, int y)
        {
            const int noi = 10;
            string? gan = null;
            int nho = int.MaxValue;
            foreach (var (o, lien) in this.LienHien())
            {
                int dx = Math.Max(0, Math.Max(o.X - x, x - o.Right)), dy = Math.Max(0, Math.Max(o.Y - y, y - o.Bottom));
                if (dx <= noi && dy <= noi && dx + dy < nho) (gan, nho) = (lien, dx + dy);
            }
            return gan;
        }
    }
}
