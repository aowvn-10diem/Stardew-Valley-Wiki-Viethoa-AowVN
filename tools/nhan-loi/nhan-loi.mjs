// Máy nhận log lỗi: game gửi log đã che thông tin riêng tới đây, máy này giữ khóa GitHub và mở issue.
//   GET  /      {mo, cong_khai}: có đang nhận không, kho nhận log có công khai không
//   POST /gui   {ban_dinh_dang, kieu, he_may, game, smapi, menu, loi, noi_dung} -> {so, link, trung}
// Ai cũng gọi được địa chỉ này, nên mọi thứ gửi tới đều coi là chữ lạ: che lại, cắt bớt, nhốt trong khung mã, giới hạn số lần.
import { createHash, createHmac, randomBytes } from "node:crypto";

const LOI_NHAN = 300_000, NOI_DUNG = 55_000, LOI_CHINH = 6_000, DAU = "AowVN - NHẬT KÝ LỖI STARDEW VALLEY";
const HE_MAY = new Set(["Windows", "Mac", "Linux", "Android", "iOS", "Switch"]);
const KIEU = { "vang": "Game văng", "treo": "Game treo", "tat-ngang": "Game bị tắt ngang" };
const NHAN_XET = 5;     // mỗi lỗi giữ thêm tối đa 5 log của người khác, sau đó chỉ đếm
const NGAY = 86_400_000;

export class Loi extends Error { constructor(ma, chu) { super(chu); this.ma = ma; } }
const bam = s => createHash("sha256").update(s).digest("hex");
const so = (v, mac) => Number.isFinite(Number(v)) && v !== "" && v != null ? Number(v) : mac;

/** IPv6 lấy /64, vì một máy đổi địa chỉ trong dải đó liên tục. */
export function mang(ip) {
  if (!ip.includes(":")) return ip;
  const [a, b = ""] = ip.split("::"), x = a.split(":").filter(Boolean), y = b.split(":").filter(Boolean);
  return [...x, ...(ip.includes("::") ? Array(Math.max(0, 8 - x.length - y.length)).fill("0") : []), ...y].slice(0, 4).map(s => parseInt(s, 16).toString(16)).join(":");
}

// ---- làm sạch ----

/** Che lần hai. Game đã che (MenuMod/GuiLoi/CheLog.cs); ở đây phòng bản game cũ che thiếu và người gửi thẳng không qua game. */
export function che(s) {
  return s.replace(/\r\n?/g, "\n").replace(/\x1b\[[0-9;?]*[A-Za-z]/g, "").replace(/[\0-\x08\x0b-\x1f\x7f-\x9f\u200b-\u200f\u202a-\u202e\u2060-\u206f\ufeff]/g, "")
    .replace(/([A-Za-z]:[\\/]+Users[\\/]+)(?!<)[^\\/\n"']+/gi, "$1<nguoi-choi>").replace(/(\/(?:home|Users|media|run\/media)\/)(?!<)[^/\s"']+/g, "$1<nguoi-choi>")
    .replace(/[\w.+-]+@[\w-]+\.[\w.-]+/g, "<email>")
    .replace(/\b(?:gh[pousr]_\w{20,}|github_pat_\w{20,}|sk-[\w-]{20,}|AIza[\w-]{30,}|xox[abprs]-[\w-]{10,}|eyJ[\w-]{10,}\.[\w-]{10,}\.[\w-]+)/g, "<khoa>")
    .replace(/\b(bearer)\s+[\w.~+/=-]{8,}/gi, "$1 <khoa>")
    .replace(/\b((?:pass(?:word|wd)?|api[_-]?key|(?:access|auth|refresh)?[_-]?token|secret|authorization)["']?\s*[:=]\s*["']?)(?!<)[\w.~+/-]{8,}=*/gi, "$1<khoa>")
    .replace(/(?<![\w.])-?\d{16,20}(?![\w.])/g, "<so-nguoi-choi>")
    .replace(/(?<!version[=: ]\s*|[\w.-])(\d{1,3})\.(\d{1,3})\.(\d{1,3})\.(\d{1,3})(:\d{1,5})?(?![\w.-])/gi, (m, a, b, c, d, cong) => {
      const o = [a, b, c, d].map(Number), that = o.every(x => x < 256) && o[0] !== 0 && o[0] !== 127;
      const rieng = (o[0] === 10 && o.slice(1).some(Boolean)) || (o[0] === 192 && o[1] === 168) || (o[0] === 172 && o[1] > 15 && o[1] < 32);
      return that && (cong || rieng || Math.max(...o) >= 64) ? "<dia-chi-mang>" : m;
    })
    .replace(/(?<![\w:])(?:(?:[0-9a-f]{1,4}:){7}[0-9a-f]{1,4}|(?:[0-9a-f]{1,4}:){1,6}(?::[0-9a-f]{1,4}){1,6})(?![\w:])/gi, m => /[0-9a-f]{3}/i.test(m) ? "<dia-chi-mang>" : m);
}

export const cat = (s, dai) => s.length <= dai ? s : s.slice(0, Math.floor(dai * 0.4)).replace(/[\ud800-\udbff]$/, "") + "\n... (máy nhận cắt bớt) ...\n" + s.slice(s.length - Math.floor(dai * 0.6)).replace(/^[\udc00-\udfff]/, "");

/** Khung mã dài hơn mọi dãy dấu ` trong chữ, nên chữ không thoát ra ngoài được: @tên không nhắc ai, link không bấm được, HTML không chạy. */
export function khung(s) {
  const dai = Math.max(2, ...(s.match(/`+/g) ?? []).map(x => x.length)) + 1, k = "`".repeat(dai);
  return `${k}text\n${s.replace(/\n+$/, "")}\n${k}`;
}

/** Chữ cho tiêu đề: chỉ còn chữ, số và vài dấu, không nhắc ai và không trỏ tới issue nào. */
const tron = (s, dai) => s.replace(/[^\p{L}\p{N} .,:()_'-]/gu, " ").replace(/\s+/g, " ").trim().slice(0, dai).trim();

// ---- lỗi nào với lỗi nào là một ----

/** Tên lỗi và các hàm đầu tiên trong vết lỗi, bỏ số dòng, địa chỉ máy, phần do trình biên dịch sinh. Cùng một lỗi trên hai hệ máy cho cùng kết quả. */
export function docLoi(loi) {
  const ten = loi.match(/\b((?:[A-Za-z_]\w*\.)*[A-Za-z_]\w*(?:Exception|Error))\b/)?.[1]?.split(".").pop() ?? "";
  const ham = [...loi.matchAll(/^\s+at (?:\(wrapper [^)]*\) )?([^\s(]+)/gm)].map(m => m[1].replace(/_PatchedBy<[^>]*>/g, "").replace(/<>c(?:__DisplayClass[\d_]+)?/g, "").replace(/[`<>|\[\]]/g, "").replace(/\d+/g, "").replace(/[.+/]+/g, "."))
    .filter(h => !/^(System|Microsoft|Mono|Interop|HarmonyLib|MonoMod)\./.test(h));
  return { ten, ham: ham.filter((h, i) => h !== ham[i - 1]).slice(0, 5) };
}

export function dauVet(b) {
  const { ten, ham } = docLoi(b.loi);
  if (ham.length) return bam([ten, ...ham].join("|")).slice(0, 12);
  // không có vết lỗi: dựa vào dòng cuối, và tách riêng từng hệ máy vì nguyên nhân thường khác nhau
  const cuoi = b.loi.split("\n").map(x => x.replace(/^\[[^\]]*\]\s*/, "").trim()).filter(Boolean).pop() ?? "";
  return bam([b.kieu, b.he_may, ten, cuoi.replace(/\d+/g, "#").slice(0, 160)].join("|")).slice(0, 12);
}

/** Kiểm và làm sạch thư từ game. */
export function doc(s) {
  let b;
  try { b = JSON.parse(s); } catch { }
  if (!b || typeof b !== "object" || b.ban_dinh_dang !== 1) throw new Loi(400, "Bản game này gửi log theo kiểu máy nhận không hiểu. Hãy cập nhật game.");
  for (const k of ["kieu", "he_may", "game", "smapi", "menu", "loi", "noi_dung"]) if (typeof b[k] !== "string") throw new Loi(400, "Log gửi lên bị thiếu.");
  if (!HE_MAY.has(b.he_may) || !Object.hasOwn(KIEU, b.kieu) || !b.noi_dung.startsWith(DAU)) throw new Loi(400, "Đây không phải log của game.");
  const ban = v => /^[\w.+-]{1,40}$/.test(v) ? v : "không rõ";
  return { kieu: b.kieu, he_may: b.he_may, game: ban(b.game), smapi: ban(b.smapi), menu: ban(b.menu), loi: cat(che(b.loi), LOI_CHINH), noi_dung: cat(che(b.noi_dung), NOI_DUNG) };
}

export function tieuDe(b) {
  const { ten, ham } = docLoi(b.loi);
  return `[${b.he_may}] ${KIEU[b.kieu]}${ten ? ": " + tron(ten, 60) : ""}${ham[0] ? " tại " + tron(ham[0].split(".").slice(-2).join("."), 80) : ""}`;
}

const DEM = /(<!-- so-lan -->)[^<]*(<!-- \/so-lan -->)/;
const demChu = v => `${v.lan}, ${Object.entries(v.may).map(([k, n]) => `${k} ${n}`).join(", ")}`;

export function thanBai(b, v, dau, cu) {
  return [
    "Người chơi gửi bằng nút **Gửi log lỗi** trong game. Chữ trong các khung bên dưới do máy người chơi gửi lên, chưa ai kiểm: đừng mở link hay chạy lệnh nằm trong đó.",
    cu ? `\nLỗi này từng được đóng ở #${cu}, nay lại có người gặp (có thể họ đang dùng bản game cũ).` : "",
    `\n| Mục | Giá trị |\n| --- | --- |\n| Số lần báo | <!-- so-lan -->${demChu(v)}<!-- /so-lan --> |\n| Hệ máy | ${b.he_may} |\n| Game | ${b.game} |\n| SMAPI | ${b.smapi} |\n| Menu MOD | ${b.menu} |\n| Dấu vết | \`${dau}\` |`,
    `\n### Lỗi chính\n\n${khung(b.loi)}`,
    `\n<details>\n<summary>Log đầy đủ</summary>\n\n${khung(b.noi_dung)}\n\n</details>`,
  ].filter(Boolean).join("\n");
}

// ---- GitHub ----

export class GitHub {
  constructor(env, tai) { this.env = env; this.tai = tai; this.goc = `${env.GITHUB_API ?? "https://api.github.com"}/repos/${env.KHO}`; }
  async goi(cach, duong, than) {
    let r;
    try {
      r = await this.tai(this.goc + duong, {
        method: cach, body: than && JSON.stringify(than), signal: AbortSignal.timeout(15_000),
        headers: { authorization: `Bearer ${this.env.GITHUB_TOKEN}`, accept: "application/vnd.github+json", "x-github-api-version": "2022-11-28", "user-agent": "aowvn-nhan-loi", "content-type": "application/json" },
      });
    } catch (e) { console.error("GitHub không trả lời:", e?.name); throw new Loi(502, "GitHub không trả lời. Log vẫn được giữ trong máy, hãy gửi lại sau."); }
    if (r.status === 404 || r.status === 410) return null;
    if (!r.ok) { console.error("GitHub trả", r.status, cach, duong.split("?")[0]); throw new Loi(502, "Kho nhận log đang lỗi. Log vẫn được giữ trong máy, hãy gửi lại sau."); }
    return r.json();
  }
}

/**
 * Sổ ghi lỗi nào ở issue nào và hôm nay đã nhận bao nhiêu. Một Durable Object duy nhất, làm lần lượt từng thư,
 * nên hai người gửi cùng lỗi trong cùng một giây vẫn chỉ ra một issue.
 */
export class SoLoi {
  constructor(state, env, tai = (...a) => fetch(...a)) { this.kho = state.storage; this.env = env; this.git = new GitHub(env, tai); this.hang = Promise.resolve(); }

  async fetch(req) {
    const { viec, ...a } = await req.json();
    const lam = this.hang.then(() => viec === "gui" ? this.gui(a) : this.congKhai());
    this.hang = lam.catch(() => { });
    try { return Response.json(await lam); } catch (e) {
      if (!(e instanceof Loi)) console.error(e);
      return Response.json({ loi: e instanceof Loi ? e.message : "Máy nhận log bị lỗi." }, { status: e instanceof Loi ? e.ma : 500 });
    }
  }

  /** Hỏi GitHub kho nhận log có công khai không, nhớ 10 phút. Không hỏi được thì coi là công khai, để người chơi được báo mức cẩn thận nhất. */
  async congKhai() {
    if (this.nho?.han > Date.now()) return this.nho.tra;
    let kho = null;
    try { kho = await this.git.goi("GET", ""); } catch { }
    const tra = { cong_khai: kho?.private !== true };
    this.nho = { tra, han: Date.now() + (kho ? 600_000 : 60_000) };
    return tra;
  }

  async ngay() {
    const hom = new Date().toISOString().slice(0, 10), k = "dem:" + hom;
    let d = await this.kho.get(k);
    if (!d) {
      d = { issue: 0, bao: 0, muoi: randomBytes(16).toString("hex"), ip: {} };
      for (const [c] of await this.kho.list({ prefix: "dem:" })) await this.kho.delete(c);
      for (const [c, v] of await this.kho.list({ prefix: "noi:" })) if (v.luc < Date.now() - 30 * NGAY) await this.kho.delete(c);
    }
    return [k, d];
  }

  async gui({ b, ip }) {
    const noi = "noi:" + bam(this.env.KHO + b.noi_dung).slice(0, 32), daCo = await this.kho.get(noi);
    if (daCo) return { ...daCo.tra, trung: true };      // mất mạng lúc chờ trả lời rồi bấm gửi lại
    const [k, d] = await this.ngay();
    const ai = createHmac("sha256", d.muoi).update(ip).digest("hex").slice(0, 16);     // không lưu IP; muối đổi mỗi ngày
    if ((d.ip[ai] ?? 0) >= so(this.env.MOI_NGUOI_MOT_NGAY, 10)) throw new Loi(429, "Hôm nay bạn đã gửi nhiều log rồi. Mai gửi tiếp nhé, log vẫn được giữ trong máy.");
    if (d.bao >= so(this.env.LOG_MOT_NGAY, 300)) throw new Loi(429, "Hôm nay đội AowVN đã nhận quá nhiều log. Mai gửi lại nhé.");

    const dau = dauVet(b), kv = `van:${this.env.KHO.toLowerCase()}:${dau}`;
    let v = await this.kho.get(kv), cu = 0, trung = false;
    if (v) {
      const i = await this.git.goi("GET", `/issues/${v.so}`);
      if (i?.state === "open") {
        trung = true;
        v.lan++;
        v.may[b.he_may] = (v.may[b.he_may] ?? 0) + 1;
        if (v.nhan_xet < NHAN_XET) {
          await this.git.goi("POST", `/issues/${v.so}/comments`, { body: `Thêm một người gặp lỗi này: ${b.he_may}, game ${b.game}, SMAPI ${b.smapi}, menu ${b.menu}.\n\n<details>\n<summary>Log</summary>\n\n${khung(b.noi_dung)}\n\n</details>` });
          v.nhan_xet++;
        }
        if (DEM.test(i.body ?? "")) await this.git.goi("PATCH", `/issues/${v.so}`, { body: i.body.replace(DEM, (_, x, y) => x + demChu(v) + y) });
      } else {
        cu = i ? v.so : 0;      // null là issue đã bị xóa
        v = null;
      }
    }
    if (!v) {
      if (d.issue >= so(this.env.ISSUE_MOT_NGAY, 30)) throw new Loi(429, "Hôm nay đội AowVN đã nhận quá nhiều lỗi mới. Mai gửi lại nhé.");
      v = { lan: 1, may: { [b.he_may]: 1 }, nhan_xet: 0 };
      const i = await this.git.goi("POST", "/issues", { title: tieuDe(b), body: thanBai(b, v, dau, cu), labels: ["log-loi-game", "may: " + b.he_may] });
      if (!i?.number) throw new Loi(502, "Kho nhận log chưa mở mục issue. Log vẫn được giữ trong máy.");
      [v.so, v.link] = [i.number, i.html_url];
      d.issue++;
    }
    d.bao++;
    d.ip[ai] = (d.ip[ai] ?? 0) + 1;
    const tra = { so: v.so, link: v.link };
    await this.kho.put({ [kv]: v, [k]: d, [noi]: { tra, luc: Date.now() } });
    return { ...tra, trung };
  }
}

// ---- cửa vào ----

async function docThan(req) {
  if (Number(req.headers.get("content-length") ?? 0) > LOI_NHAN) throw new Loi(413, "Log quá lớn.");
  const manh = [];
  let n = 0;
  for await (const m of req.body ?? []) { if ((n += m.length) > LOI_NHAN) throw new Loi(413, "Log quá lớn."); manh.push(m); }
  return Buffer.concat(manh).toString("utf8");
}

export async function lam(req, env) {
  const u = new URL(req.url), ip = mang(req.headers.get("cf-connecting-ip") ?? "");
  if (env.NHIP && !(await env.NHIP.limit({ key: ip })).success) throw new Loi(429, "Gửi quá nhanh, đợi một phút.");
  const mo = env.TAM_DUNG !== "1" && !!env.GITHUB_TOKEN && !!env.KHO;
  const hoi = x => env.SO_LOI.get(env.SO_LOI.idFromName("so")).fetch("https://so/", { method: "POST", body: JSON.stringify(x) });
  if (req.method === "GET" && u.pathname === "/") return Response.json({ mo, ...(mo ? await (await hoi({ viec: "kho" })).json() : { cong_khai: true }) }, { headers: { "cache-control": "no-store" } });
  if (req.method === "POST" && u.pathname === "/gui") {
    if (!mo) throw new Loi(503, "Máy nhận log đang tạm đóng. Hãy bấm Lưu tệp rồi gửi cho đội AowVN.");
    return hoi({ viec: "gui", b: doc(await docThan(req)), ip });
  }
  throw new Loi(404, "Không có trang này.");
}

export default {
  async fetch(req, env) {
    try { return await lam(req, env); } catch (e) {
      if (!(e instanceof Loi)) console.error(e);
      return Response.json({ loi: e instanceof Loi ? e.message : "Máy nhận log bị lỗi." }, { status: e instanceof Loi ? e.ma : 500 });
    }
  },
};
