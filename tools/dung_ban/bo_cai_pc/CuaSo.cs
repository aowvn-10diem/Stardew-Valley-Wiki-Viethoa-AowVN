using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BoCaiPc
{
    class CuaSo : Form
    {
        static readonly Color Go = Color.FromArgb(91, 43, 42), Giay = Color.FromArgb(255, 241, 208), Cam = Color.FromArgb(220, 123, 5);
        readonly CheckedListBox ds = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false, HorizontalScrollbar = true, BorderStyle = BorderStyle.FixedSingle };
        readonly TextBox log = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        readonly ProgressBar thanh = new ProgressBar { Dock = DockStyle.Fill, Height = 18 };
        readonly Button nutCai, nutGo, nutThem, nutLog;
        readonly bool? lamLuon;
        bool ban;

        public CuaSo(List<string> thu, bool? lamLuon)
        {
            this.lamLuon = lamLuon;
            Text = "Stardew Valley Việt hóa AowVN"; Font = new Font("Segoe UI", 10f); BackColor = Giay;
            AutoScaleMode = AutoScaleMode.Font; ClientSize = new Size(760, 560); MinimumSize = new Size(640, 480); StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            Button Nut(string s, Color nen, Color chu) => new Button { Text = s, AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = nen, ForeColor = chu, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, 8, 0) };
            nutCai = Nut("Cài Việt hóa", Cam, Color.White); nutGo = Nut("Gỡ", Color.White, Go); nutThem = Nut("Chọn thư mục game...", Color.White, Go); nutLog = Nut("Mở nhật ký", Color.White, Go);
            nutCai.Font = new Font(Font, FontStyle.Bold);
            var hang = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 8, 0, 8) };
            hang.Controls.AddRange(new Control[] { nutCai, nutGo, nutThem, nutLog });
            var tua = new Label { Text = "Stardew Valley Việt hóa AowVN", Dock = DockStyle.Fill, AutoSize = true, Font = new Font("Segoe UI", 17f, FontStyle.Bold), ForeColor = Go };
            var phu = new Label { Text = "Dành cho game " + TimGame.BanHoTro + " trên Steam, GOG, Epic. Bản " + Program.Ban + ". Đánh dấu bản game muốn làm:", Dock = DockStyle.Fill, AutoSize = true, ForeColor = Go, Margin = new Padding(3, 0, 3, 8) };
            var b = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1 };
            b.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            int r = 0;
            foreach (var (c, cao) in new (Control, int)[] { (tua, 0), (phu, 0), (ds, 38), (hang, 0), (thanh, 0), (log, 62) })
            {
                b.RowStyles.Add(cao == 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, cao)); b.Controls.Add(c, 0, r++);
            }
            Controls.Add(b);

            nutCai.Click += (s, e) => Lam(true); nutGo.Click += (s, e) => Lam(false); nutThem.Click += (s, e) => Them();
            nutLog.Click += (s, e) => { try { Process.Start("notepad.exe", "\"" + Program.NhatKy + "\""); } catch (Exception x) { Ghi("Không mở được Notepad: " + x.Message); } };
            FormClosing += (s, e) => { if (ban) { e.Cancel = true; Ghi("Đang ghi tệp game, chờ xong rồi hãy đóng."); } };
            Shown += (s, e) =>
            {
                foreach (var g in TimGame.Tim(Ghi)) ThemGame(g);
                if (lamLuon != null) for (int i = 0; i < ds.Items.Count; i++) ds.SetItemChecked(i, false);
                foreach (var t in thu.Where(x => x != null)) ThemGame(TimGame.Xem(t, "Tự chọn"));
                if (ds.Items.Count == 0) Ghi("Chưa thấy game. Bấm \"Chọn thư mục game...\" rồi chỉ tới thư mục có Stardew Valley.exe.");
                if (lamLuon != null) Lam(lamLuon.Value);
            };
        }

        class Dong { public Game G; public override string ToString() => G + (G.LyDo != null ? "   [" + G.LyDo + "]" : G.DaCai ? "   [đã Việt hóa]" : "   [" + G.Ban + "]"); }

        void Ghi(string s) { Program.Ghi(s); if (InvokeRequired) BeginInvoke((Action)(() => log.AppendText(s + "\r\n"))); else log.AppendText(s + "\r\n"); }

        void ThemGame(Game g)
        {
            for (int i = 0; i < ds.Items.Count; i++)
                if (string.Equals(((Dong)ds.Items[i]).G.Duong, g.Duong, StringComparison.OrdinalIgnoreCase)) { ds.SetItemChecked(i, true); return; }
            ds.Items.Add(new Dong { G = g }, g.LyDo == null);
        }

        void Them()
        {
            using (var h = new OpenFileDialog { Title = "Chọn Stardew Valley.exe trong thư mục game", Filter = "Stardew Valley.exe|Stardew Valley.exe" })
                if (h.ShowDialog(this) == DialogResult.OK) ThemGame(TimGame.Xem(TimGame.Chuan(Path.GetDirectoryName(h.FileName)), "Tự chọn"));
        }

        async void Lam(bool cai)
        {
            var chon = ds.CheckedItems.Cast<Dong>().Select(d => d.G).ToList();
            if (chon.Count == 0) { Ghi("Chưa đánh dấu bản game nào."); return; }
            if (!Program.LaQuanTri && chon.Any(g => Directory.Exists(g.Duong) && !CaiDat.GhiDuoc(g.Duong)))
            {
                Ghi("Thư mục game cần quyền quản trị, đang xin Windows...");
                if (Program.XinQuyen(cai, chon.Select(g => g.Duong))) { Close(); return; }
                Ghi("Chưa được cấp quyền nên chưa làm gì."); return;
            }
            ban = true; foreach (var n in new[] { nutCai, nutGo, nutThem }) n.Enabled = false; ds.Enabled = false;
            int loi = 0;
            foreach (var g in chon)
            {
                thanh.Value = 0;
                if (await Task.Run(() => Program.Lam(cai, g.Duong, Ghi, x => BeginInvoke((Action)(() => thanh.Value = Math.Min(100, x))))) != null) loi++;
            }
            for (int i = 0; i < ds.Items.Count; i++) { var g = ((Dong)ds.Items[i]).G; bool c = ds.GetItemChecked(i); ds.Items[i] = new Dong { G = TimGame.Xem(g.Duong, g.Nguon) }; ds.SetItemChecked(i, c); }
            ban = false; foreach (var n in new[] { nutCai, nutGo, nutThem }) n.Enabled = true; ds.Enabled = true;
            Ghi(loi > 0 ? "Có " + loi + " thư mục chưa xong, xem dòng LỖI ở trên. Bấm \"Mở nhật ký\" rồi gửi tệp đó cho AowVN."
                : cai ? "Mở game như bình thường. Cửa sổ đen của SMAPI tự thu xuống thanh tác vụ, đừng đóng nó. Nút MOD ở góc màn hình chính." : "Đã gỡ.");
        }
    }
}
