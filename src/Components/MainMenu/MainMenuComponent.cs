using System.Numerics;
using Components.TopPanel.TokenLoader;
using ImGuiNET;
using P2PVTT.Events;
using Silk.NET.OpenGL;

namespace P2PVTT.Components.MainMenu;

public class MainMenuComponent
{
    public event EventHandler<TokenCreatedEvent>? TokenCreated;

    private const string DemoPopupName = "Demo";
    private TokenLoaderComponent? _tokenLoader;
    private GL _gl;

    public MainMenuComponent(GL gl)
    {
        _gl = gl;
    }

    public void Render(int width, int height, int x, int y)
    {
        ImGui.SetNextWindowPos(new Vector2(x, y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(width, height), ImGuiCond.Always);

        ImGui.PushStyleVar(
            ImGuiStyleVar.WindowPadding,
            new Vector2(8, height / 2 - UsefulVars.PredictedButtonHeight * 0.5f)
        );
        ImGui.Begin(
            "Top Panel",
            ImGuiWindowFlags.NoScrollbar
                | ImGuiWindowFlags.NoScrollWithMouse
                | ImGuiWindowFlags.NoResize
                | ImGuiWindowFlags.NoTitleBar
                | ImGuiWindowFlags.NoMove
        );
        ImGui.PopStyleVar();

        RenderDemoWindow();

        ImGui.SameLine();

        RenderTokenLoader();

        ImGui.End();
    }

    private void RenderTokenLoader()
    {
        var openTokens = false;

        if (ImGui.Button("Load Token"))
        {
            openTokens = true;

            if (_tokenLoader == null)
            {
                _tokenLoader = new TokenLoaderComponent(_gl, new Services.TextureLoader(_gl));
                _tokenLoader.TokenCreated += TokenCreated;
            }
        }

        if (_tokenLoader?.Render(openTokens, 550, 600) is false)
        {
            _tokenLoader = null;
        }
    }

    private void RenderDemoWindow()
    {
        if (ImGui.Button("Show Demo"))
        {
            ImGui.OpenPopup(DemoPopupName);
        }

        if (ImGui.IsPopupOpen(DemoPopupName))
        {
            ImGui.SetNextWindowPos(UsefulVars.Center, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        }

        if (ImGui.BeginPopup(DemoPopupName))
        {
            ImGui.ShowDemoWindow();
            ImGui.EndPopup();
        }
    }
}
