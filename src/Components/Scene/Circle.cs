using System.Numerics;
using Silk.NET.OpenGL;

namespace P2PVTT.Components.Scene;

public class Circle : IShape, IDisposable
{
    private GL _gl;

    private const string _fragmentShaderCode = """
        #version 430 core

        layout (location = 0) in vec3 FragPos;

        uniform float CenterX;
        uniform float CenterY;
        uniform float CircleRadius;
        uniform vec4 Color;
        uniform sampler2D Texture;
        uniform uint TextureSet;

        out vec4 FragColor;

        void main()
        {
            float distanceToCenter = distance(FragPos.xy, vec2(CenterX, CenterY));
            if (distanceToCenter <= CircleRadius)
            {
                if (TextureSet == 1)
                {
                    float innerRadius = CircleRadius * 0.95f;
                    if (distanceToCenter <= innerRadius)
                    {
                        float u = (FragPos.x - CenterX + innerRadius) / (innerRadius * 2);
                        float v = (-FragPos.y - CenterY + innerRadius) / (innerRadius * 2);
                        vec4 texColor = texture(Texture, vec2(u, v));
                        FragColor = texColor;

                        return;
                    }
               }

               FragColor = Color;
               return;
            }
                
            FragColor = vec4(1.0, 1.0, 1.0, 0.0);
        }
        """;
    private const string _vertexShaderCode = """
        #version 430 core

        layout (location = 0) in vec3 aPos;
        layout (location = 1) uniform mat4 projection;

        layout (location = 0) out vec3 FragPos;

        void main()
        {
            gl_Position = projection * vec4(aPos, 1.0);
            FragPos = aPos;
        }
        """;

    private uint _shaderProgram;

    private int _xLocation = int.MinValue;
    private int _yLocation = int.MinValue;
    private int _radiusLocation = int.MinValue;
    private int _colorLocation = int.MinValue;

    private uint _vbo;
    private uint _vao;
    private uint _ebo;

    private bool _disposed;
    private bool _initialized;

    private float _radius;
    private readonly Vector4 _color;
    private float _centerX;
    private float _centerY;
    private uint _texture;

    public Circle(GL gl, float centerX, float centerY, float radius, Vector4 color)
    {
        _gl = gl;
        _centerX = centerX;
        _centerY = centerY;
        _radius = radius;
        _color = color;

        Initialize();
    }

    public void Draw()
    {
        _gl.UseProgram(_shaderProgram);

        CutOffCircle();

        _gl.BindVertexArray(_vao);

        _gl.ActiveTexture(GLEnum.Texture2D);
        _gl.BindTexture(GLEnum.Texture2D, _texture);

        unsafe
        {
            _gl.DrawElements(GLEnum.Triangles, 3, GLEnum.UnsignedInt, null);
        }

        _gl.BindTexture(GLEnum.Texture2D, _texture);
        _gl.BindVertexArray(0);
    }

    private void Initialize()
    {
        if (_initialized)
            return;

        InitializeShaders();
        CreateShapes();

        _initialized = true;
    }

    private void CreateShapes()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_radius);

        var legLength = _radius * (2.0f + MathF.Sqrt(2.0f));

        var rightX = _centerX + _radius;
        var topY = _centerY + _radius;

        float[] vertices =
        {
            rightX,
            topY,
            UsefulVars.DefaultZCoordinate, // Vertex 0: Top-Right
            rightX,
            topY - legLength,
            UsefulVars.DefaultZCoordinate, // Vertex 1: Bottom-Right
            rightX - legLength,
            topY,
            UsefulVars.DefaultZCoordinate, // Vertex 2: Top-Left
        };

        uint[] indices =
        {
            0,
            1,
            2, // First Triangle (Top-Right, Bottom-Right, Top-Left)
        };

        _gl.GenVertexArrays(1, out _vao);
        _gl.GenBuffers(1, out _vbo);
        _gl.GenBuffers(1, out _ebo);

        _gl.BindVertexArray(_vao);

        _gl.BindBuffer(GLEnum.ArrayBuffer, _vbo);
        _gl.BufferData<float>(
            GLEnum.ArrayBuffer,
            sizeof(float) * (uint)vertices.Length,
            vertices.AsSpan(),
            GLEnum.StaticDraw
        );

        _gl.GetBufferParameter(GLEnum.ArrayBuffer, GLEnum.BufferSize, out int vboSize);
        _gl.BindBuffer(GLEnum.ElementArrayBuffer, _ebo);
        _gl.BufferData<uint>(
            GLEnum.ElementArrayBuffer,
            sizeof(uint) * (uint)indices.Length,
            indices.AsSpan(),
            GLEnum.StaticDraw
        );

        _gl.GetBufferParameter(GLEnum.ElementArrayBuffer, GLEnum.BufferSize, out int eboSize);

        _gl.VertexAttribPointer(0, 3, GLEnum.Float, false, 3 * sizeof(float), nint.Zero);
        _gl.EnableVertexAttribArray(0);

        _gl.BindVertexArray(0);
        _gl.BindBuffer(GLEnum.ArrayBuffer, 0);
        _gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
    }

    private void CutOffCircle()
    {
        if (
            _xLocation == int.MinValue
            || _yLocation == int.MinValue
            || _radiusLocation == int.MinValue
        )
        {
            _xLocation = _gl.GetUniformLocation(_shaderProgram, "CenterX");
            _yLocation = _gl.GetUniformLocation(_shaderProgram, "CenterY");
            _radiusLocation = _gl.GetUniformLocation(_shaderProgram, "CircleRadius");
            _colorLocation = _gl.GetUniformLocation(_shaderProgram, "Color");
        }

        if (_xLocation == -1 || _yLocation == -1 || _radiusLocation == -1 || _colorLocation == -1)
        {
            throw new InvalidOperationException("Circle uniforms were not found.");
        }

        _gl.Uniform1(_xLocation, _centerX);
        _gl.Uniform1(_yLocation, _centerY);
        _gl.Uniform1(_radiusLocation, _radius);
        _gl.Uniform4(_colorLocation, _color);
    }

    private void InitializeShaders()
    {
        var fragmentShader = _gl.CreateShader(GLEnum.FragmentShader);
        _gl.ShaderSource(fragmentShader, _fragmentShaderCode);
        _gl.CompileShader(fragmentShader);

        var shaderLog = _gl.GetShaderInfoLog(fragmentShader);
        if (!string.IsNullOrEmpty(shaderLog))
            Console.WriteLine("SHADER LOG: " + shaderLog);

        var vertexShader = _gl.CreateShader(GLEnum.VertexShader);
        _gl.ShaderSource(vertexShader, _vertexShaderCode);
        _gl.CompileShader(vertexShader);

        shaderLog = _gl.GetShaderInfoLog(vertexShader);
        if (!string.IsNullOrEmpty(shaderLog))
            Console.WriteLine("SHADER LOG: " + shaderLog);

        _shaderProgram = _gl.CreateProgram();
        _gl.AttachShader(_shaderProgram, fragmentShader);
        _gl.AttachShader(_shaderProgram, vertexShader);

        _gl.LinkProgram(_shaderProgram);

        _gl.GetProgram(_shaderProgram, GLEnum.LinkStatus, out int linkStatus);

        Console.WriteLine($"Program link status: {linkStatus}");
        var pLog = _gl.GetProgramInfoLog(_shaderProgram);
        if (!string.IsNullOrEmpty(pLog))
            Console.WriteLine($"Program log: {pLog}");

        _gl.DeleteShader(fragmentShader);
        _gl.DeleteShader(vertexShader);
    }

    public void UpdateProjection(Matrix4x4 projection)
    {
        var location = _gl.GetUniformLocation(_shaderProgram, "projection");
        if (location == -1)
        {
            throw new ArgumentException(
                "Location of the projection matrix not found in shader program"
            );
        }

        _gl.UseProgram(_shaderProgram);

        unsafe
        {
            _gl.UniformMatrix4(location, 1, false, (float*)&projection);
        }

        _gl.UseProgram(0);
    }

    public void SetTexture(uint textureId)
    {
        var location = _gl.GetUniformLocation(_shaderProgram, "Texture");
        if (location == -1)
        {
            throw new ArgumentException("Location of the texture is not found");
        }
        var setLoc = _gl.GetUniformLocation(_shaderProgram, "TextureSet");

        _gl.UseProgram(_shaderProgram);
        _gl.Uniform1(location, textureId);
        _gl.Uniform1(setLoc, 1u);
        _gl.UseProgram(0);

        _texture = textureId;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        if (_shaderProgram != 0)
            _gl.DeleteProgram(_shaderProgram);

        if (_vao != 0)
            _gl.DeleteVertexArray(_vao);

        if (_ebo != 0)
            _gl.DeleteBuffer(_ebo);

        if (_vbo != 0)
            _gl.DeleteBuffer(_vbo);

        if (_texture != 0)
            _gl.DeleteTexture(_texture);

        _texture = 0;
        _shaderProgram = 0;
        _vbo = 0;
        _vao = 0;
        _ebo = 0;

        _disposed = true;
    }
}
