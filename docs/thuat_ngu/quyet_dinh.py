# Quyết định thuật ngữ (chốt 17/12/2026). Mỗi luật: en = chữ gốc phải có trong câu EN,
# doi = {cũ: mới}; auto=True: lấy tên cũ từ chính chuỗi tên trong game có EN đúng bằng `en`;
# chi_ten=True: chỉ đổi chuỗi có EN đúng bằng `en` (không lan sang câu khác).
R = []
def r(en, doi=None, ly_do="", auto=False, chi_ten=False, moi=None):
    R.append(dict(en=en, doi=doi or {}, ly_do=ly_do, auto=auto, chi_ten=chi_ten, moi=moi))

# --- Quái
r("Wilderness Golem", {"Wilderness Golem": "Golem Hoang Dã"}, "Tên quái duy nhất còn tiếng Anh; khớp Nông Trại Hoang Dã.")
r("Magma Duggy", {"Duggy Dung Nham": "Sâu Đất Dung Nham"}, "Cùng họ với Sâu Đất (Duggy).")
r("Dust Sprites", {"Tinh linh Bụi": "Tinh Linh Bụi"}, "Viết hoa mọi tiếng như Tinh Linh Hư Không.")
# --- Nhân vật, địa danh
r("Mr. Qi's Hat", {"Mũ Của Kỳ": "Mũ Của Kỳ Tiên Sinh"}, "Mr. Qi = Kỳ Tiên Sinh như tên NPC trong game và wiki (66 chỗ).")
r("Qi Mask", {"Mặt Nạ Của Kỳ": "Mặt Nạ Qi"}, "Tên vật phẩm dùng Qi trần như Đậu Qi, Quả Qi.")
r("Qi", {"Của Kì": "Của Qi", "Của Kỳ": "Của Qi"}, "Tên vật phẩm/nhiệm vụ 'Qi's X' dùng 'X Của Qi'; bỏ Kì/Kỳ lệch dấu.")
r("Mr. Qi", {"Ngài Qi": "Kỳ Tiên Sinh", "Ông Qi": "Kỳ Tiên Sinh"}, "Người là Kỳ Tiên Sinh (tên NPC trong game, wiki dùng 66 lần).")
r("Mister Qi", {"Ngài Qi": "Kỳ Tiên Sinh", "Ông Qi": "Kỳ Tiên Sinh"}, "Như trên.")
r("Gotoro", {"Đế quốc Gotoro": "Đế Chế Gotoro", "đế quốc Gotoro": "Đế Chế Gotoro", "Đế Quốc Gotoro": "Đế Chế Gotoro"}, "Theo tiêu đề wiki và sách Lịch Sử Đế Chế Gotoro.")
r("Grandpa's Shrine", {"Mộ Ông Nội": "Am Thờ Ông Nội"}, "Vật thể là am thờ (shrine), không phải ngôi mộ.")
r("Shadow People", {"Tộc người Bóng đêm": "Tộc Người Bóng Đêm"}, "Tên riêng viết hoa mọi tiếng.")
r("Sandy's Oasis", {"Ốc Đảo của Sandy": "Ốc Đảo Sandy"}, "Tên cửa hàng, phần 1 đã dùng.")
r("Gem Sea", {"Biển Đá Quý": "Biển Ngọc"}, "Tranh Nữ Hoàng Biển Ngọc và sách Hành Trình Qua Biển Ngọc đã dùng; wiki nghiêng Biển Ngọc.")
r("Forest Farm", {"Lâm Trường": "Nông Trại Rừng"}, "Các loại nông trại khác đều là Nông Trại X.")
r("Riverland Farm", {"Vùng Châu Thổ": "Nông Trại Ven Sông"}, "Như trên.")
r("Lewis", {"Thị Trưởng Lewis": "Thị trưởng Lewis"}, "Dạng đa số (22/24) trong game.")
r("Prairie King", {"Vua Thảo Nguyên": "Vua Đồng Cỏ"}, "Wiki dùng Vua Đồng Cỏ 26 lần, Vua Thảo Nguyên 7; game chia đôi.")
r("Pirate", {"Cướp Biển": "Hải Tặc", "Cướp biển": "Hải tặc", "cướp biển": "hải tặc"}, "Wiki dùng Hải Tặc 64 lần, Cướp Biển 17; Mề Đay Hải Tặc, Cờ Hải Tặc đã có.")
# --- Lễ hội
r("Luau", {"Tiệc Bãi Biển": "Tiệc Luau"}, "Game dùng Tiệc Luau 20 lần.")
r("Festival of Ice", {"Lễ Hội Băng Giá": "Lễ Hội Băng"}, "Game dùng Lễ Hội Băng 12 lần, Băng Giá 3.")
r("ice festival", {"Lễ Hội Băng Giá": "Lễ Hội Băng"}, "Như trên.")
r("Star Token", {"Thẻ Sao": "Xu Sao", "thẻ sao": "xu sao", "đồng xu sao": "xu sao"}, "Wiki dùng Xu Sao 19 lần; phần 1 đã gom thoại về xu sao.")
# --- Nhiệm vụ, gói, thành tựu
r("Catch a Lingcod", {"Bắt Cá Tuyết Trâu": "Câu Cá Lingcod"}, "Tên nhiệm vụ khớp tên vật phẩm Cá Lingcod.")
r("The Pirate's Wife", {"Vợ Người Thủy Thủ": "Vợ Người Hải Tặc"}, "Gốc là Pirate; lời giải là Mề Đay Hải Tặc nên không cần né spoil.")
r("The Missing", {"Gói Mất tích": "Gói Mất Tích", "Mất tích": "Mất Tích"}, "Tên gói viết hoa mọi tiếng.", chi_ten=False)
r("Help Wanted", {"Cần Trợ giúp": "Cần Trợ Giúp"}, "Tên riêng viết hoa mọi tiếng.")
r("Crab Pot", {"Gói Bẫy Cua": "Gói Lồng Cua"}, "Trùng tên vật phẩm Lồng Cua.")
r("Deluxe Crab Pot", {"Bẫy Cua Cao Cấp": "Lồng Cua Cao Cấp"}, "Crab Pot = Lồng Cua.")
r("Spring Onion Mastery", {"Cao Thủ Hành Ta": "Cao Thủ Hành Lá"}, "Spring Onion = Hành Lá.")
r("Tropical Fish", {"Hải Sản Nhiệt Đới": "Cá Nhiệt Đới"}, "Đơn chỉ yêu cầu cá.")
r("Fragments of the past", {"Một Mảnh Thời Gian": "Mảnh Vỡ Quá Khứ"}, "Sát nghĩa, gắn với Mảnh Xương.")
# --- Đồ vật (tên lấy tự động từ game)
for en, moi, ly in [
    ("Crystal Shoes", "Giày Tinh Thể", "EN là Shoes, mô tả gọi đôi giày."),
    ("Emily's Magic Shirt", "Áo Ma Thuật Của Emily", "Cùng bộ Mũ, Ủng Ma Thuật Của Emily."),
    ("Pink Cake", "Bánh Kem Hồng", "Tránh nhầm bánh hồng truyền thống."),
    ("Banana Sapling", "Cây Chuối Con", "Mẫu 'Cây X Con' như Cây Táo Con."),
    ("Cherry Sapling", "Cây Anh Đào Con", "Như trên."),
    ("Peach Sapling", "Cây Đào Con", "Như trên."),
    ("Tea Sapling", "Cây Chè Con", "Như trên."),
    ("Cheese Cauliflower", "Bông Cải Trắng Phô Mai", "Cauliflower trong game là Bông Cải Trắng."),
    ("Elvish Jewelry", "Trang Sức Tiên Tộc", "Elf = Tiên Tộc như Kiếm Tiên Tộc."),
    ("Maple Bar", "Bánh Rán Phong", "Mô tả là bánh rán phủ xi-rô phong."),
    ("Shad", "Cá Cháy", "Shad là cá biển ngược sông, không phải cá diếc."),
    ("Squid Ink", "Mực Đen", "Món Mì Ravioli Mực Đen đã dùng."),
    ("Summer Spangle", "Hoa Spangle Mùa Hè", "Khớp Hạt Giống Hoa Spangle."),
    ("Super Cucumber", "Hải Sâm Siêu Cấp", "Mô tả là hải sâm."),
    ("Galaxy Sword", "Kiếm Thiên Hà", "Cả họ Galaxy đều là Thiên Hà."),
    ("Wriggling Worm", "Giun Ngoe Nguẩy", "Chính tả."),
    ("Aged {0} Roe", "Trứng {0} Ủ", "Viết hoa; tên chung Trứng Cá Muối giữ nguyên."),
    ("{0} Bait", "Mồi Câu {0}", "Viết hoa như Mồi Câu Thử Thách."),
    ("Forager's Hat", "Mũ Hái Lượm", "Forager = người hái lượm."),
    ("Heavy Furnace", "Lò Nung Hạng Nặng", "Như Vòi Lấy Nhựa Hạng Nặng."),
    ("Carved Brazier", "Lò Than Chạm Khắc", "Carved = chạm khắc."),
    ("Prairie King Arcade System", "Máy Arcade Vua Đồng Cỏ", "Họ máy arcade gọi chung một kiểu, tên game Vua Đồng Cỏ."),
    ("Junimo Kart Arcade System", "Máy Arcade Junimo Kart", "Như trên."),
    ("Seed Maker", "Máy Tạo Hạt Giống", "Máy tạo hạt, không ép."),
    ("Stump Brazier", "Lò Than Gốc Cây", "Họ Brazier = Lò Than."),
    ("Wooden Brazier", "Lò Than Gỗ", "Như trên."),
    ("Blue Stool", "Ghế Đẩu Xanh Dương", "Blue = Xanh Dương ở đồ nội thất."),
    ("Dark Table", "Bàn Tối Màu", "Họ Dark = Tối Màu."),
    ("Tree of the Winter Star", "Cây Sao Mùa Đông", "Winter Star = Sao Mùa Đông."),
    ("Dark Rug", "Thảm Tối Màu", "Họ Dark = Tối Màu."),
    ("Squirrel Figurine", "Tượng Sóc", "Squirrel là con sóc."),
    ("Joja Coffee Table", "Bàn Trà Joja", "Coffee Table = Bàn Trà."),
    ("Gray Joja Coffee Table", "Bàn Trà Joja Xám", "Như trên."),
    ("Small Book Pile", "Đống Sách Nhỏ", "Tránh trùng Chồng Sách (Book Stack)."),
    ("Book Pile", "Đống Sách", "Như trên."),
    ("Large Book Pile", "Đống Sách Lớn", "Như trên."),
    ("Green Sleeping Junimo", "Junimo Ngủ Xanh Lá", "Đồ nội thất dùng Xanh Lá."),
    ("Blue Sleeping Junimo", "Junimo Ngủ Xanh Dương", "Đồ nội thất dùng Xanh Dương."),
    ("Aquamarine Shirt", "Áo Lam Ngọc", "Aquamarine = Lam Ngọc."),
    ("Oak Lamp End Table", "Bàn Phụ Có Đèn Gỗ Sồi", "End Table = Bàn Phụ."),
    ("Walnut Lamp End Table", "Bàn Phụ Có Đèn Gỗ Óc Chó", "Như trên."),
    ("Birch Lamp End Table", "Bàn Phụ Có Đèn Gỗ Bạch Dương", "Như trên."),
    ("Mahogany Lamp End Table", "Bàn Phụ Có Đèn Gỗ Gụ", "Như trên."),
    ("Plain Overalls", "Yếm Cơ Bản", "Họ Overalls gọi Yếm."),
    ("Sleeveless Overalls", "Yếm Sát Nách", "Như trên."),
    ("Officer Uniform", "Đồng Phục Cảnh Sát", "Mô tả: officer of the law."),
    ("Bamboo Pole", "Cần Câu Trúc", "Họ cần câu đều có chữ Câu."),
    ("Fiberglass Rod", "Cần Câu Sợi Thủy Tinh", "Như trên."),
    ("Iridium Rod", "Cần Câu Iridium", "Như trên."),
    ("Abby's Planchette", "Bàn Cầu Cơ Của Abby", "Bỏ chữ tiếng Anh."),
    ("Blue Buttoned Vest", "Áo Ghi Lê Nút Xanh Dương", "Tránh lẫn với Nút Xanh Lá."),
    ("Wicked Kris", "Dao Kris Xảo Quyệt", "Nêu loại vũ khí."),
    ("A Curious Substance", "Chất Lạ Bí Ẩn", "Substance = chất."),
    ("Water Obelisk", "Đài Tháp Nước", "Như Đài Tháp Sa Mạc, Đài Tháp Đất."),
    ("Island Obelisk", "Đài Tháp Đảo", "Như trên."),
    ("Chocolate Popcorn", "Bắp Rang Sô-cô-la", "Như Bánh Sô-cô-la."),
    ("Big Green Cane", "Gậy Xanh Lớn", "Cùng họ Gậy Đỏ Lớn."),
    ("Green Plush Seat", "Ghế Nệm Xanh Lá", "Cùng họ Ghế Nệm Hồng."),
    ("Blue Couch", "Ghế Sofa Xanh Dương", "Tránh lẫn Ghế Sofa Xanh Lá."),
    ("Oak Dresser", "Tủ Ngăn Kéo Gỗ Sồi", "Họ Dresser = Tủ Ngăn Kéo."),
    ("Walnut Dresser", "Tủ Ngăn Kéo Gỗ Óc Chó", "Như trên."),
    ("Birch Dresser", "Tủ Ngăn Kéo Gỗ Bạch Dương", "Như trên."),
    ("Sloth Skeleton L", "Bộ Xương Lười L", "Cùng tên BigCraftables."),
    ("Sloth Skeleton M", "Bộ Xương Lười M", "Như trên."),
    ("Sloth Skeleton R", "Bộ Xương Lười R", "Như trên."),
    ("Floor TV", "TV Đặt Sàn", "Họ TV."),
    ("Broken Television", "TV Hỏng", "Họ TV."),
    ("Large Red Rug", "Thảm Lớn Đỏ", "Cùng họ Thảm Lớn Xanh Lá."),
    ("Icy Banner", "Biểu Ngữ Băng Giá", "Họ Banner = Biểu Ngữ."),
    ("Chicken Decal", "Đề Can Gà", "Họ Decal = Đề Can."),
    ("Cow Decal", "Đề Can Bò", "Như trên."),
    ("Joja HQ Painting", "Tranh Trụ Sở Joja", "Họ Painting = Tranh."),
    ("Dark Wizard Cushion", "Đệm Phù Thủy Tối Màu", "Họ Dark = Tối Màu."),
    ("Junimo Bookcase", "Kệ Sách Junimo", "Bookcase = Kệ Sách."),
    ("Dark Leafy Wall Panel", "Tấm Ốp Tường Lá Cây Tối Màu", "Cùng họ Tấm Ốp Tường Lá Cây."),
    ("Green Bottle", "Chai Xanh Lá", "Cặp với Chai Xanh Dương."),
    ("Blue Bottle", "Chai Xanh Dương", "Blue = Xanh Dương."),
    ("Prismatic Shirt", "Áo Tán Sắc", "Prismatic = Tán Sắc."),
    ("Dark Bandana Shirt", "Áo Khăn Rằn Tối Màu", "Bandana Shirt = Áo Khăn Rằn."),
    ("Penny's Fryer", "Chảo Chiên Của Penny", "Họ vũ khí dân làng 'X Của Y'."),
]:
    r(en, None, ly, auto=True, moi=moi)
# --- Tên chỉ đổi đúng chuỗi tên (từ chung, không lan sang câu khác)
for en, cu, moi, ly in [
    ("Shaving", "Thu Hoạch", "Đẽo Gỗ", "Phù phép rìu rơi thêm gỗ; Thu Hoạch dễ nhầm."),
    ("Requires Scythe", "Cần có Liềm", "Cần có Lưỡi Hái", "Scythe = Lưỡi Hái."),
    ("Adrenaline Rush", "Tăng Xông", "Hưng Phấn Tột Độ", "Tăng xông là tiếng lóng sai nghĩa."),
    ("Music Box Song", "Nhạc Hộp Nhạc", "Bài Hát Hộp Nhạc", "Lặp chữ Nhạc."),
    ("Starwatcher", "Ngắm Sao", "Người Ngắm Sao", "Starwatcher là người."),
    ("Band Practice", "Ban Nhạc Tập Luyện", "Buổi Tập Của Ban Nhạc", "Bản cũ đọc như câu."),
    ("Fall (Raven's Descent)", "Mùa Thu (Bầy Quạ Trở Về)", "Mùa Thu (Đàn Quạ Sà Xuống)", "Descent = sà xuống."),
    ("A Stillness In The Rain Solo", "Sự Tĩnh Mịch Trong Màn Mưa Solo", "Sự Tĩnh Mịch Trong Màn Mưa (Độc Tấu)", "Cặp tên cùng kiểu."),
    ("A Stillness In The Rain Duet", "Sự Tĩnh Mịch Trong Màn Mưa Song Tấu", "Sự Tĩnh Mịch Trong Màn Mưa (Song Tấu)", "Như trên."),
    ("Fall (Ghost Synth)", "Mùa Thu (Ghost Synth)", "Mùa Thu (Synth Ma Mị)", "Bỏ tiếng Anh."),
    ("Journal Updated", "Đã cập nhật Nhật ký", "Đã cập nhật Nhật Ký", "Khớp tiêu đề Nhật Ký."),
    ("Shift Toolbar", "Đổi Toolbar", "Đổi Thanh Công Cụ", "Bỏ tiếng Anh."),
    ("Controller Rumble", "Rung Gamepad", "Rung Tay Cầm", "Bỏ tiếng Anh."),
    ("Controller Placement Tile Indicator", "Hiện ô tác động khi dùng gamepad", "Chỉ Báo Ô Đặt Vật (Tay Cầm)", "Khớp bản console."),
    ("UI Scale", "Kích thước UI", "Kích Thước Giao Diện", "Bỏ chữ UI."),
    ("The Happy Junimo Show Theme", "Nhạc nền Chương trình Junimo Hạnh phúc", "Nhạc Nền Chương Trình Junimo Hạnh Phúc", "Tên bài nhạc viết hoa."),
    ("The Zuzu City Express Theme", "Nhạc nền Thành phố Zuzu", "Nhạc Nền Tàu Tốc Hành Thành Phố Zuzu", "Sót Express."),
    ("Wumbus' Theme", "Nhạc nền Wumbus", "Nhạc Nền Wumbus", "Viết hoa."),
    ("Pirate Theme", "Nhạc nền Cướp biển", "Nhạc Nền Hải Tặc", "Viết hoa; Pirate = Hải Tặc."),
    ("Pirate Theme (Muffled)", "Nhạc nền Cướp biển (Đã giảm âm)", "Nhạc Nền Hải Tặc (Nghe Vọng)", "Như trên."),
    ("Grapefruit Sky (Pasta Primavera Mix)", "Bầu Trời Đầy Bưởi (Pasta Primavera Mix)", "Bầu Trời Hồng Bưởi (Pasta Primavera Mix)", "Khớp Bầu Trời Hồng Bưởi."),
    ("Professor Snail's Radio", "Đài Radio của Giáo Sư Snail", "Đài Radio Của Giáo Sư Ốc Sên", "Professor Snail = Giáo Sư Ốc Sên."),
    ("Sam's Band (heavy)", "Ban Nhạc Sam (Rock Nặng)", "Ban Nhạc Của Sam (Rock Nặng)", "Như Ban Nhạc Của Sam (Nhạc Điện Tử)."),
    ("Sam's Band (poppy)", "Ban Nhạc Sam (Nhạc Pop)", "Ban Nhạc Của Sam (Nhạc Pop)", "Như trên."),
    ("Sam's Band (Bluegrass)", "Ban Nhạc Sam (Bluegrass)", "Ban Nhạc Của Sam (Bluegrass)", "Như trên."),
    ("Mountain Troll", "Chằn Tinh Núi", "Quỷ Núi", "Tránh trùng Chằn Tinh (Orc)."),
    ("Carrot Stick", "Gậy Cà-rốt", "Que Cà Rốt", "Que cà rốt (đồ ăn vặt)."),
    ("Hot Mustard", "Mù-tạt Cay Nóng", "Mù Tạt Cay", "Bỏ gạch nối."),
    ("Transmute (Fe)", "Chuyển hóa (Fe)", "Chuyển Hóa (Fe)", "Viết hoa."),
    ("Transmute (Au)", "Chuyển hóa (Au)", "Chuyển Hóa (Au)", "Viết hoa."),
    ("Secret Notes", "Mật Thư", "Ghi Chú Bí Mật", "Vật phẩm và wiki đều là Ghi Chú Bí Mật; Mật Thư không có trên wiki."),
    ("Ghost Invasion", "Xâm Lược Ma Quỷ", "Ma Quỷ Xâm Lược", "Bốn hiệu ứng cùng kiểu."),
    ("Serpent Invasion", "Cuộc Xâm Lược Rắn", "Rắn Xâm Lược", "Như trên."),
    ("Skeleton Invasion", "Cuộc Xâm Lược Xương", "Bộ Xương Xâm Lược", "Như trên."),
    ("Bat Invasion", "Cuộc Xâm Lược Dơi", "Dơi Xâm Lược", "Như trên."),
    ("No Effect", "Không Ảnh Hưởng", "Không Hiệu Ứng", "Khớp mô tả."),
    ("Slime Gatherer", "Thu hoạch Slime", "Thu Gom Slime", "Gatherer = thu gom."),
    ("The Rise And Fall Of Planet Yazzo", "Hành tinh Yazzo - Trỗi dậy và Diệt vong", "Sự Trỗi Dậy Và Sụp Đổ Của Hành Tinh Yazzo", "Tên sách viết hoa; Fall = sụp đổ."),
]:
    r(en, {cu: moi}, ly, chi_ten=True)
# --- Lan sang thoại có từ gốc
r("Statue Of Uncertainty", {"Tượng Của Sự Bất Nhất": "Tượng Bất Định"}, "Uncertainty = bất định.")
r("Night Terrors", {"Hắc Điện Khủng Bố": "Hắc Điện Ác Mộng"}, "Khủng bố = terrorism, sai nghĩa.")
r("Syrup", {"Si-rô Anh Đào": "Xi-rô Anh Đào", "Si-rô": "Xi-rô", "si-rô": "xi-rô"}, "Một cách viết Xi-rô.")
r("syrup", {"Si-rô": "Xi-rô", "si-rô": "xi-rô"}, "Như trên.")
r("leek", {"tỏi tây": "hành ba-rô"}, "Giữ Hành Ba-rô như tên vật phẩm game và wiki (31 chỗ).")
r("*gasp*", {"*ngạc nhiên*": "*há hốc*", "*sững sờ*": "*há hốc*"}, "Phiên 2 đã thống nhất.")
# --- Chỉ sửa wiki
r("forest spirits", {"Linh Hồn Rừng": "Tinh Linh Rừng", "linh hồn rừng": "tinh linh rừng"}, "Wiki trang Junimo và thoại game dùng tinh linh rừng.")
r("bath house", {"nhà tắm hơi": "nhà tắm công cộng", "Nhà Tắm Hơi": "Nhà Tắm Công Cộng"}, "Thư pennySpa và wiki gọi nhà tắm công cộng.")
