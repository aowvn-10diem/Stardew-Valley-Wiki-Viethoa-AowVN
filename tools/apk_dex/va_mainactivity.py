"""Vá MainActivity.smali của APK Stardew Valley Android 1.6.15.3:
1. Bỏ mã do gói APK Award chèn vào onCreate: UnityPIayerNativeActivity.Init (toast "APKAWARD.COM",
   com.savegame.SavesRestoringPortable) và onEvent() (hộp thoại "MOD Update Available" mở an1build.com).
2. Mở co-op mặc định: ghi khóa SharedPreferences "unlocked_multiplayer" = true trước khi game khởi động.
   Game1 đọc đúng khóa này (Game1.UnlockedMultiplayer); bình thường chỉ mở bằng mẹo bấm lá cây
   trên logo theo thứ tự U U D D L R L R.

Dùng (cần Java, smali/baksmali 2.5.2):
  java -cp "lib/*" org.jf.baksmali.Main d classes.dex -o out
  python3 -I tools/apk_dex/va_mainactivity.py out/com/chucklefish/stardewvalley/MainActivity.smali
  java -cp "lib/*" org.jf.smali.Main a out -o classes.dex --api 21
  rồi đưa classes.dex vào thư mục bổ sung của tools/build_apk_vi.py (đường dẫn gốc APK).
"""
import sys
OLD = """    .registers 3

    move-object/from16 v0, p0

    invoke-static {v0}, Lcom/android/unityengine/UnityPIayerNativeActivity;->Init(Landroid/content/Context;)V

    invoke-virtual {p0}, Lcom/chucklefish/stardewvalley/MainActivity;->onEvent()V

    invoke-direct {p0, p1}, Lcom/chucklefish/stardewvalley/MainActivity;->n_onCreate(Landroid/os/Bundle;)V"""
NEW = """    .registers 5

    # AowVN: bo ma chen cua goi APK Award; mo co-op mac dinh
    invoke-static {p0}, Landroid/preference/PreferenceManager;->getDefaultSharedPreferences(Landroid/content/Context;)Landroid/content/SharedPreferences;

    move-result-object v0

    invoke-interface {v0}, Landroid/content/SharedPreferences;->edit()Landroid/content/SharedPreferences$Editor;

    move-result-object v0

    const-string v1, "unlocked_multiplayer"

    const/4 v2, 0x1

    invoke-interface {v0, v1, v2}, Landroid/content/SharedPreferences$Editor;->putBoolean(Ljava/lang/String;Z)Landroid/content/SharedPreferences$Editor;

    move-result-object v0

    invoke-interface {v0}, Landroid/content/SharedPreferences$Editor;->commit()Z

    invoke-direct {p0, p1}, Lcom/chucklefish/stardewvalley/MainActivity;->n_onCreate(Landroid/os/Bundle;)V"""
p = sys.argv[1]; s = open(p).read()
if 'unlocked_multiplayer' in s:
    sys.exit('Đã vá rồi')
assert OLD in s, 'onCreate không khớp bản 1.6.15.3 APK Award, không vá'
open(p, 'w').write(s.replace(OLD, NEW)); print('đã vá', p)
