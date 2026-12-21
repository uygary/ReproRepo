using System;
using Microsoft.Xna.Framework;

namespace ParticleTestbed.Particles;

/// <summary>
/// Helper for objects that emit particles continuously at a fixed rate along their motion path.
/// </summary>
public class ParticleEmitter
{
    private readonly ParticleSystem _particleSystem;
    private readonly float _timeBetweenParticles;
    private Vector3 _previousPosition;
    private float _timeLeftOver;

    public ParticleEmitter(ParticleSystem particleSystem, float particlesPerSecond, Vector3 initialPosition)
    {
        _particleSystem = particleSystem;
        _timeBetweenParticles = 1.0f / particlesPerSecond;
        _previousPosition = initialPosition;
    }

    public void Update(GameTime gameTime, Vector3 newPosition)
    {
        if (gameTime == null)
        {
            throw new ArgumentNullException(nameof(gameTime));
        }

        float elapsedTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (elapsedTime > 0f)
        {
            Vector3 velocity = (newPosition - _previousPosition) / elapsedTime;
            float timeToSpend = _timeLeftOver + elapsedTime;
            float currentTime = -_timeLeftOver;

            while (timeToSpend > _timeBetweenParticles)
            {
                currentTime += _timeBetweenParticles;
                timeToSpend -= _timeBetweenParticles;

                float mu = currentTime / elapsedTime;
                Vector3 position = Vector3.Lerp(_previousPosition, newPosition, mu);
                _particleSystem.AddParticle(position, velocity);
            }

            _timeLeftOver = timeToSpend;
        }

        _previousPosition = newPosition;
    }
}
