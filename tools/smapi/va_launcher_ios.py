#!/usr/bin/env python3
"""Tắt việc tự kiểm tra và báo cập nhật của trình khởi chạy iOS (Garden Launcher).

  python3 -I tools/smapi/va_launcher_ios.py --kiem <tệp .ipa>    # xem IPA đã tắt cập nhật chưa

`tich_hop.py ios` tự gọi phần vá. Bản cập nhật của trình khởi chạy gốc không có game và chữ Việt, cài vào là mất cả hai.

Mọi lượt kiểm tra (lúc mở game, lúc mở Mod Garden, nút Kiểm tra cập nhật) đều qua hàm `sdvCheckLauncherUpdate`.
Bản vá thay đầu hàm: không gọi mạng, có nơi chờ kết quả thì trả về "không có bản mới" kèm một câu báo.
Biển báo ở thanh bên, thẻ cập nhật và dòng nhắc lúc mở game chỉ hiện khi hàm này tìm thấy bản mới, nên cũng không còn.

Địa chỉ dưới đây chỉ đúng cho Garden Launcher 3.0.15 (iOS 16-27). Đổi bản khác thì phải dò lại, công cụ sẽ dừng chứ không vá bừa.
"""
import argparse, hashlib, struct, sys, zipfile

TEP = "Payload/SDViOS.app/Frameworks/SDVModGarden.framework/SDVModGarden"
SHA_GOC = "ce97ed43c8611edacb3a1a0754f33eec5d60e339a230fd8976669c79da2f00e2"
HAM = 0x2DBA0  # sdvCheckLauncherUpdate(bool bấm tay, khối xong(thông tin bản mới, câu báo))
CHUOI = 0x14E788  # hằng NSString chỉ dùng khi mất mạng lúc kiểm tra; đoạn mã đó không còn chạy nên mượn chỗ
CAU_CU = "Không thể kết nối kiểm tra cập nhật. Vui lòng thử lại khi có mạng."
CAU_MOI = "Bản AowVN không dùng cập nhật này, để giữ game và chữ Việt."


def loi(t):
    sys.exit("LỖI: " + t)


def doc_macho(b):
    """Trả về hàm đổi địa chỉ sang vị trí trong tệp, và vị trí chữ ký (None nếu tệp chưa ký)."""
    if struct.unpack_from("<I", b)[0] != 0xFEEDFACF:
        loi("SDVModGarden không phải Mach-O 64 bit một kiến trúc.")
    doan, ky, p = [], None, 32
    for _ in range(struct.unpack_from("<I", b, 16)[0]):
        lenh, co = struct.unpack_from("<II", b, p)
        if lenh == 0x19:  # LC_SEGMENT_64
            dc, _, vt, dai = struct.unpack_from("<QQQQ", b, p + 24)
            doan.append((dc, vt, dai))
        elif lenh == 0x1D:  # LC_CODE_SIGNATURE
            ky = struct.unpack_from("<I", b, p + 8)[0]
        p += co

    def vi_tri(dc):
        for d, v, n in doan:
            if d <= dc < d + n:
                return v + dc - d
        loi("không có địa chỉ %#x trong SDVModGarden." % dc)
    return vi_tri, ky


def ma_moi():
    adrp = (CHUOI >> 12) - ((HAM + 12) >> 12)
    return struct.pack(
        "<8I",
        0xB40000E1,  # cbz  x1, ret        không ai chờ kết quả: thôi
        0xAA0103E0,  # mov  x0, x1
        0xD2800001,  # mov  x1, #0         không có bản mới
        0x90000002 | (adrp & 3) << 29 | (adrp >> 2 & 0x7FFFF) << 5,  # adrp x2, câu báo
        0x91000042 | (CHUOI & 0xFFF) << 10,  # add  x2, x2, câu báo
        0xF9400808,  # ldr  x8, [x0, #16]
        0xD61F0100,  # br   x8
        0xD65F03C0)  # ret


def cac_bang_bam(b, ky):
    """Mỗi CodeDirectory trong chữ ký: (vị trí bảng băm, cỡ một mã băm, số trang, cỡ trang, độ dài phần được ký, thuật toán)."""
    if ky is None:
        return
    if struct.unpack_from(">I", b, ky)[0] != 0xFADE0CC0:
        loi("chữ ký của SDVModGarden có cấu trúc lạ.")
    for i in range(struct.unpack_from(">I", b, ky + 8)[0]):
        q = ky + struct.unpack_from(">I", b, ky + 16 + i * 8)[0]
        if struct.unpack_from(">I", b, q)[0] != 0xFADE0C02:
            continue
        bam, _, _, so, dai = struct.unpack_from(">5I", b, q + 16)
        co, loai, _, trang = b[q + 36:q + 40]
        if loai not in (1, 2, 3):
            loi("chữ ký dùng thuật toán băm lạ: %d" % loai)
        yield q + bam, co, so, 1 << trang, dai, "sha1" if loai == 1 else "sha256"


def bam_trang(b, bang):
    """[(vị trí ghi mã băm, mã băm đúng)] của một CodeDirectory."""
    vt, co, so, trang, dai, kieu = bang
    return [(vt + i * co, hashlib.new(kieu, b[i * trang:min((i + 1) * trang, dai)]).digest()[:co]) for i in range(so)]


def da_tat(b):
    vi_tri, _ = doc_macho(b)
    p = vi_tri(HAM)
    return b[p:p + 32] == ma_moi()


def tat_cap_nhat(b):
    if hashlib.sha256(b).hexdigest() != SHA_GOC:
        loi("SDVModGarden khác bản 3.0.15 đã dò; dò lại địa chỉ trong va_launcher_ios.py rồi mới xuất.")
    vi_tri, ky = doc_macho(b)
    r = bytearray(b)
    p = vi_tri(HAM)
    r[p:p + 32] = ma_moi()
    c = vi_tri(CHUOI)
    chu, dai = struct.unpack_from("<QQ", b, c + 16)
    cu, moi = CAU_CU.encode("utf-16le"), CAU_MOI.encode("utf-16le")
    t = vi_tri(chu & 0xFFFFFFFF)  # nửa trên của con trỏ là dữ liệu nối (chained fixups)
    if dai * 2 != len(cu) or b[t:t + len(cu)] != cu or len(moi) > len(cu):
        loi("không thay được câu báo trong SDVModGarden.")
    r[t:t + len(cu)] = moi.ljust(len(cu), b"\0")
    struct.pack_into("<Q", r, c + 24, len(moi) // 2)
    # chữ ký có sẵn ghi mã băm từng trang; tính lại để công cụ cài nào giữ chữ ký cũ cũng không gặp trang lệch
    for bang in cac_bang_bam(b, ky):
        for vt, h in bam_trang(r, bang):
            r[vt:vt + len(h)] = h
    return bytes(r)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--kiem", required=True, metavar="IPA")
    with zipfile.ZipFile(ap.parse_args().kiem) as z:
        b = z.read(TEP)
    if not da_tat(b):
        loi("IPA này vẫn báo cập nhật của trình khởi chạy.")
    lech = [vt for bang in cac_bang_bam(b, doc_macho(b)[1]) for vt, h in bam_trang(b, bang) if b[vt:vt + len(h)] != h]
    if lech:
        loi("%d trang của SDVModGarden lệch chữ ký." % len(lech))
    print("Đã tắt cập nhật của trình khởi chạy.")


if __name__ == "__main__":
    main()
