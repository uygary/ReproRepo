using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ParticleTestbed.Particles;

namespace ParticleTestbed;

public class Game1 : Microsoft.Xna.Framework.Game
{
    private const float BurstIntervalSeconds = 0.75f;
    private const int ExplosionParticlesPerBurst = 60;
    private const int SmokeParticlesPerBurst = 25;

    private readonly GraphicsDeviceManager _graphics;
    private readonly Random _random = new Random();

    private SpriteBatch _spriteBatch = null!;
    private SmokeParticleSystem _smokeParticles = null!;
    private FireParticleSystem _fireParticles = null!;
    private ExplosionFireParticleSystem _explosionParticles = null!;

    private ParticleEmitter _orbitFireEmitter = null!;
    private ParticleEmitter _orbitSmokeEmitter = null!;

    private float _burstTimer;
    private float _orbitAngle;
    private KeyboardState _previousKeyboardState;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        _smokeParticles = new SmokeParticleSystem(GraphicsDevice, Content);
        _smokeParticles.Initialize();

        _fireParticles = new FireParticleSystem(GraphicsDevice, Content);
        _fireParticles.Initialize();

        _explosionParticles = new ExplosionFireParticleSystem(GraphicsDevice, Content);
        _explosionParticles.Initialize();

        Vector3 initialOrbitPos = GetOrbitPosition(0f);
        _orbitFireEmitter = new ParticleEmitter(_fireParticles, 75f, initialOrbitPos);
        _orbitSmokeEmitter = new ParticleEmitter(_smokeParticles, 25f, initialOrbitPos);

        // Spawn an initial burst right away so particles are visible on frame 1.
        SpawnPeriodicBurst(Vector3.Zero);
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keyboardState = Keyboard.GetState();

#if !__IOS__
        // Exit the game if the Back button (GamePad) or Escape key (Keyboard) is pressed.
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || keyboardState.IsKeyDown(Keys.Escape))
        {
            Exit();
        }
#endif

        float deltaSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Orbiting continuous emitter that periodically spawns fire and smoke particles along a circle.
        _orbitAngle += deltaSeconds * 1.6f;
        Vector3 orbitPosition = GetOrbitPosition(_orbitAngle);
        _orbitFireEmitter.Update(gameTime, orbitPosition);
        _orbitSmokeEmitter.Update(gameTime, orbitPosition);

        // Periodic burst spawner that triggers new bursts at regular intervals.
        _burstTimer += deltaSeconds;
        while (_burstTimer >= BurstIntervalSeconds)
        {
            _burstTimer -= BurstIntervalSeconds;

            Vector3 burstPosition = new Vector3(
                MathHelper.Lerp(-2.2f, 2.2f, (float)_random.NextDouble()),
                MathHelper.Lerp(-0.8f, 1.2f, (float)_random.NextDouble()),
                MathHelper.Lerp(-1.5f, 1.5f, (float)_random.NextDouble()));

            SpawnPeriodicBurst(burstPosition);
        }

        // Allow Spacebar to manually spawn an immediate burst at the center.
        if (keyboardState.IsKeyDown(Keys.Space) && !_previousKeyboardState.IsKeyDown(Keys.Space))
        {
            SpawnPeriodicBurst(Vector3.Zero);
        }

        _previousKeyboardState = keyboardState;

        _smokeParticles.Update(gameTime);
        _fireParticles.Update(gameTime);
        _explosionParticles.Update(gameTime);

        base.Update(gameTime);
    }

    private void SpawnPeriodicBurst(Vector3 position)
    {
        for (int i = 0; i < ExplosionParticlesPerBurst; i++)
        {
            _explosionParticles.AddParticle(position, Vector3.Zero);
        }

        for (int i = 0; i < SmokeParticlesPerBurst; i++)
        {
            _smokeParticles.AddParticle(position, Vector3.Zero);
        }
    }

    private static Vector3 GetOrbitPosition(float angle)
    {
        const float radius = 2.0f;
        return new Vector3(
            (float)Math.Cos(angle) * radius,
            -0.75f + (float)Math.Sin(angle * 2f) * 0.25f,
            (float)Math.Sin(angle) * radius);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(18, 22, 34));

        Matrix view = Matrix.CreateLookAt(
            new Vector3(0f, 1.8f, 8.0f),
            new Vector3(0f, 0.5f, 0f),
            Vector3.Up);

        Matrix projection = Matrix.CreatePerspectiveFieldOfView(
            MathHelper.PiOver4,
            GraphicsDevice.Viewport.AspectRatio,
            0.1f,
            100f);

        // Draw smoke first (alpha blended), followed by additive fire and explosion particles.
        _smokeParticles.SetCamera(view, projection);
        _smokeParticles.Draw();

        _fireParticles.SetCamera(view, projection);
        _fireParticles.Draw();

        _explosionParticles.SetCamera(view, projection);
        _explosionParticles.Draw();

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _smokeParticles?.Dispose();
        _fireParticles?.Dispose();
        _explosionParticles?.Dispose();
        _spriteBatch?.Dispose();

        base.UnloadContent();
    }
}
