using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using DeepDungeon.Fsd.Dalamud;

namespace NewFolder3;

internal sealed class FsdWindow : Window
{
    private readonly FsdApplication _application;
    private readonly YAxisAdjustController _yAxis;

    public FsdWindow(FsdApplication application, YAxisAdjustController yAxis)
        : base("你是坏孩子###NewFolder3")
    {
        _application = application ?? throw new ArgumentNullException(nameof(application));
        _yAxis = yAxis ?? throw new ArgumentNullException(nameof(yAxis));
    }

    public override void Draw()
    {
        if (!ImGui.BeginTabBar("##FsdHostTabs"))
            return;

        if (ImGui.BeginTabItem("说明"))
        {
            _application.DrawCompanionSettings();
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();
            ImGui.TextWrapped("它也许可以帮助你挖到一些宝藏并成为死灵术士");
            ImGui.TextWrapped("请激活你所用输出插件的非战斗时主动攻击能力.\n请关闭任意其他插件的目标选择.\n请关闭任意其他插件的移动速度修正.");
            ImGui.TextWrapped("死灵术士需要强强PC, 请勿制限低帧");
            ImGui.EndTabItem();
        }

        if (ImGui.BeginTabItem("FSD"))
        {
            _application.DrawDeepDungeonFormalPanel();
            ImGui.Separator();
            ImGui.Text("通用辅助");
            _application.DrawGeneralAssistantSettings();
            _yAxis.DrawSettings();
            ImGui.EndTabItem();
        }

        ImGui.EndTabBar();
    }

}
