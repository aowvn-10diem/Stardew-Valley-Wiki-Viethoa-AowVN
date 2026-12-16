// Lớp giả để kiểm công cụ vá. KHÔNG phải mã game thật.
namespace StardewValley.Menus;

public class TitleMenu
{
    public bool ShouldShowCoopButton()
    {
        var hidden = System.Environment.GetEnvironmentVariable("HIDE") != null;
        return !hidden && false;
    }

    public string FarmLabel() => "Farm";
}
