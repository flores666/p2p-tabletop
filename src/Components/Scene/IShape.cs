using System.Numerics;

namespace P2PVTT.Components.Scene;

public interface IShape
{
    public void Draw();
    public void UpdateProjection(Matrix4x4 projection);
}
