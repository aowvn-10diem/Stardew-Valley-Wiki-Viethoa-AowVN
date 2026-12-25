# Mo ta boi canh tung file / nhom file cho doi dich (kenh hien thi, ai noi, luu y)
import re
SPECIFIC = {
 'Data/Achievements': ('Thành tựu', 'Tên + mô tả thành tựu (menu Thành tựu). Bản ghi ngăn bằng "^": trường 0 = tên, 1 = mô tả.', 'Tên ngắn, Title Case như bảng Danh hiệu.'),
 'Data/Boots': ('Giày', 'Bản ghi "/": trường 1 = mô tả (tooltip), trường cuối = tên hiển thị. Trường 0 là tên nội bộ, KHÔNG dịch.', 'Tên vừa ô tooltip.'),
 'Data/Bundles': ('Gói Nhà Văn Hóa', 'Bản ghi "/": trường cuối = tên gói hiển thị trong menu gói.', 'Tên gói không kèm chữ "Gói" (game tự ghép "Gói {0}").'),
 'Data/CookingRecipes': ('Công thức nấu ăn', 'Trường cuối = tên công thức hiển thị (EN để trống: game tự lấy tên món).', 'Nếu điền phải trùng tên món ở Strings/Objects.'),
 'Data/CraftingRecipes': ('Công thức chế tạo', 'Như CookingRecipes.', 'Trùng tên vật phẩm.'),
 'Data/EngagementDialogue': ('Thoại đính hôn', 'NPC nói sau khi người chơi cầu hôn, trước đám cưới. Key = <NPC><0|1>.', 'Xưng hô giai đoạn hẹn hò → cưới (anh/em).'),
 'Data/ExtraDialogue': ('Thoại phụ', 'Câu thoại đặc biệt theo tình huống (mua đồ, tặng quà, sự kiện nhỏ). Key thường có tên NPC.', ''),
 'Data/Monsters': ('Quái vật', 'Trường cuối = tên quái hiển thị; còn lại là chỉ số chiến đấu.', ''),
 'Data/NPCGiftTastes': ('Sở thích quà', 'Key = NPC; trường chẵn (0,2,4,6,8) = câu NPC nói khi nhận quà yêu/thích/ghét/rất ghét/bình thường; trường lẻ = ID vật phẩm (không dịch). Key Universal_* chỉ có ID.', 'Giọng NPC theo bảng xưng hô.'),
 'Data/Quests': ('Nhiệm vụ cốt truyện', 'Bản ghi "/": trường 1 = tiêu đề, 2 = mô tả, 3 = mục tiêu (hiện trong Nhật ký), trường sau có thể là lời nhắn khi hoàn thành.', 'Tiêu đề Title Case; mục tiêu là chỉ dẫn gameplay → rõ ràng, không văn hoa.'),
 'Data/SecretNotes': ('Ghi chú bí mật & mảnh nhật ký', 'Mẩu giấy người chơi nhặt được; "^" = xuống dòng. Nhiều ghi chú là gợi ý giải đố (giữ đủ manh mối).', 'Chức năng chỉ dẫn quan trọng hơn văn phong.'),
 'Data/TV/CookingChannel': ('TV: Kênh nấu ăn (The Queen of Sauce)', 'Lời dẫn chương trình nấu ăn trên TV, mỗi tuần một món.', 'Giọng MC truyền hình.'),
 'Data/TV/TipChannel': ('TV: Kênh mẹo nông trại', 'Mẹo gameplay đọc trên TV.', 'Chức năng chỉ dẫn.'),
 'Data/hats': ('Mũ', 'Bản ghi "/": trường 1 = mô tả, trường 5 = tên hiển thị; trường 0 là tên nội bộ.', ''),
 'Data/mail': ('Thư', 'Thư trong hộp thư. "^" = xuống dòng, "[#]Tiêu đề" ở cuối = tiêu đề thư, "%item ... %%" = vật phẩm đính kèm (không dịch). Người gửi thường ký tên cuối thư.', 'Xưng hô theo người gửi (bảng XungHo). Thư không giới hạn cứng, game tự sang trang.'),
 'Strings/1_6_Strings': ('Chuỗi bản 1.6', 'Nội dung mới của bản 1.6: Lễ Hội Sa Mạc, Tinh thông, sách, đảo, thoại mới... lẫn UI.', 'Đọc key để biết kênh.'),
 'Strings/BigCraftables': ('Máy & đồ lớn', '<Tên>_Name = tên, <Tên>_Description = mô tả tooltip.', 'Tên ngắn.'),
 'Strings/Buildings': ('Công trình', 'Tên + mô tả công trình ở menu Robin/Wizard.', 'Khớp bảng Công trình (Notion).'),
 'Strings/BundleNames': ('Tên gói', 'Tên gói ở Nhà Văn Hóa.', 'Không thêm tiền tố "Gói": game tự ghép "Gói {0}".'),
 'Strings/Characters': ('Chuỗi nhân vật', 'Quan hệ (Relative_Mom...), điện thoại, chuỗi liên quan NPC.', ''),
 'Strings/EnchantmentNames': ('Phù phép', 'Tên phù phép công cụ/vũ khí.', 'Ngắn.'),
 'Strings/Events': ('Chuỗi sự kiện', 'Chuỗi dùng trong sự kiện/lễ hội gọi từ code.', ''),
 'Strings/FarmAnimals': ('Vật nuôi', 'Tên + mô tả vật nuôi (cửa hàng Marnie).', ''),
 'Strings/Furniture': ('Nội thất', 'Tên nội thất.', 'Ngắn; mẫu "Chân dung X".'),
 'Strings/Lexicon': ('Từ vựng ghép', 'Từ ghép vào câu khác (mùa, danh từ chung...). Thay đổi có thể làm sai câu ghép.', 'Xem chuỗi dùng nó trước khi dịch.'),
 'Strings/Locations': ('Chuỗi địa điểm', 'Thông báo khi tương tác vật thể trên bản đồ (bảng, tủ, NPC đặc biệt như Gourmand).', ''),
 'Strings/MovieConcessions': ('Đồ ăn rạp phim', 'Tên + mô tả đồ ăn vặt ở rạp.', ''),
 'Strings/MovieReactions': ('Phản ứng xem phim', 'NPC nói trước/trong/sau khi xem phim cùng người chơi.', 'Giọng NPC.'),
 'Strings/Movies': ('Phim', 'Tên phim, mô tả, lời thoại từng cảnh phim.', 'Tên phim Title Case.'),
 'Strings/NPCNames': ('Tên NPC', 'Tên hiển thị của NPC. Đa số giữ nguyên (Notion: không dịch tên riêng).', 'Ngoại lệ đã dịch: xem cột vi.'),
 'Strings/Notes': ('Ghi chú/sách', 'Sách đọc được, ghi chú trên bản đồ.', ''),
 'Strings/Objects': ('Vật phẩm', '<Tên>_Name = tên, <Tên>_Description = mô tả tooltip. Gồm cây trồng, cá, khoáng, món ăn...', 'Tên phải khớp bảng ThuatNgu; ảnh hưởng mọi câu nhắc vật phẩm.'),
 'Strings/Pants': ('Quần', 'Tên + mô tả.', ''),
 'Strings/Quests': ('Chuỗi nhiệm vụ', 'Chuỗi nhiệm vụ bổ sung.', ''),
 'Strings/Shirts': ('Áo', 'Tên + mô tả.', ''),
 'Strings/SimpleNonVillagerDialogues': ('Thoại NPC phụ', 'Thoại của nhân vật không phải dân làng.', ''),
 'Strings/SpecialOrderStrings': ('Đơn đặt hàng đặc biệt', 'Tên, mô tả, mục tiêu đơn trên bảng "Đơn Đặt Hàng Đặc Biệt" và đơn của Ngài Qi.', 'Mục tiêu là chỉ dẫn gameplay.'),
 'Strings/SpeechBubbles': ('Bong bóng thoại', 'Chữ hiện trên đầu NPC khi đi ngang (không mở hộp thoại).', 'RẤT ngắn, 1 dòng.'),
 'Strings/StringsFromCSFiles': ('Chuỗi từ mã nguồn', 'Chuỗi lấy từ code C# (key = <File>.cs.<số>): UI, thông báo, thoại hệ thống, Mad Libs (Dialogue.cs.681–759), tên ngẫu nhiên...', 'Key cho biết file code → đoán kênh hiển thị. Mad Libs xem Notion trang 12.'),
 'Strings/StringsFromMaps': ('Chuỗi trên bản đồ', 'Chữ khi tương tác bảng hiệu, sách, đồ vật trên bản đồ.', ''),
 'Strings/Tools': ('Công cụ', 'Tên + mô tả công cụ theo cấp.', 'Mẫu tên công cụ theo cấp (Notion).'),
 'Strings/UI': ('Giao diện', 'Nút, menu, tooltip, thông báo hệ thống.', 'Nút/nhãn rất hạn chế độ dài (ví dụ đã tràn: Agriculturist).'),
 'Strings/Weapons': ('Vũ khí', 'Tên + mô tả vũ khí.', ''),
 'Strings/WorldMap': ('Bản đồ thế giới', 'Nhãn vùng trên bản đồ.', 'Quy tắc viết hoa địa danh (Notion tr.5).'),
 'Strings/animationDescriptions': ('Mô tả hoạt cảnh', 'Chữ hiện khi NPC làm hoạt cảnh.', ''),
 'Strings/credits': ('Danh đề', 'Danh sách người làm game. Tên người giữ nguyên, chỉ dịch tiêu đề vai trò.', 'Không dịch tên người.'),
 'Dialogue/rainy': ('Thoại ngày mưa', 'Key = tên NPC: câu nói chung ngày mưa.', 'Không gian: trời mưa.'),
 'Dialogue/MarriageDialogue': ('Thoại hôn nhân chung', 'Câu dùng chung cho mọi vợ/chồng (khi NPC không có câu riêng).', 'Xưng hô vợ chồng trung tính theo ${nam^nữ}$.'),
}
TECH = {'Data/AquariumFish':'Dữ liệu bể cá (kỹ thuật)','Data/ChairTiles':'Ô ghế ngồi (kỹ thuật)','Data/Fish':'Thông số cá (tên hiển thị lấy từ Strings/Objects)','Data/Furniture':'Thông số nội thất (tên lấy từ Strings/Furniture)','Data/HairData':'Kiểu tóc (kỹ thuật)','Data/PaintData':'Bảng màu sơn (kỹ thuật)','Data/animationDescriptions':'Khung hoạt cảnh (chữ lấy từ Strings/animationDescriptions)'}
def describe(f, custom):
    if custom: return ('Dữ liệu kiểu riêng 1.6', 'Không có chữ hiển thị trực tiếp: mọi tên/mô tả trỏ sang Strings/* qua [LocalizedText ...]. KHÔNG dịch file này.', 'Giữ nguyên file gốc của game.')
    if f in TECH: return ('Dữ liệu kỹ thuật', TECH[f] + '. Không có chữ cần dịch.', 'Không dịch.')
    if f in SPECIFIC: return SPECIFIC[f]
    b = f.split('/')[-1]
    if f.startswith('Dialogue/MarriageDialogue'):
        n = b.replace('MarriageDialogue', '')
        return (f'Thoại hôn nhân: {n}', f'Câu {n.replace("Roommate","")} nói khi đã cưới/sống chung với người chơi. Key theo bảng hôn nhân (Indoor_Day, Rainy_Night, Good_/Bad_, OneKid...).', 'Roommate = bạn cùng nhà, KHÔNG dùng giọng vợ chồng.' if 'Roommate' in n else 'Xưng hô giai đoạn vợ chồng.')
    if f.startswith('Dialogue/'):
        return (f'Thoại hằng ngày: {b}', f'Câu {b} nói khi người chơi bắt chuyện. Key cho biết ngày/mùa/thứ/số tim/địa điểm/chủ đề (xem bảng MauKey).', 'Xưng hô đổi theo mức tim (bảng XungHo).')
    if f.startswith('Strings/schedules/'):
        return (f'Thoại lịch trình: {b}', f'Câu {b} nói tại điểm dừng trong lịch trình hằng ngày (đang ở đâu, làm gì).', 'Khớp nơi NPC đứng & thời tiết.')
    if f.startswith('Data/Events/'):
        return (f'Sự kiện ở {b}', 'Kịch bản cắt cảnh. Bảng chỉ đưa phần chữ trong ngoặc kép (và quickQuestion); khung lệnh nằm ngoài bảng. Cột nguoi_noi lấy từ lệnh speak/textAboveHead/end dialogue.', 'Xác định người nghe (NPC hay người chơi) từ câu trước/sau; tra bảng XungHo_NPC_NPC.')
    if f.startswith('Data/Festivals/'):
        return (f'Lễ hội {b}', 'Key <NPC>[_y2|_spouse] = câu NPC nói khi người chơi bắt chuyện ở lễ hội (_y2: năm 2 trở đi; _spouse: khi là vợ/chồng). Key set-up/mainEvent = kịch bản (đã tách phần chữ).', 'Bối cảnh đám đông, ngày hội.')
    return ('', '', '')
