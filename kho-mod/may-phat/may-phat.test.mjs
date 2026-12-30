// node --test kho-mod/may-phat/may-phat.test.mjs    (chuỗi chứng thư thật của Google trong mau/, xem mau/NGUON.txt)
import test from "node:test";
import assert from "node:assert/strict";
import { createHmac } from "node:crypto";
import { readFileSync, readdirSync } from "node:fs";
import { dong, kiemAndroid, lam, Loi, mang, mo } from "./may-phat.mjs";

const MAU = new URL("./mau/", import.meta.url);
const chuoi = t => [...readFileSync(new URL(t, MAU), "utf8").matchAll(/BEGIN CERTIFICATE-+([\s\S]*?)-+END/g)].map(m => m[1].replace(/\s/g, ""));
const DUNG = JSON.parse(readFileSync(new URL("dung.json", MAU)));
const khoa = "ab".repeat(32);
const env = { BI_MAT: "bi-mat", KHOA_PC: JSON.stringify({ "pc-1": khoa }), GOI: "g", CHUNG_THU: "", KHO: { get: async k => k === `tep/${"a".repeat(64)}.zip` ? { body: "zip", size: 3 } : null } };
const goi = (d, o = {}, ip = "1.2.3.4", asn) => {
  const r = new Request("https://x" + d, { ...o, headers: { "cf-connecting-ip": ip, ...o.headers } });
  if (asn) Object.defineProperty(r, "cf", { value: { asn } });
  return lam(r, env, async () => new Response("{}"));
};
const nop = (b, ip) => goi("/ve", { method: "POST", body: JSON.stringify(b) }, ip);
const kyPc = (de, k = khoa) => createHmac("sha256", Buffer.from(k, "hex")).update(de).digest("base64url");
const nem = (f, ma, chu) => assert.rejects(f, e => e instanceof Loi && e.ma === ma && (!chu || e.message.includes(chu)));

test("PC: lấy đề, ký, nhận vé, tải tệp", async () => {
  const { de } = await (await goi("/de")).json();
  const { ve } = await (await nop({ may: "pc", ban: "pc-1", de, ky: kyPc(de) })).json();
  const tep = `/tep/${"a".repeat(64)}.zip`, headers = { authorization: "Ve " + ve };
  assert.equal(await (await goi(tep, { headers })).text(), "zip");
  await nem(() => goi(tep), 401);
  await nem(() => goi(tep, { headers }, "9.9.9.9"), 401);                       // vé đem cho máy khác
  await nem(() => goi(tep, { headers: { authorization: "Ve " + de } }), 401);   // đề không dùng thay vé được
  await nem(() => goi(`/tep/${"b".repeat(64)}.zip`, { headers }), 404);
  await nem(() => goi("/tep/../x", { headers }), 404);
});

test("PC: sai khóa, sai bản, đề giả hoặc đề của máy khác", async () => {
  const { de } = await (await goi("/de")).json();
  await nem(() => nop({ may: "pc", ban: "pc-1", de, ky: kyPc(de, "cd".repeat(32)) }), 403);
  await nem(() => nop({ may: "pc", ban: "toString", de, ky: kyPc(de) }), 403);
  await nem(() => nop({ may: "pc", ban: "pc-1", de: "9999999999.x.y", ky: kyPc("9999999999.x.y") }), 403, "Đề");
  await nem(() => nop({ may: "pc", ban: "pc-1", de, ky: kyPc(de) }, "9.9.9.9"), 403, "Đề");
  for (const body of ["", "{", "null", "x".repeat(50000)]) await nem(() => goi("/ve", { method: "POST", body }), 400);
});

test("đổi IP trong cùng nhà mạng vẫn dùng được vé, sang nhà mạng khác thì không", async () => {
  const { de } = await (await goi("/de", {}, "1.1.1.1", 7552)).json(), o = { method: "POST", body: JSON.stringify({ may: "pc", ban: "pc-1", de, ky: kyPc(de) }) };
  const { ve } = await (await goi("/ve", o, "2.2.2.2", 7552)).json(), headers = { authorization: "Ve " + ve }, tep = `/tep/${"a".repeat(64)}.zip`;
  assert.equal((await goi(tep, { headers }, "3.3.3.3", 7552)).status, 200);
  await nem(() => goi(tep, { headers }, "3.3.3.3", 45899), 401);
  await nem(() => goi("/ve", o, "1.1.1.1", 45899), 403, "Đề");
});

test("vé hết hạn, địa chỉ IPv6 cùng dải", () => {
  assert.equal(mo("b", "ve", dong("b", "ve", -1, "1.1.1.1"), "1.1.1.1"), false);
  assert.equal(mo("b", "ve", dong("b", "ve", 9, mang("2402:800:61b1::1")), mang("2402:800:61b1:0:ffff:1:2:3")), true);
  assert.equal(mang("2402:0800:61b1:1:2:3:4:5"), "2402:800:61b1:1");
  for (const s of [undefined, "", "..", "a.b.c"]) assert.equal(mo("b", "ve", s, "1.1.1.1"), false);
});

test("Android: máy thật của Google qua được khi đúng gói và đúng chữ ký", () => {
  for (const [t, d] of Object.entries(DUNG)) {
    const so = kiemAndroid(chuoi(t), Buffer.from(d.de, "base64"), d);
    assert.equal(so.length, chuoi(t).length, t);
  }
});

test("Android: app khác, chữ ký khác, đề khác, chuỗi bị sửa đều bị chặn", () => {
  for (const [t, d] of Object.entries(DUNG)) {
    const c = chuoi(t), de = Buffer.from(d.de, "base64"), chan = (c, de, o, chu) => assert.throws(() => kiemAndroid(c, de, o), e => e instanceof Loi && e.message.includes(chu), t + " " + chu);
    chan(c, de, { ...d, goi: "com.aowvn.stardewvalley" }, "bản của AowVN");
    chan(c, de, { ...d, chungThu: ["00".repeat(32)] }, "bản của AowVN");
    chan(c, de, { ...d, chungThu: [] }, "bản của AowVN");
    chan(c, Buffer.from("khac"), d, "đề này");
    chan(c.slice(0, -1), de, d, "Google");
    chan([c[0], ...c.slice(2)], de, d, c.length === 2 ? "" : "đứt");
    const b = Buffer.from(c[0], "base64"); b[b.indexOf(de) + 1] ^= 1;           // sửa đề trong chứng thư
    chan([b.toString("base64"), ...c.slice(1)], de, d, "đứt");
  }
});

test("Android: máy mở khóa và chứng thư dị dạng không làm sập", () => {
  for (const t of readdirSync(new URL("xau/", MAU)))
    assert.throws(() => kiemAndroid(chuoi("xau/" + t), Buffer.from("x"), { goi: "g", chungThu: [] }), Loi, t);
  for (const t of ["blueline-sdk28-TEE_EC_NONE.pem", "akita-sdk34-SB_RSA_NONE.pem"])
    assert.throws(() => kiemAndroid(chuoi("xau/" + t), Buffer.from("challenge"), { goi: "g", chungThu: [] }), /mở khóa/, t);
  for (const c of [null, [], ["a"], ["a", "b"], [1, 2], Array(9).fill("a"), ["x".repeat(9000), "b"]])
    assert.throws(() => kiemAndroid(c, Buffer.from("x"), { goi: "g", chungThu: [] }), Loi);
});
