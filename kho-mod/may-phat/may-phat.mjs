// Máy phát mod nền: chỉ game của AowVN lấy được vé, có vé mới tải được tệp trong R2.
//   GET  /de            đề bài ngẫu nhiên, sống 5 phút
//   POST /ve            nộp bài, nhận vé sống 30 phút, gắn với nhà mạng
//   GET  /tep/<sha>.zip tải tệp, kèm "Authorization: Ve <vé>"
// PC ký đề bằng khóa của bản phát hành. Android nộp chứng thư phần cứng do Google cấp gốc, trong đó có tên gói và chữ ký của app.
import { createHash, createHmac, randomBytes, timingSafeEqual, X509Certificate } from "node:crypto";

const DE = 5 * 60, VE = 30 * 60;
// SHA-256 khóa công khai của hai gốc chứng thực Google (RSA cũ, ECDSA từ 2026): https://android.googleapis.com/attestation/root
const GOC = new Set(["feb2ea7551ee316ed4bb443c8293b884dbfdea40b603ee3e4f4a897e4580fbae", "3ee44512a1af2beb39c889490c60ea3f82e43f5d5a5532f5ab9419f676cd07ec"]);
const THU_HOI = "https://android.googleapis.com/attestation/status";
const OID = Buffer.from("060a2b06010401d679020111", "hex");     // 1.3.6.1.4.1.11129.2.1.17

export class Loi extends Error { constructor(ma, chu) { super(chu); this.ma = ma; } }
const bam = b => createHash("sha256").update(b).digest("hex");
const ky = (khoa, s) => createHmac("sha256", khoa).update(s).digest("base64url");
const bang = (a, b) => { a = Buffer.from(String(a)); b = Buffer.from(String(b)); return a.length === b.length && timingSafeEqual(a, b); };
const gio = () => Math.floor(Date.now() / 1000);

/** IPv6 lấy /64, vì một máy đổi địa chỉ trong dải đó liên tục. */
export function mang(ip) {
  if (!ip.includes(":")) return ip;
  const [a, b = ""] = ip.split("::"), x = a.split(":").filter(Boolean), y = b.split(":").filter(Boolean);
  return [...x, ...(ip.includes("::") ? Array(Math.max(0, 8 - x.length - y.length)).fill("0") : []), ...y].slice(0, 4).map(s => parseInt(s, 16).toString(16)).join(":");
}

// Vé gắn với nhà mạng (ASN) chứ không gắn với IP: 4G và mạng dùng chung IP hay đổi địa chỉ giữa chừng, gắn IP là người chơi thật bị chặn oan.
export function dong(biMat, loai, song, cho) {
  const s = `${gio() + song}.${randomBytes(9).toString("base64url")}`;
  return `${s}.${ky(biMat, `${loai}|${cho}|${s}`)}`;
}
export function mo(biMat, loai, chu, cho) {
  const [han, so, k] = String(chu ?? "").split(".");
  return bang(k, ky(biMat, `${loai}|${cho}|${han}.${so}`)) && Number(han) > gio();
}

/** Đọc một mục DER tại p. */
function der(b, p = 0) {
  const dau = p;
  let the = b[p++], so = the & 31;
  if (so === 31) { so = 0; do so = so * 128 + (b[p] & 127); while (b[p++] & 128); }
  let dai = b[p++];
  if (dai & 128) { let n = dai & 127; if (n < 1 || n > 4) throw new Loi(403, "Chứng thư hỏng."); dai = 0; while (n--) dai = dai * 256 + b[p++]; }
  if (!(p + dai <= b.length)) throw new Loi(403, "Chứng thư hỏng.");
  return { the, so, tron: b.subarray(dau, p + dai), ruot: b.subarray(p, p + dai), sau: p + dai };
}
function con(b) { const r = []; for (let p = 0; p < b.length;) { const x = der(b, p); r.push(x); p = x.sau; } return r; }

/** Phần mở rộng chứng thực trong chứng thư, không có thì null. Đi đúng cấu trúc X.509 chứ không dò chuỗi byte. */
function moRong(cert) {
  const tbs = con(con(der(cert.raw).ruot)[0].ruot), e = tbs.find(x => x.the === 0xa3);
  for (const x of e ? con(der(e.ruot).ruot) : []) {
    const m = con(x.ruot);
    if (m[0].tron.equals(OID)) return m[m.length - 1].ruot;
  }
  return null;
}

/** Kiểm chuỗi chứng thư của Android, trả danh sách số sê-ri để tra thu hồi. */
export function kiemAndroid(chuoi, de, { goi, chungThu }) {
  if (!Array.isArray(chuoi) || chuoi.length < 2 || chuoi.length > 8 || chuoi.some(c => typeof c !== "string" || c.length > 8000)) throw new Loi(400, "Thiếu chứng thư.");
  let c;
  try { c = chuoi.map(x => new X509Certificate(Buffer.from(x, "base64"))); } catch { throw new Loi(403, "Chứng thư hỏng."); }
  const goc = c[c.length - 1];
  if (!GOC.has(bam(goc.publicKey.export({ type: "spki", format: "der" })))) throw new Loi(403, "Chứng thư không do Google cấp.");
  for (let i = 0; i < c.length; i++) {
    let dung = false;
    try { dung = c[i].verify(c[Math.min(i + 1, c.length - 1)].publicKey); } catch { }
    if (!dung) throw new Loi(403, "Chuỗi chứng thư đứt.");
  }
  // Chỉ mở rộng gần gốc nhất là đáng tin: máy có thể tự cấp thêm chứng thư giả ở phía dưới, nên nó phải nằm đúng ở chứng thư đầu
  if (c.findLastIndex(x => moRong(x)) !== 0) throw new Loi(403, "Chứng thư không có phần chứng thực.");
  const k = con(der(moRong(c[0])).ruot);
  const mem = con(k[6].ruot), cung = con(k[7].ruot);
  if (k[1].ruot[0] < 1) throw new Loi(403, "Máy không có khóa phần cứng.");
  if (!k[4].ruot.equals(Buffer.from(de))) throw new Loi(403, "Chứng thư không dành cho đề này.");
  const khoi = cung.find(x => x.so === 704), rot = khoi && con(der(khoi.ruot).ruot);
  if (!rot || rot[1].ruot[0] === 0 || rot[2].ruot[0] !== 0) throw new Loi(403, "Máy đã mở khóa hệ điều hành.");
  const app = mem.find(x => x.so === 709);
  if (!app) throw new Loi(403, "Chứng thư không ghi app.");
  const [ten, chuKy] = con(der(der(app.ruot).ruot).ruot);
  const goiCo = con(ten.ruot).map(x => con(x.ruot)[0].ruot.toString()), kyCo = con(chuKy.ruot).map(x => x.ruot.toString("hex"));
  if (goiCo.length !== 1 || goiCo[0] !== goi || kyCo.length !== 1 || !chungThu.includes(kyCo[0])) throw new Loi(403, "Không phải bản của AowVN.");
  return c.map(x => x.serialNumber.toLowerCase().replace(/^0+/, ""));
}

async function thuHoi(so, tai) {
  const r = await tai(THU_HOI, { cf: { cacheTtl: 3600, cacheEverything: true } });
  if (!r.ok) return false;      // Google không trả lời thì bỏ qua bước này, các bước khác vẫn giữ
  const s = await r.text();     // dò chuỗi, vì đọc cả JSON gần 1 MB tốn quá nhiều thời gian xử lý
  return so.some(x => s.includes(`"${x}"`));
}

export async function lam(req, env, tai = fetch) {
  const u = new URL(req.url), ip = mang(req.headers.get("cf-connecting-ip") ?? ""), cho = req.cf?.asn ? "as" + req.cf.asn : ip;
  if (env.NHIP && !(await env.NHIP.limit({ key: ip })).success) throw new Loi(429, "Tải quá nhanh, đợi một phút.");
  if (req.method === "GET" && u.pathname === "/de") return Response.json({ de: dong(env.BI_MAT, "de", DE, cho) }, { headers: { "cache-control": "no-store" } });
  if (req.method === "POST" && u.pathname === "/ve") {
    const s = await req.text();
    let b;
    try { b = s.length <= 40000 && JSON.parse(s); } catch { }
    if (!b) throw new Loi(400, "Bài nộp hỏng.");
    if (!mo(env.BI_MAT, "de", b.de, cho)) throw new Loi(403, "Đề đã hết hạn.");
    if (b.may === "pc") {
      const kho = JSON.parse(env.KHOA_PC || "{}"), khoa = Object.hasOwn(kho, b.ban) && kho[b.ban];
      if (!khoa || !bang(b.ky, ky(Buffer.from(khoa, "hex"), b.de))) throw new Loi(403, "Không phải bản của AowVN, hoặc bản này đã cũ.");
    } else if (b.may === "android") {
      if (await thuHoi(kiemAndroid(b.chuoi, b.de, { goi: env.GOI, chungThu: (env.CHUNG_THU ?? "").split(",").filter(Boolean) }), tai)) throw new Loi(403, "Chứng thư đã bị Google thu hồi.");
    } else throw new Loi(400, "Bài nộp hỏng.");
    return Response.json({ ve: dong(env.BI_MAT, "ve", VE, cho), song: VE }, { headers: { "cache-control": "no-store" } });
  }
  const m = req.method === "GET" && u.pathname.match(/^\/tep\/([0-9a-f]{64})\.zip$/);
  if (m) {
    if (!mo(env.BI_MAT, "ve", (req.headers.get("authorization") ?? "").replace(/^Ve /, ""), cho)) throw new Loi(401, "Cần vé.");
    const t = await env.KHO.get(`tep/${m[1]}.zip`);
    if (!t) throw new Loi(404, "Không có tệp này.");
    return new Response(t.body, { headers: { "content-type": "application/zip", "content-length": String(t.size), "cache-control": "private, no-store" } });
  }
  throw new Loi(404, "Không có trang này.");
}

export default {
  async fetch(req, env) {
    try { return await lam(req, env); } catch (e) {
      if (!(e instanceof Loi)) console.error(e);
      return Response.json({ loi: e instanceof Loi ? e.message : "Máy phát bị lỗi." }, { status: e instanceof Loi ? e.ma : 500 });
    }
  },
};
