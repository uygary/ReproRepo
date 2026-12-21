using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ParticleTestbed.Particles;

/// <summary>
/// GPU-animated particle system driven by ParticleEffect.fx, ported from VikingSource.
/// </summary>
public abstract class ParticleSystem : IDisposable
{
    private const int VerticesPerParticle = 4;
    private const int IndicesPerParticle = 6;

    private static readonly Random SharedRandom = new Random();

    private readonly GraphicsDevice _graphicsDevice;
    private readonly ContentManager _content;
    private readonly ParticleSettings _settings = new ParticleSettings();

    private Effect _particleEffect = null!;
    private EffectParameter _effectTimeParameter = null!;
    private Texture2D _texture = null!;

    private ParticleVertex[] _particles = null!;
    private DynamicVertexBuffer _vertexBuffer = null!;
    private IndexBuffer _indexBuffer = null!;

    private int _firstActiveParticle;
    private int _firstNewParticle;
    private int _firstFreeParticle;
    private int _firstRetiredParticle;

    private float _currentTime;
    private int _drawCounter;

    protected ParticleSystem(GraphicsDevice graphicsDevice, ContentManager content)
    {
        _graphicsDevice = graphicsDevice;
        _content = content;
    }

    public void Initialize()
    {
        InitializeSettings(_settings);

        _particles = new ParticleVertex[_settings.MaxParticles * VerticesPerParticle];
        for (int i = 0; i < _settings.MaxParticles; i++)
        {
            _particles[i * VerticesPerParticle + 0].Corner = new Short2(-1, -1);
            _particles[i * VerticesPerParticle + 1].Corner = new Short2(1, -1);
            _particles[i * VerticesPerParticle + 2].Corner = new Short2(1, 1);
            _particles[i * VerticesPerParticle + 3].Corner = new Short2(-1, 1);
        }

        LoadContent();
    }

    protected abstract void InitializeSettings(ParticleSettings settings);

    private void LoadContent()
    {
        _particleEffect = _content.Load<Effect>("Shaders/ParticleEffect");
        _effectTimeParameter = _particleEffect.Parameters["CurrentTime"];
        _texture = _content.Load<Texture2D>(_settings.TextureName);

        UpdateParameters();

        _vertexBuffer = new DynamicVertexBuffer(
            _graphicsDevice,
            ParticleVertex.VertexDeclaration,
            _particles.Length,
            BufferUsage.WriteOnly);

        int[] indices = new int[_settings.MaxParticles * IndicesPerParticle];
        for (int i = 0; i < _settings.MaxParticles; i++)
        {
            indices[i * IndicesPerParticle + 0] = i * VerticesPerParticle + 0;
            indices[i * IndicesPerParticle + 1] = i * VerticesPerParticle + 1;
            indices[i * IndicesPerParticle + 2] = i * VerticesPerParticle + 2;

            indices[i * IndicesPerParticle + 3] = i * VerticesPerParticle + 0;
            indices[i * IndicesPerParticle + 4] = i * VerticesPerParticle + 2;
            indices[i * IndicesPerParticle + 5] = i * VerticesPerParticle + 3;
        }

        _indexBuffer = new IndexBuffer(
            _graphicsDevice,
            IndexElementSize.ThirtyTwoBits,
            indices.Length,
            BufferUsage.WriteOnly);
        _indexBuffer.SetData(indices);
    }

    public void UpdateParameters()
    {
        EffectParameterCollection parameters = _particleEffect.Parameters;

        parameters["Duration"].SetValue((float)_settings.Duration.TotalSeconds);
        parameters["DurationRandomness"].SetValue(_settings.DurationRandomness);
        parameters["Gravity"]?.SetValue(_settings.Gravity);
        parameters["EndVelocity"]?.SetValue(_settings.EndVelocity);
        parameters["MinColor"].SetValue(_settings.MinColor.ToVector4());
        parameters["MaxColor"].SetValue(_settings.MaxColor.ToVector4());
        parameters["RotateSpeed"].SetValue(new Vector2(_settings.MinRotateSpeed, _settings.MaxRotateSpeed));
        parameters["StartSize"].SetValue(new Vector2(_settings.MinStartSize, _settings.MaxStartSize));
        parameters["EndSize"].SetValue(new Vector2(_settings.MinEndSize, _settings.MaxEndSize));
        parameters["Texture"].SetValue(_texture);
    }

    public void Update(GameTime gameTime)
    {
        float deltaSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (deltaSeconds <= 0f)
        {
            return;
        }

        _currentTime += deltaSeconds;

        RetireActiveParticles();
        FreeRetiredParticles();

        bool noneActive = (_firstActiveParticle == _firstNewParticle);
        bool noneNew = (_firstNewParticle == _firstFreeParticle);
        bool noneRetired = (_firstRetiredParticle == _firstActiveParticle);

        if (noneActive && noneNew && noneRetired)
        {
            _currentTime = 0f;
            _drawCounter = 0;
        }
    }

    private void RetireActiveParticles()
    {
        float particleDuration = (float)_settings.Duration.TotalSeconds;

        while (_firstActiveParticle != _firstNewParticle)
        {
            float particleAge = _currentTime - _particles[_firstActiveParticle * VerticesPerParticle].Time;

            if (particleAge < particleDuration)
            {
                break;
            }

            _particles[_firstActiveParticle * VerticesPerParticle].Time = _drawCounter;

            _firstActiveParticle++;
            if (_firstActiveParticle >= _settings.MaxParticles)
            {
                _firstActiveParticle = 0;
            }
        }
    }

    private void FreeRetiredParticles()
    {
        const int SafetyFrames = 3;

        while (_firstRetiredParticle != _firstActiveParticle)
        {
            int age = _drawCounter - (int)_particles[_firstRetiredParticle * VerticesPerParticle].Time;

            if (age < SafetyFrames)
            {
                break;
            }

            _firstRetiredParticle++;
            if (_firstRetiredParticle >= _settings.MaxParticles)
            {
                _firstRetiredParticle = 0;
            }
        }
    }

    public void SetCamera(Matrix view, Matrix projection)
    {
        float aspectRatio = _graphicsDevice.Viewport.AspectRatio;
        EffectParameterCollection parameters = _particleEffect.Parameters;
        parameters["View"].SetValue(view);
        parameters["Projection"].SetValue(projection);
        parameters["ViewportScale"].SetValue(new Vector2(0.5f / aspectRatio, -0.5f));
    }

    public void Draw()
    {
        if (_firstNewParticle != _firstFreeParticle)
        {
            AddNewParticlesToVertexBuffer();
        }

        DrawParticleRange(_firstActiveParticle, _firstFreeParticle);

        _drawCounter++;
    }

    private void DrawParticleRange(int start, int end)
    {
        if (start != end)
        {
            UpdateParameters();

            _graphicsDevice.BlendState = _settings.BlendState;
            _graphicsDevice.DepthStencilState = DepthStencilState.DepthRead;

            _effectTimeParameter.SetValue(_currentTime);

            _graphicsDevice.SetVertexBuffer(_vertexBuffer);
            _graphicsDevice.Indices = _indexBuffer;

            foreach (EffectPass pass in _particleEffect.CurrentTechnique.Passes)
            {
                pass.Apply();

                if (start < end)
                {
                    _graphicsDevice.DrawIndexedPrimitives(
                        PrimitiveType.TriangleList,
                        0,
                        start * IndicesPerParticle,
                        (end - start) * 2);
                }
                else
                {
                    _graphicsDevice.DrawIndexedPrimitives(
                        PrimitiveType.TriangleList,
                        0,
                        start * IndicesPerParticle,
                        (_settings.MaxParticles - start) * 2);

                    if (end > 0)
                    {
                        _graphicsDevice.DrawIndexedPrimitives(
                            PrimitiveType.TriangleList,
                            0,
                            0,
                            end * 2);
                    }
                }
            }

            _graphicsDevice.DepthStencilState = DepthStencilState.Default;
            _graphicsDevice.BlendState = BlendState.Opaque;
        }
    }

    private void AddNewParticlesToVertexBuffer()
    {
        UpdateVertexBuffer(_firstNewParticle, _firstFreeParticle);
        _firstNewParticle = _firstFreeParticle;
    }

    private void UpdateVertexBuffer(int startParticle, int endParticle)
    {
        int stride = ParticleVertex.SizeInBytes;

        if (startParticle < endParticle)
        {
            _vertexBuffer.SetData(
                startParticle * stride * VerticesPerParticle,
                _particles,
                startParticle * VerticesPerParticle,
                (endParticle - startParticle) * VerticesPerParticle,
                stride,
                SetDataOptions.NoOverwrite);
        }
        else
        {
            _vertexBuffer.SetData(
                startParticle * stride * VerticesPerParticle,
                _particles,
                startParticle * VerticesPerParticle,
                (_settings.MaxParticles - startParticle) * VerticesPerParticle,
                stride,
                SetDataOptions.NoOverwrite);

            if (endParticle > 0)
            {
                _vertexBuffer.SetData(
                    0,
                    _particles,
                    0,
                    endParticle * VerticesPerParticle,
                    stride,
                    SetDataOptions.NoOverwrite);
            }
        }
    }

    public void AddParticle(Vector3 position, Vector3 velocity)
    {
        int nextFreeParticle = _firstFreeParticle + 1;
        if (nextFreeParticle >= _settings.MaxParticles)
        {
            nextFreeParticle = 0;
        }

        if (nextFreeParticle == _firstRetiredParticle)
        {
            return;
        }

        velocity *= _settings.EmitterVelocitySensitivity;

        if (_settings.MinHorizontalVelocity != 0f || _settings.MaxHorizontalVelocity != 0f)
        {
            float horizontalVelocity = MathHelper.Lerp(
                _settings.MinHorizontalVelocity,
                _settings.MaxHorizontalVelocity,
                (float)SharedRandom.NextDouble());

            double horizontalAngle = SharedRandom.NextDouble() * MathHelper.TwoPi;

            velocity.X += horizontalVelocity * (float)Math.Cos(horizontalAngle);
            velocity.Z += horizontalVelocity * (float)Math.Sin(horizontalAngle);
        }

        if (_settings.MinVerticalVelocity != 0f || _settings.MaxVerticalVelocity != 0f)
        {
            velocity.Y += MathHelper.Lerp(
                _settings.MinVerticalVelocity,
                _settings.MaxVerticalVelocity,
                (float)SharedRandom.NextDouble());
        }

        Color randomValues = new Color(
            (byte)SharedRandom.Next(256),
            (byte)SharedRandom.Next(256),
            (byte)SharedRandom.Next(256),
            (byte)SharedRandom.Next(256));

        for (int i = 0; i < VerticesPerParticle; i++)
        {
            int index = _firstFreeParticle * VerticesPerParticle + i;
            _particles[index].Position = position;
            _particles[index].Velocity = velocity;
            _particles[index].Random = randomValues;
            _particles[index].Time = _currentTime;
        }

        _firstFreeParticle = nextFreeParticle;
    }

    public void Dispose()
    {
        _vertexBuffer?.Dispose();
        _indexBuffer?.Dispose();
    }
}
