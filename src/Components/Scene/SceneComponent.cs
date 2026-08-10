using System.Numerics;
using ImGuiNET;
using P2PVTT.Events;
using Silk.NET.OpenGL;

namespace P2PVTT.Components.Scene;

public sealed class SceneComponent : IDisposable
{
    private readonly GL _gl;

    private uint _sceneFramebuffer;
    private uint _sceneColorTexture;
    private uint _sceneRenderBufferObject;

    private bool _disposed;
    private uint _frameWidth;
    private uint _frameHeight;

    private List<Circle> _circles;

    public SceneComponent(GL gl)
    {
        _gl = gl;
        _circles = new List<Circle>();
    }

    public void Render(int width, int height, int x, int y)
    {
        ImGui.SetNextWindowPos(new Vector2(x, y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(width, height), ImGuiCond.Always);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);

        bool isVisible = ImGui.Begin(
            "OpenGL scene",
            ImGuiWindowFlags.NoScrollbar
                | ImGuiWindowFlags.NoScrollWithMouse
                | ImGuiWindowFlags.NoResize
                | ImGuiWindowFlags.NoTitleBar
                | ImGuiWindowFlags.NoMove
        );

        ImGui.PopStyleVar();

        if (isVisible)
        {
            var availableSize = ImGui.GetContentRegionAvail();
            if (availableSize.X > 0 && availableSize.Y > 0)
            {
                InitializeFrame((uint)availableSize.X, (uint)availableSize.Y);
                DrawScene((uint)availableSize.X, (uint)availableSize.Y);

                ImGui.Image(
                    (nint)_sceneColorTexture,
                    availableSize,
                    new Vector2(0.0f, 1.0f),
                    new Vector2(1.0f, 0.0f)
                );
            }
        }

        ImGui.End();
    }

    private void DrawScene(uint width, uint height)
    {
        _gl.BindFramebuffer(GLEnum.Framebuffer, _sceneFramebuffer);
        _gl.Viewport(0, 0, width, height);

        _gl.ClearColor(0f, 0f, 0f, 0f);
        _gl.Clear(
            ClearBufferMask.ColorBufferBit
                | ClearBufferMask.DepthBufferBit
                | ClearBufferMask.StencilBufferBit
        );

        for (var i = 0; i < _circles.Count; i++)
        {
            _circles[i].Draw();
        }

        _gl.BindFramebuffer(GLEnum.Framebuffer, 0);
    }

    private void UpdateProjectionMatrix(uint width, uint height)
    {
        var projectionMatrix = CalculateProjectionMatrix(width, height);

        for (var i = 0; i < _circles.Count; i++)
        {
            _circles[i].UpdateProjection(projectionMatrix);
        }
    }

    private Matrix4x4 CalculateProjectionMatrix(uint width, uint height)
    {
        return Matrix4x4.CreatePerspectiveFieldOfView(
            Single.DegreesToRadians(90),
            (float)width / height,
            0.1f,
            40f
        );
    }

    private void InitializeFrame(uint width, uint height)
    {
        if (_sceneFramebuffer == 0)
        {
            CreateFramebuffer(width, height);

            _frameWidth = width;
            _frameHeight = height;
        }

        if (_frameWidth != width || _frameHeight != height)
        {
            ResizeFramebuffer(width, height);
            UpdateProjectionMatrix(width, height);

            _frameWidth = width;
            _frameHeight = height;
        }
    }

    private void ResizeFramebuffer(uint width, uint height)
    {
        _gl.BindFramebuffer(GLEnum.Framebuffer, _sceneFramebuffer);
        _gl.BindRenderbuffer(GLEnum.Renderbuffer, _sceneRenderBufferObject);
        _gl.BindTexture(GLEnum.Texture2D, _sceneColorTexture);

        _gl.TexImage2D(
            GLEnum.Texture2D,
            0,
            InternalFormat.Rgba,
            width,
            height,
            0,
            GLEnum.Rgba,
            GLEnum.UnsignedByte,
            Array.Empty<byte>()
        );

        _gl.RenderbufferStorage(GLEnum.Renderbuffer, GLEnum.Depth24Stencil8, width, height);

        if (_gl.CheckFramebufferStatus(GLEnum.Framebuffer) != GLEnum.FramebufferComplete)
        {
            throw new Exception("Framebuffer is not complete");
        }

        _gl.BindFramebuffer(GLEnum.Framebuffer, 0);
        _gl.BindTexture(GLEnum.Texture2D, 0);
        _gl.BindRenderbuffer(GLEnum.Renderbuffer, 0);
    }

    private void CreateFramebuffer(uint width, uint height)
    {
        _gl.GenFramebuffers(1, out _sceneFramebuffer);
        _gl.BindFramebuffer(GLEnum.Framebuffer, _sceneFramebuffer);

        _gl.GenTextures(1, out _sceneColorTexture);
        _gl.BindTexture(GLEnum.Texture2D, _sceneColorTexture);

        _gl.TexImage2D(
            GLEnum.Texture2D,
            0,
            InternalFormat.Rgba,
            width,
            height,
            0,
            GLEnum.Rgba,
            GLEnum.UnsignedByte,
            Array.Empty<byte>()
        );

        var linear = (int)GLEnum.Linear;
        _gl.TexParameterI(GLEnum.Texture2D, GLEnum.TextureMinFilter, ref linear);
        _gl.TexParameterI(GLEnum.Texture2D, GLEnum.TextureMagFilter, ref linear);

        _gl.FramebufferTexture2D(
            GLEnum.Framebuffer,
            GLEnum.ColorAttachment0,
            GLEnum.Texture2D,
            _sceneColorTexture,
            0
        );

        _gl.GenRenderbuffers(1, out _sceneRenderBufferObject);
        _gl.BindRenderbuffer(GLEnum.Renderbuffer, _sceneRenderBufferObject);
        _gl.RenderbufferStorage(GLEnum.Renderbuffer, GLEnum.Depth24Stencil8, width, height);
        _gl.FramebufferRenderbuffer(
            GLEnum.Framebuffer,
            GLEnum.DepthStencilAttachment,
            GLEnum.Renderbuffer,
            _sceneRenderBufferObject
        );

        if (_gl.CheckFramebufferStatus(GLEnum.Framebuffer) != GLEnum.FramebufferComplete)
        {
            throw new Exception("Framebuffer is not complete");
        }

        _gl.BindFramebuffer(GLEnum.Framebuffer, 0);
    }

    public void HandleTokenCreatedEvent(object? sender, TokenCreatedEvent e)
    {
        var circle = new Circle(_gl, 0, 0, 0.5f, new Vector4(1, 1, 1, 256));
        circle.SetTexture(e.TextureId);
        circle.UpdateProjection(CalculateProjectionMatrix(_frameWidth, _frameHeight));

        _circles.Add(circle);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        if (_sceneFramebuffer != 0)
            _gl.DeleteFramebuffer(_sceneFramebuffer);

        if (_sceneColorTexture != 0)
            _gl.DeleteTexture(_sceneColorTexture);

        if (_sceneRenderBufferObject != 0)
            _gl.DeleteRenderbuffer(_sceneRenderBufferObject);

        _sceneFramebuffer = 0;
        _sceneRenderBufferObject = 0;
        _sceneColorTexture = 0;

        for (var i = 0; i < _circles.Count; i++)
        {
            _circles[i].Dispose();
        }

        _disposed = true;
    }
}
