using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ParticleTestbed.Particles;

/// <summary>
/// Tweakable options controlling the appearance and GPU animation of a particle system.
/// </summary>
public class ParticleSettings
{
    public string TextureName = "Texture/particle3";

    public int MaxParticles = 100;

    public TimeSpan Duration = TimeSpan.FromSeconds(1);

    public float DurationRandomness = 0f;

    public float EmitterVelocitySensitivity = 1f;

    public float MinHorizontalVelocity = 0f;
    public float MaxHorizontalVelocity = 0f;

    public float MinVerticalVelocity = 0f;
    public float MaxVerticalVelocity = 0f;

    public Vector3 Gravity = Vector3.Zero;

    public float EndVelocity = 1f;

    public Color MinColor = Color.White;
    public Color MaxColor = Color.White;

    public float MinRotateSpeed = 0f;
    public float MaxRotateSpeed = 0f;

    public float MinStartSize = 1f;
    public float MaxStartSize = 1f;

    public float MinEndSize = 1f;
    public float MaxEndSize = 1f;

    public BlendState BlendState = BlendState.NonPremultiplied;
}
