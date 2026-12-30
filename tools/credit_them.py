"""Dòng ghi công AowVN thêm vào màn Credits của game (source/Strings/credits.json).

Tệp này là danh sách, bản gốc có 78 dòng. Kiểm định so từng vị trí với bản nền, còn bộ dựng thì bỏ qua cả tệp khi số dòng lệch,
nên thêm dòng phải khai ở DONG_THEM. Chỉ đúng các dòng khai ở đây được thêm, mọi lệch khác vẫn là lỗi.
Thêm dòng: chép nguyên văn vào credits.json, đúng chỗ muốn hiện, rồi khai ở đây.
"""
REL = 'Strings/credits'
DONG_THEM = (
    'Việt hóa học hỏi nhiều từ Star Sapphire Society, bổ sung bởi AowVN.org',   # câu sếp chốt 30/12 (bản cũ SVani31, khóa About_Credit, ghi "VH bởi Star Sapphire Society"); cuối mục Dịch thuật
)


def bo_dong_them(j, them=None):
    """Trả danh sách đã bỏ các dòng thêm. Dòng khai mà không có đúng một lần trong tệp thì báo lỗi."""
    ra = list(j)
    for d in DONG_THEM if them is None else them:
        if ra.count(d) != 1: raise ValueError(f'{REL}.json: dòng thêm {d!r} có {ra.count(d)} lần, phải đúng 1')
        ra.remove(d)
    return ra


def noi_cho_du(rel, ent, j, them=None):
    """Bộ dựng gọi khi số dòng lệch: nối ent của game cho đủ dòng. False nếu độ lệch không phải do các dòng đã khai."""
    if rel != REL: return False
    try: goc = bo_dong_them(j, them)
    except ValueError: return False
    if len(goc) != len(ent): return False
    ent += [[None, ''] for _ in range(len(j) - len(ent))]
    return True
