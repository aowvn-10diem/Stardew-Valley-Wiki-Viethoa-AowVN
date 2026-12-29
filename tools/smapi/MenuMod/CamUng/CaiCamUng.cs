#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AowVN.MenuMod.CamUng
{
    /// <summary>
    /// Đọc và sửa tệp cài đặt cảm ứng của vỏ iOS (Documents/.garden/sdv_mobile_ctrl.cfg, mỗi dòng "tên=giá trị").
    /// Mod cảm ứng đọc lại tệp này khoảng mỗi giây nên đổi là có tác dụng ngay. Mod Garden cũng ghi vào đây, vì vậy chỉ sửa đúng dòng cần đổi.
    /// </summary>
    internal sealed class CaiCamUng
    {
        // số của từng kiểu do mod cảm ứng đặt (MobileControlMode)
        public const int DuNut = 0, CanAn = 1, CanHien = 2, Cham = 3, ChamVaCan = 4;
        private const string TepCai = "sdv_mobile_ctrl.cfg", TepXepNut = "sdv_mobile_edit.flag", TepDau = "aowvn-cam-ung";
        private readonly string ThuMuc;
        private string Tep => Path.Combine(this.ThuMuc, TepCai);

        public CaiCamUng(string taiLieu) => this.ThuMuc = Path.Combine(taiLieu, ".garden");

        private string[] Dong() => File.Exists(this.Tep) ? File.ReadAllLines(this.Tep) : Array.Empty<string>();
        private static string? Ten(string dong) => dong.IndexOf('=') is > 0 and var i ? dong[..i].Trim().ToLowerInvariant() : null;

        public string Lay(string ten, string macDinh) => this.Dong().LastOrDefault(d => Ten(d) == ten) is { } d ? d[(d.IndexOf('=') + 1)..].Trim() : macDinh;
        public bool Bat(string ten, bool macDinh) => this.Lay(ten, macDinh ? "1" : "0") is "1" or "true" or "True";
        /// <summary>Không có dòng này thì mod cảm ứng dùng cần ẩn.</summary>
        public int Kieu => int.TryParse(this.Lay("mode", ""), out int k) && k is >= 0 and <= 4 ? k : CanAn;

        public void Dat(params (string Ten, string GiaTri)[] doi)
        {
            var ra = new List<string>();
            var con = doi.ToDictionary(d => d.Ten, d => d.GiaTri);
            foreach (string d in this.Dong())
            {
                if (Ten(d) is not { } t || doi.All(x => x.Ten != t)) ra.Add(d);
                else if (con.Remove(t, out string? moi)) ra.Add(t + "=" + moi);
            }
            ra.AddRange(con.Select(x => x.Key + "=" + x.Value));
            Directory.CreateDirectory(this.ThuMuc);
            string tam = this.Tep + ".aowvn";
            File.WriteAllLines(tam, ra);
            File.Move(tam, this.Tep, true);
        }

        /// <summary>Kiểu có chạm để đi thì tự chọn dụng cụ khi chạm, như bản Android và như Mod Garden vẫn làm.</summary>
        public void DatKieu(int kieu) => this.Dat(("mode", kieu.ToString()), ("autotool2", kieu is Cham or ChamVaCan ? "1" : "0"));

        /// <summary>
        /// Vỏ iOS để mặc định là cần ẩn: màn hình không có nút nào và chạm vào đất không đi. Lần đầu có bản này thì đổi sang chạm để đi kèm cần và nút.
        /// Chỉ làm một lần và chỉ khi đang là cần ẩn, sau đó người chơi chọn gì thì giữ nấy.
        /// </summary>
        public bool DoiMacDinh()
        {
            string dau = Path.Combine(this.ThuMuc, TepDau);
            if (File.Exists(dau)) return false;
            bool doi = this.Kieu == CanAn;
            if (doi)
            {
                this.DatKieu(ChamVaCan);
                this.Dat(("pinchzoom", "1"));
            }
            Directory.CreateDirectory(this.ThuMuc);
            File.WriteAllText(dau, "1");
            return doi;
        }

        /// <summary>Mod cảm ứng thấy tệp này thì mở màn kéo thả nút, khi đang trong ván và không mở menu nào.</summary>
        public void XinXepNut()
        {
            Directory.CreateDirectory(this.ThuMuc);
            File.WriteAllText(Path.Combine(this.ThuMuc, TepXepNut), "1");
        }
    }
}
