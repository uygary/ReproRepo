using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ParticleTestbed.Particles;

/// <summary>
/// Custom vertex structure for drawing GPU-animated particles with ParticleEffect.fx.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ParticleVertex : IVertexType
{
    public Short2 Corner;
    public Vector3 Position;
    public Vector3 Velocity;
    public Color Random;
    public float Time;

    public static readonly VertexDeclaration VertexDeclaration = new VertexDeclaration(
        new VertexElement(0, VertexElementFormat.Short2, VertexElementUsage.Position, 0),
        new VertexElement(4, VertexElementFormat.Vector3, VertexElementUsage.Position, 1),
        new VertexElement(16, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(28, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(32, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 0)
    );

    VertexDeclaration IVertexType.VertexDeclaration => VertexDeclaration;

    public const int SizeInBytes = 36;

    public override string ToString()
    {
        return $"Corner:{Corner}, Position:{Position}, Velocity:{Velocity}, Random:{Random}, Time:{Time}";
    }
}
