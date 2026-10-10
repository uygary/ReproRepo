using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Diagnostics;

namespace Vsync;

public class VsyncReproGame : Game
{
    readonly GraphicsDeviceManager _graphics;
    SpriteBatch _batch;
    Texture2D _pixel;
    KeyboardState _prev;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    int _frames;

    public VsyncReproGame(bool startWithVSync)
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            SynchronizeWithVerticalRetrace = startWithVSync,
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
        };
        IsFixedTimeStep = false;
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState();

        // V toggles vsync at runtime.
        if (keys.IsKeyDown(Keys.V) && _prev.IsKeyUp(Keys.V))
        {
            var pp = GraphicsDevice.PresentationParameters;
            pp.PresentationInterval = pp.PresentationInterval == PresentInterval.Immediate
                ? PresentInterval.One
                : PresentInterval.Immediate;
            GraphicsDevice.Reset();
        }

        _prev = keys;
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);
        _batch.Begin();
        _batch.Draw(_pixel, new Rectangle(100, 100, 200, 200), Color.White);
        _batch.End();

        _frames++;
        if (_clock.ElapsedMilliseconds >= 1000)
        {
            Window.Title = $"{_frames} fps, {GraphicsDevice.PresentationParameters.PresentationInterval}";
            _frames = 0;
            _clock.Restart();
        }
    }
}

