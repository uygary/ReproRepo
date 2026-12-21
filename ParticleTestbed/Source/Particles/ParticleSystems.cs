using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ParticleTestbed.Particles;

/// <summary>
/// Fire particle system preset adapted from VikingSource (Fire.cs).
/// </summary>
public class FireParticleSystem : ParticleSystem
{
    public FireParticleSystem(GraphicsDevice graphicsDevice, ContentManager content)
        : base(graphicsDevice, content)
    {
    }

    protected override void InitializeSettings(ParticleSettings settings)
    {
        settings.TextureName = "Texture/particle3";
        settings.MaxParticles = 2400;

        settings.Duration = TimeSpan.FromSeconds(1.2);
        settings.DurationRandomness = 1f;

        settings.Gravity = new Vector3(0f, 1.2f, 0f);

        settings.MinStartSize = 0.25f;
        settings.MaxStartSize = 0.65f;

        settings.MinEndSize = 0.5f;
        settings.MaxEndSize = 1.3f;

        const float speed = 0.6f;
        settings.EmitterVelocitySensitivity = 0.15f;
        settings.EndVelocity = 0.75f;

        settings.MinHorizontalVelocity = -speed;
        settings.MaxHorizontalVelocity = speed;

        settings.MinVerticalVelocity = 0f;
        settings.MaxVerticalVelocity = speed;

        settings.MinColor = new Color(200, 0, 0, 140);
        settings.MaxColor = new Color(255, 245, 104, 180);

        settings.BlendState = BlendState.Additive;
    }
}

/// <summary>
/// Smoke plume particle system preset adapted from VikingSource (Smoke.cs).
/// </summary>
public class SmokeParticleSystem : ParticleSystem
{
    public SmokeParticleSystem(GraphicsDevice graphicsDevice, ContentManager content)
        : base(graphicsDevice, content)
    {
    }

    protected override void InitializeSettings(ParticleSettings settings)
    {
        settings.TextureName = "Texture/particle3";
        settings.MaxParticles = 4000;

        settings.Duration = TimeSpan.FromSeconds(4.0);
        settings.DurationRandomness = 1.5f;

        settings.MinRotateSpeed = -1f;
        settings.MaxRotateSpeed = 1f;

        const float xzSpeed = 0.45f;
        settings.EmitterVelocitySensitivity = 0.1f;
        settings.MinHorizontalVelocity = -xzSpeed;
        settings.MaxHorizontalVelocity = xzSpeed;

        settings.MinVerticalVelocity = 0.2f;
        settings.MaxVerticalVelocity = xzSpeed * 2.5f;

        settings.EndVelocity = 0.75f;
        settings.Gravity = new Vector3(0.25f, 0.7f, -0.15f);

        settings.MinStartSize = 0.35f;
        settings.MaxStartSize = 0.6f;

        settings.MinEndSize = 1.1f;
        settings.MaxEndSize = 2.0f;

        const byte darkSmoke = 90;
        const byte lightSmoke = 170;
        settings.MinColor = new Color(darkSmoke, darkSmoke, darkSmoke, (byte)160);
        settings.MaxColor = new Color(lightSmoke, lightSmoke, lightSmoke, (byte)200);

        settings.BlendState = BlendState.NonPremultiplied;
    }
}

/// <summary>
/// Explosion burst particle system preset adapted from VikingSource (ExplosionFire.cs).
/// </summary>
public class ExplosionFireParticleSystem : ParticleSystem
{
    public ExplosionFireParticleSystem(GraphicsDevice graphicsDevice, ContentManager content)
        : base(graphicsDevice, content)
    {
    }

    protected override void InitializeSettings(ParticleSettings settings)
    {
        settings.TextureName = "Texture/particle3";
        settings.MaxParticles = 2400;

        settings.Duration = TimeSpan.FromSeconds(1.2);
        settings.DurationRandomness = 1f;

        settings.MinStartSize = 0.3f;
        settings.MaxStartSize = 0.9f;

        settings.MinEndSize = 1.4f;
        settings.MaxEndSize = 2.6f;

        settings.Gravity = new Vector3(0f, 0.4f, 0f);
        settings.EndVelocity = 0.15f;

        const float speed = 3.2f;
        settings.MinHorizontalVelocity = -speed;
        settings.MaxHorizontalVelocity = speed;

        settings.MinVerticalVelocity = -speed * 0.5f;
        settings.MaxVerticalVelocity = speed;

        const float rotation = 2f;
        settings.MinRotateSpeed = -rotation;
        settings.MaxRotateSpeed = rotation;

        settings.MinColor = new Color(220, 30, 0, 140);
        settings.MaxColor = new Color(255, 245, 104, 200);

        settings.BlendState = BlendState.Additive;
    }
}
