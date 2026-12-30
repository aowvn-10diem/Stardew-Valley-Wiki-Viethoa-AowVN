#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AowVN.KhoMod
{
    public enum CachTai
    {
        TuDong,     // game tự tải
        BamTay,     // trang mod không cho công cụ tải thay: mở trang, người chơi bấm, game tự nhận tệp
        BatLai,     // đã cài nhưng đang tắt
        VietHoa,    // đã cài, chỉ thiếu bản việt hóa của AowVN hoặc đang có bản cũ
        KhongCo,    // kho không có mod này
        KhongChay,  // có nhưng không có bản nào chạy được trên máy này
    }

    public enum TrangThai { Cho, DangLam, Xong, Loi }

    public sealed class BuocTai
    {
        public string Ma = "", Ten = "", ToiThieu = "", CanBoi = "", Loi = "";
        public CachTai Cach;
        public MucTai? Muc;
        public TepTai? Tep;         // tệp game tự tải hoặc tệp người chơi phải bấm
        public DaCai? CoSan;
        public string GhiChu = "";     // lời nhắn thay cho dòng hướng dẫn thường, không phải lỗi
        public volatile TrangThai TrangThai;
        public double TienDo;

        public string TrangTai => this.Muc?.TrangTai ?? "";
        public bool Nhan(string ma) => ma.Equals(this.Ma, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Danh sách việc phải làm để một mod chạy được: chính nó và mọi mod nó cần, nhiều tầng.
    /// Bỏ mod đã cài đủ bản, bỏ mod nằm sẵn trong một tệp khác của danh sách, không lặp khi hai mod cần lẫn nhau.
    /// </summary>
    public sealed class KeHoach
    {
        private readonly Func<string, Task<MucTai?>> Tra;
        private readonly Func<Dictionary<string, DaCai>> Quet;
        private readonly string Smapi;
        private readonly List<BuocTai> Ds = new();

        public KeHoach(Func<string, Task<MucTai?>> tra, Func<Dictionary<string, DaCai>> quet, string smapi)
        {
            this.Tra = tra;
            this.Quet = quet;
            this.Smapi = smapi;
        }

        /// <summary>Bản chụp để giao diện đọc từ luồng khác. Mod nền đứng trước mod cần nó.</summary>
        public BuocTai[] Buoc { get; private set; } = Array.Empty<BuocTai>();

        public bool Xong => this.Buoc.Length > 0 && this.Buoc.All(b => b.TrangThai == TrangThai.Xong);

        /// <summary>Mod người chơi chọn: đã cài bản cũ thì nâng lên bản mới nhất chạy được.</summary>
        public async Task Chon(string ma)
        {
            MucTai? m = await this.Tra(ma).ConfigureAwait(false);
            string moi = m?.Tep is { } t && SoBan.So(t.Smapi, this.Smapi) <= 0 ? t.Ban : "";
            await this.Them(new[] { new CanMod(ma, moi) }).ConfigureAwait(false);
        }

        /// <summary>Thêm mod cần có và mọi thứ kéo theo. Gọi lại được khi tệp thật đòi thêm mod mà kho chưa ghi.</summary>
        public async Task Them(IEnumerable<CanMod> can, string canBoi = "")
        {
            Dictionary<string, DaCai> daCai = this.Quet();
            var daXet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hang = new Queue<(CanMod Can, string Boi)>(can.Select(c => (c, canBoi)));
            while (hang.Count > 0)
            {
                ((string ma, string toiThieu), string boi) = hang.Dequeue();
                BuocTai? cu = this.Ds.FirstOrDefault(b => b.Nhan(ma) || b.Tep?.CoMa.Contains(ma, StringComparer.OrdinalIgnoreCase) == true);
                if (cu != null)
                {
                    // đã có trong danh sách; hai mod đòi hai bản khác nhau thì giữ mức cao hơn
                    if (!cu.Nhan(ma) || SoBan.So(toiThieu, cu.ToiThieu) <= 0)
                        continue;
                    if (cu.TrangThai == TrangThai.Xong || cu.Tep == null || SoBan.So(cu.Tep.Ban, toiThieu) >= 0)
                    {
                        cu.ToiThieu = toiThieu;
                        continue;
                    }
                    this.Ds.Remove(cu);
                }
                daCai.TryGetValue(ma, out DaCai? co);
                bool duBan = co != null && SoBan.So(co.Ban, toiThieu) >= 0;
                MucTai? m = null;
                if (duBan && co!.Bat)
                {
                    // hỏi được kho thì mới biết có bản việt hóa mới; không hỏi được thì thôi, mod vẫn chạy
                    try { m = await this.Tra(ma).ConfigureAwait(false); } catch (Exception) when (co.VietHoa == "") { }
                    if (m?.VietHoa is { } v && !v.Sha256.Equals(co.VietHoa, StringComparison.OrdinalIgnoreCase) && cu == null)
                        this.Ds.Add(new BuocTai { Ma = ma, Ten = co.Ten, CanBoi = boi, CoSan = co, Muc = m, Cach = CachTai.VietHoa });
                    // mod này ổn, nhưng thứ nó cần có thể đang thiếu
                    if (daXet.Add(ma))
                        foreach (CanMod c in co.Can)
                            hang.Enqueue((c, co.Ten));
                    continue;
                }
                var b = new BuocTai { Ma = ma, Ten = ma, ToiThieu = toiThieu, CanBoi = boi, CoSan = co };
                this.Ds.Add(b);
                if (duBan)
                {
                    b.Cach = CachTai.BatLai;
                    b.Ten = co!.Ten;
                    foreach (CanMod c in co.Can)
                        hang.Enqueue((c, b.Ten));
                    continue;
                }
                m = await this.Tra(ma).ConfigureAwait(false);
                if (m == null)
                {
                    b.Cach = CachTai.KhongCo;
                    b.Loi = "Kho mod không có mod này. Hãy xem trang của mod cần nó để biết chỗ tải.";
                    b.TrangThai = TrangThai.Loi;
                    continue;
                }
                b.Muc = m;
                b.Ten = m.Ten;
                bool Dung(TepTai? t) => t != null && SoBan.So(t.Ban, toiThieu) >= 0 && SoBan.So(t.Smapi, this.Smapi) <= 0;
                if (m.TuDong.FirstOrDefault(Dung) is { } td) (b.Cach, b.Tep) = (CachTai.TuDong, td);
                else if (Dung(m.Tep)) (b.Cach, b.Tep) = (CachTai.BamTay, m.Tep);
                else
                {
                    b.Cach = CachTai.KhongChay;
                    b.Loi = toiThieu != "" ? $"Không có bản {toiThieu} trở lên chạy được với SMAPI {this.Smapi}." : $"Không có bản chạy được với SMAPI {this.Smapi}.";
                    b.TrangThai = TrangThai.Loi;
                    continue;
                }
                // mod đã có trong danh sách mà nằm sẵn trong tệp vừa chọn thì khỏi tải riêng
                this.Ds.RemoveAll(x => x != b && x.TrangThai == TrangThai.Cho && b.Tep!.CoMa.Contains(x.Ma, StringComparer.OrdinalIgnoreCase));
                foreach (CanMod c in b.Tep!.Can)
                    hang.Enqueue((c, b.Ten));
            }
            this.Buoc = this.Ds.AsEnumerable().Reverse().ToArray();
        }

        /// <summary>Các mod này vừa cài xong: bước nào cần chúng, đủ bản, thì coi như xong.</summary>
        public void DanhDau(DaCai[] mod)
        {
            foreach (BuocTai x in this.Buoc)
                if (mod.Any(m => x.Nhan(m.Ma) && SoBan.So(m.Ban, x.ToiThieu) >= 0))
                    (x.TrangThai, x.Loi) = (TrangThai.Xong, "");
        }

        /// <summary>Không tải tự động được nữa (mất mạng, tệp đổi): chuyển sang cách tự bấm nếu có.</summary>
        public static bool ChuyenSangBamTay(BuocTai b)
        {
            if (b.Muc?.Tep == null)
                return false;
            b.Tep = b.Muc.Tep;
            b.Cach = CachTai.BamTay;
            b.TrangThai = TrangThai.Cho;
            return true;
        }
    }
}
