using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CustomViewport;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.PreferredBackBufferWidth = 960;
        _graphics.PreferredBackBufferHeight = 540;
        _graphics.ApplyChanges();

        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += OnClientSizeChanged;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);

        Viewport viewport = GraphicsDevice.Viewport;

        _spriteBatch!.Begin();
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.MonoGameOrange);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void OnClientSizeChanged(object sender, EventArgs eventArgs)
    {
        Rectangle clientBounds = Window.ClientBounds;
        float scale = MathF.Min(
            clientBounds.Width / 16.0f,
            clientBounds.Height / 9.0f);

        int width = (int)MathF.Round(16.0f * scale);
        int height = (int)MathF.Round(9.0f * scale);

        GraphicsDevice.Viewport = new Viewport(
            (clientBounds.Width - width) / 2,
            (clientBounds.Height - height) / 2,
            width,
            height);
    }
}