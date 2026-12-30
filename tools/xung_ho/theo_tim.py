#!/usr/bin/env python3
"""Xưng hô đổi theo mức tim (sếp chốt 31/12/2026): người lớn gọi người chơi "cháu", từ 6 tim gọi "con".
Riêng Willy xưng "bác" thay "chú".

Game 1.6 có sẵn lệnh thoại $query, nên không cần mod và chạy như nhau trên mọi hệ máy:
    $query PLAYER_HEARTS Current Willy 6#<câu gọi "con">|<câu gọi "cháu">

- Khóa thoại từ 6 tim (Mon6, Sat8...) và sự kiện đòi từ 6 tim (/f Willy 1500): đổi thẳng sang "con".
- Thoại dùng chung mọi mức tim (Dialogue, lịch trình, lễ hội): bọc $query.
- Không đụng: thư, nhiệm vụ (không đọc được $query), câu đã có dấu | ($d, $p, $query), câu gặp lần đầu.
Chạy lại nhiều lần không đổi thêm gì. Dùng: python3 tools/xung_ho/theo_tim.py [--ghi]
"""
import json, re, sys
from pathlib import Path

SRC = Path(__file__).resolve().parents[2] / "source"
NGUOI = "Robin Jodi Caroline Pam Pierre Gus Willy Linus Demetrius Kent Marnie Lewis Evelyn Wizard".split()
MUC = 6
# "chú cháu mình", "hai ông cháu", "thằng cháu Shane": danh từ chỉ quan hệ, không phải lời gọi
GIU = re.compile(r"\b(?:(?:cô|chú|bác|bà|ông|ta) cháu (?:mình|ta|trở)|(?:thằng|đứa) cháu|(?:các|bọn|đám) cháu)\b", re.I)


def sang_con(s):
    giu = []
    s = GIU.sub(lambda m: giu.append(m[0]) or f"\x00{len(giu) - 1}\x00", s)
    s = re.sub(r"\bcháu\b", "con", s)
    s = re.sub(r"\bCháu\b", "Con", s)
    return re.sub("\x00(\\d+)\x00", lambda m: giu[int(m[1])], s)


def sang_bac(s):
    s = s.replace("chú em từng", "chú từng")
    return re.sub(r"\bChú\b(?! em\b)", "Bác", re.sub(r"\bchú\b(?! em\b)", "bác", s))


def boc(ten, v):
    if "|" in v or re.match(r"\$[dp] |\$query ", v):
        return v
    con = sang_con(v)
    return v if con == v else f"$query PLAYER_HEARTS Current {ten} {MUC}#{con}|{v}"


def loi_noi(kich_ban, ten, ham):
    """Chỉ sửa lời của đúng nhân vật trong kịch bản sự kiện."""
    return re.sub(r'((?:speak|textAboveHead|splitSpeak) %s \\?")(.*?)(\\?"(?=[/\\(]|$))' % ten,
                  lambda m: m[1] + ham(m[2]) + m[3], kich_ban)


class Tep:
    def __init__(self, rel):
        self.p = SRC / rel
        self.raw = self.p.read_bytes().decode("utf-8")
        self.d = json.loads(self.raw.lstrip("\ufeff"))
        self.doi = 0

    def dat(self, k, moi):
        cu = self.d[k]
        if cu == moi:
            return
        j = lambda x: json.dumps(x, ensure_ascii=False)
        a, b = f"{j(k)}: {j(cu)}", f"{j(k)}: {j(moi)}"
        assert self.raw.count(a) == 1, (self.p.name, k)
        self.raw, self.d[k], self.doi = self.raw.replace(a, b), moi, self.doi + 1

    def ghi(self):
        assert json.loads(self.raw.lstrip("\ufeff")) == self.d
        self.p.write_bytes(self.raw.encode("utf-8"))


def viet(thu_muc):
    return [p.relative_to(SRC).as_posix() for p in sorted((SRC / thu_muc).glob("*.json")) if p.name.count(".") == 1]


def chay(ghi):
    ra = {}

    def xong(t):
        if t.doi:
            ra[t.p.relative_to(SRC).as_posix()] = t.doi
            if ghi:
                t.ghi()

    # Willy xưng bác ở thư, nhiệm vụ, chuỗi khác
    for rel, ks in {
        "Data/ExtraDialogue.json": ["PurchasedItem_Pierre_QualityLow_Willy", "PurchasedItem_Pierre_QualityHigh_Willy"],
        "Data/NPCGiftTastes.json": ["Willy"], "Data/Quests.json": ["109", "124", "131"],
        "Data/mail.json": "WillyCooking CF_Fish fishing2 fishing6 spring_2_1 winter_2_1 winter_13_2 "
                          "willyBackRoomInvitation willyHours WillyTropicalFish passedOutIsland".split(),
        "Strings/1_6_Strings.json": ["Willy_Challenge_Return_3", "Willy_DesertFishing3"],
        "Strings/MovieReactions.json": ["Willy_like_BeforeMovie", "Willy_like_AfterMovie"],
        "Strings/SpecialOrderStrings.json": ["Willy_Text", "Willy2_Text"],
    }.items():
        t = Tep(rel)
        for k in ks:
            t.dat(k, sang_bac(t.d[k]))
        xong(t)
    for n in NGUOI:
        for thu_muc in ("Dialogue", "Strings/schedules"):
            rel = f"{thu_muc}/{n}.json"
            if not (SRC / rel).exists():
                continue
            t = Tep(rel)
            for k, v in list(t.d.items()):
                if not isinstance(v, str):
                    continue
                if n == "Willy":
                    v = sang_bac(v)
                tim = re.search(r"(?:Mon|Tue|Wed|Thu|Fri|Sat|Sun)(\d+)(?:_|$)", k) if thu_muc == "Dialogue" else None
                if tim and int(tim[1]) >= MUC:
                    v = sang_con(v)
                elif k != "Introduction":
                    v = boc(n, v)
                t.dat(k, v)
            xong(t)
    for rel in viet("Data/Festivals"):
        t = Tep(rel)
        for k, v in list(t.d.items()):
            n = k.split("_")[0]
            if n in NGUOI and isinstance(v, str):
                t.dat(k, boc(n, sang_bac(v) if n == "Willy" else v))
        xong(t)
    for rel in viet("Data/Events"):
        t = Tep(rel)
        for k, v in list(t.d.items()):
            v = loi_noi(v, "Willy", sang_bac)
            for dk in re.findall(r"/f ([^/]+)", k):
                x = dk.split()
                for n, diem in zip(x[::2], x[1::2]):
                    if n in NGUOI and int(diem) >= MUC * 250:
                        v = loi_noi(v, n, sang_con)
            t.dat(k, v)
        xong(t)
    return ra


if __name__ == "__main__":
    ra = chay("--ghi" in sys.argv)
    for f, n in ra.items():
        print(f"{n:4} {f}")
    print("Tổng", sum(ra.values()), "câu,", len(ra), "tệp")
