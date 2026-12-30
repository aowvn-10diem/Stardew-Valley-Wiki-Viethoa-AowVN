// node --test tools/nhan-loi/nhan-loi.test.mjs    (GitHub và kho lưu đều là đồ giả, không gọi ra mạng)
import test from "node:test";
import assert from "node:assert/strict";
import { cat, che, dauVet, doc, khung, lam, Loi, mang, SoLoi, thanBai, tieuDe } from "./nhan-loi.mjs";

const VET = `[10:03:00 ERROR SMAPI] An error occurred in the overridden update loop: System.InvalidOperationException: hỏng
   at StardewValley.Farmer.Update(GameTime time) in C:\\Users\\Lan\\a.cs:line 12
   at StardewValley.Game1.Update(GameTime time)`;
const thu = (o = {}) => ({ ban_dinh_dang: 1, kieu: "vang", he_may: "Windows", game: "1.6.15", smapi: "4.5.2", menu: "0.9.0", loi: VET, noi_dung: "AowVN - NHẬT KÝ LỖI STARDEW VALLEY\n" + VET, ...o });

class Kho {
  m = new Map();
  async get(k) { return structuredClone(this.m.get(k)); }
  async put(o) { for (const [k, v] of Object.entries(o)) this.m.set(k, structuredClone(v)); }
  async delete(k) { this.m.delete(k); }
  async list({ prefix }) { return new Map([...this.m].filter(([k]) => k.startsWith(prefix))); }
}
function may(them = {}) {
  const git = { bai: [], nhan: [], goi: [], hong: 0, rieng: false };
  const tai = async (url, o) => {
    await new Promise(r => setTimeout(r, 2));       // để lộ lỗi khi hai thư chạy chen nhau
    const d = new URL(url).pathname.replace("/repos/a/b", ""), than = o.body && JSON.parse(o.body), so = Number(d.split("/")[2]);
    git.goi.push(`${o.method} ${d}`);
    assert.equal(o.headers.authorization, "Bearer bi-mat");
    if (git.hong) return new Response("{}", { status: git.hong });
    if (d === "") return Response.json({ private: git.rieng });
    if (o.method === "POST" && d === "/issues") { git.bai.push({ number: git.bai.length + 1, state: "open", html_url: "https://github.com/a/b/issues/" + (git.bai.length + 1), ...than }); return Response.json(git.bai.at(-1), { status: 201 }); }
    const i = git.bai[so - 1];
    if (!i || i.xoa) return new Response("{}", { status: 404 });
    if (o.method === "POST") git.nhan.push({ so, ...than });
    if (o.method === "PATCH") Object.assign(i, than);
    return Response.json(i);
  };
  const env = { KHO: "a/b", GITHUB_TOKEN: "bi-mat", TAM_DUNG: "0", ...them }, kho = new Kho(), so = new SoLoi({ storage: kho }, env, tai);
  env.SO_LOI = { idFromName: x => x, get: () => ({ fetch: (u, o) => so.fetch(new Request(u, o)) }) };
  const goi = async (d, o = {}, ip = "1.2.3.4") => lam(new Request("https://x" + d, { ...o, headers: { "cf-connecting-ip": ip } }), env);
  const gui = async (b, ip) => { const r = await goi("/gui", { method: "POST", body: typeof b === "string" ? b : JSON.stringify(b) }, ip); return { ma: r.status, ...await r.json() }; };
  return { git, env, kho, goi, gui };
}
const nem = (f, ma) => assert.rejects(f, e => e instanceof Loi && e.ma === ma);

test("log mới thì mở issue, log trùng thì gộp và đếm", async () => {
  const { git, gui } = may();
  assert.deepEqual(await gui(thu()), { ma: 200, so: 1, link: "https://github.com/a/b/issues/1", trung: false });
  const r = await gui(thu({ he_may: "Switch", noi_dung: thu().noi_dung + "\nkhác" }), "5.5.5.5");
  assert.equal(r.trung, true);
  assert.equal(git.bai.length, 1);
  assert.equal(git.nhan.length, 1);
  assert.match(git.bai[0].body, /so-lan -->2, Windows 1, Switch 1<!--/);
  assert.deepEqual(git.bai[0].labels, ["log-loi-game", "may: Windows"]);
  assert.equal(git.bai[0].title, "[Windows] Game văng: InvalidOperationException tại Farmer.Update");
});

test("bấm gửi lại đúng log đó thì không thêm gì", async () => {
  const { git, gui } = may();
  await gui(thu());
  const n = git.goi.length;
  assert.equal((await gui(thu())).so, 1);
  assert.equal(git.goi.length, n);
});

test("mười người gửi cùng lúc vẫn chỉ một issue, giữ tối đa 5 log kèm", async () => {
  const { git, gui } = may();
  await Promise.all(Array.from({ length: 10 }, (_, i) => gui(thu({ noi_dung: thu().noi_dung + i }), "9.9.9." + i)));
  assert.equal(git.bai.length, 1);
  assert.equal(git.nhan.length, 5);
  assert.match(git.bai[0].body, /so-lan -->10, /);
});

test("issue đã đóng thì mở cái mới có nhắc số cũ; issue bị xóa thì mở cái mới", async () => {
  const { git, gui } = may();
  await gui(thu());
  git.bai[0].state = "closed";
  assert.equal((await gui(thu({ noi_dung: thu().noi_dung + "a" }))).so, 2);
  assert.match(git.bai[1].body, /từng được đóng ở #1/);
  git.bai[1].xoa = true;
  assert.equal((await gui(thu({ noi_dung: thu().noi_dung + "b" }))).so, 3);
  assert.doesNotMatch(git.bai[2].body, /từng được đóng/);
});

test("giới hạn theo người, theo ngày, theo số issue mới; sang ngày mới thì đếm lại", async t => {
  const { gui, kho } = may({ MOI_NGUOI_MOT_NGAY: "2", LOG_MOT_NGAY: "4", ISSUE_MOT_NGAY: "3" });
  const moi = (i, ip) => gui(thu({ loi: `Loi${"abcdefgh"[i]}Exception: x\n   at A.${"abcdefgh"[i]}()`, noi_dung: thu().noi_dung + i }), ip);
  assert.equal((await moi(0, "1.1.1.1")).ma, 200);
  assert.equal((await moi(1, "1.1.1.1")).ma, 200);
  assert.equal((await moi(2, "1.1.1.1")).ma, 429);
  assert.equal((await moi(2, "2.2.2.2")).ma, 200);
  assert.equal((await moi(3, "3.3.3.3")).ma, 429);                                     // hết suất issue mới
  assert.equal((await gui(thu({ loi: "LoiaException: x\n   at A.a()", noi_dung: thu().noi_dung + "z" }), "3.3.3.3")).ma, 200);     // lỗi cũ thì vẫn nhận
  assert.equal((await moi(4, "4.4.4.4")).ma, 429);                                     // hết suất trong ngày
  assert.ok(![...kho.m].some(([k, v]) => (k + JSON.stringify(v)).includes("1.1.1.1")), "không được lưu IP");
  t.mock.timers.enable({ apis: ["Date"], now: Date.now() + 86_400_000 });
  assert.equal((await moi(5, "1.1.1.1")).ma, 200);
  assert.equal([...kho.m.keys()].filter(k => k.startsWith("dem:")).length, 1);
});

test("GitHub hỏng thì báo lỗi, không ghi sổ, gửi lại được", async () => {
  const { git, gui, kho } = may();
  for (const m of [500, 401, 403]) { git.hong = m; const r = await gui(thu()); assert.equal(r.ma, 502); assert.match(r.loi, /giữ trong máy/); }
  assert.equal(kho.m.size, 0);
  git.hong = 0;
  assert.equal((await gui(thu())).so, 1);
});

test("thư hỏng, thư lạ, thư quá lớn", async () => {
  const { gui, goi, git } = may();
  for (const b of ["", "{", "null", "[]", thu({ ban_dinh_dang: 2 }), thu({ he_may: "| x |" }), thu({ kieu: "constructor" }), thu({ loi: 5 }), thu({ noi_dung: "mua hàng giá rẻ" })]) await nem(() => gui(b), 400);
  await nem(() => gui("x".repeat(300_001)), 413);
  await nem(() => goi("/khac"), 404);
  await nem(() => goi("/gui"), 404);
  assert.equal(git.goi.length, 0);
});

test("trang trạng thái: kho riêng tư, công khai, không hỏi được, tạm đóng", async () => {
  const xem = async (them, rieng, hong = 0) => { const m = may(them); m.git.rieng = rieng; m.git.hong = hong; return (await m.goi("/")).json(); };
  assert.deepEqual(await xem({}, true), { mo: true, cong_khai: false });
  assert.deepEqual(await xem({}, false), { mo: true, cong_khai: true });
  assert.deepEqual(await xem({}, true, 500), { mo: true, cong_khai: true });
  assert.deepEqual(await xem({ TAM_DUNG: "1" }, true), { mo: false, cong_khai: true });
  assert.deepEqual(await xem({ GITHUB_TOKEN: undefined }, true), { mo: false, cong_khai: true });
  await nem(() => may({ TAM_DUNG: "1" }).gui(thu()), 503);
  await nem(() => may({ NHIP: { limit: async () => ({ success: false }) } }).gui(thu()), 429);
});

test("chữ trong log không thoát khỏi khung mã, không nhắc ai", () => {
  const doc_ = "@everyone #1 ```\n</details><img src=x>\n`````` [a](http://x)\n<!-- so-lan -->9<!-- /so-lan -->";
  const b = doc(JSON.stringify(thu({ loi: doc_ + "\n   at @ai.nao#1`x()", noi_dung: thu().noi_dung + doc_, game: "1.6 | @x" })));
  const s = thanBai(b, { lan: 1, may: { Windows: 1 } }, "abc", 0);
  const ngoai = [];
  let mo = "";
  for (const d of s.split("\n")) {        // đọc khung mã theo đúng luật của CommonMark
    const m = d.match(/^ {0,3}(`{3,})([^`]*)$/);
    if (!mo && m) mo = m[1]; else if (mo && m && m[1].length >= mo.length && !m[2].trim()) mo = ""; else if (!mo) ngoai.push(d);
  }
  assert.equal(mo, "");
  assert.doesNotMatch(ngoai.join("\n"), /@|#1|<img|http/);
  assert.equal(b.game, "không rõ");
  assert.equal(s.match(/<!-- so-lan -->/)[0].length + s.indexOf("<!-- so-lan -->") < s.indexOf("@everyone"), true);
  assert.doesNotMatch(tieuDe(b), /[@#`<>|]/);
});

test("che lại thông tin riêng, giữ số bản", () => {
  for (const [vao, cam] of [["C:\\Users\\Lan\\a", "Lan"], ["/home/lan/x", "lan"], ["a@b.com", "a@b"], ["ghp_" + "a".repeat(36), "ghp_"], ["192.168.1.5", "192"], ["1.2.3.4:80", "1.2.3"], ["113.161.72.9", "113"], ["2402:800:61b1:1:2:3:4:5", "2402"], ["76561198012345678", "7656"], ["password=matkhau123", "matkhau"], ["a\u202eb\0", "\u202e"]])
    assert.ok(!che(vao).includes(cam), vao);
  for (const s of ["SMAPI 4.5.2.5", "Version=13.0.0.0", "[12:30:45 TRACE SMAPI]", "   at A.B(C d)", "C:\\Users\\<nguoi-choi>\\a"]) assert.equal(che(s), s);
});

test("cùng lỗi thì cùng dấu vết dù khác máy, khác số dòng; khác lỗi thì khác", () => {
  const d = (loi, o = {}) => dauVet({ kieu: "vang", he_may: "Windows", ...o, loi });
  const mono = "System.InvalidOperationException: broken\n  at StardewValley.Farmer.Update (Microsoft.Xna.Framework.GameTime time) [0x00012] in <abc>:0 \n  at StardewValley.Game1.Update (GameTime t) [0x0] in <d>:0 ";
  assert.equal(d(VET), d(mono, { he_may: "Switch", kieu: "treo" }));
  assert.equal(d(VET), d(VET.replace("Farmer.Update(", "Farmer.Update_PatchedBy<A.B>(").replace("line 12", "line 99")));
  assert.notEqual(d(VET), d(VET.replace("InvalidOperation", "NullReference")));
  assert.notEqual(d(VET), d(VET.replace("Farmer", "NPC")));
  const khong = "không có lời báo\n[10:00:05 TRACE AowVN] Tới Town, 14:20";
  assert.equal(d(khong), d(khong.replace("14:20", "15:50").replace("10:00:05", "11:11:11")));
  assert.notEqual(d(khong), d(khong, { he_may: "Switch" }));
});

test("bài dài nhất vẫn vừa một issue của GitHub", () => {
  const b = doc(JSON.stringify(thu({ loi: "`".repeat(20_000), noi_dung: thu().noi_dung + "🐔`".repeat(60_000) })));
  assert.ok(thanBai(b, { lan: 1, may: { Windows: 1 } }, "abc", 9).length > 0);
  const c = doc(JSON.stringify(thu({ loi: "x".repeat(20_000), noi_dung: thu().noi_dung + "🐔".repeat(60_000) })));
  assert.ok(thanBai(c, { lan: 1, may: { Windows: 1 } }, "abc", 9).length < 65_000);
  assert.ok(cat("🐔".repeat(1000), 501).isWellFormed());
  assert.equal(khung("a``b").startsWith("```text"), true);
  assert.equal(mang("2402:800:61b1::1"), "2402:800:61b1:0");
});
