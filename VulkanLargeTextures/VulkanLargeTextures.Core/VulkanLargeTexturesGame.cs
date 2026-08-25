using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VulkanLargeTextures.Core.Localization;
using static System.Net.Mime.MediaTypeNames;

namespace VulkanLargeTextures.Core
{
    /// <summary>
    /// The main class for the game, responsible for managing game components, settings, 
    /// and platform-specific configurations.
    /// </summary>
    public class VulkanLargeTexturesGame : Game
    {
        private static readonly ushort LoadMultiplier = 10;
        private static readonly bool Resize = true;
        private static readonly LoadStrategy LoadStrategy = LoadStrategy.Background;
        private static readonly bool SkipFrame = false;
        
        // Resources for drawing.
        private readonly GraphicsDeviceManager _graphicsDeviceManager;
        private readonly Stopwatch _loadStopwatch;
        private readonly Stopwatch _renderStopwatch;
        private readonly Stopwatch _presentStopwatch;
        private readonly ConcurrentBag<ContentManager> _contentManagers;
        private readonly ConcurrentBag<Texture2D> _textures;
        private Rectangle _rectangle;
        private SpriteBatch _spriteBatch;
        private long? _texturesLoadedIn;
        private long? _texturesRenderedIn;
        private long? _presentedIn;
        private ulong _tick;
        private ulong _frame;
        private ParallelLoopResult _parallelLoopResult;
        private bool _pendingLoad;
        private readonly IList<Thread> _threads = new List<Thread>();

        /// <summary>
        /// Initializes a new instance of the game. Configures platform-specific settings, 
        /// initializes services like settings and leaderboard managers, and sets up the 
        /// screen manager for screen transitions.
        /// </summary>
        public VulkanLargeTexturesGame()
        {
            _graphicsDeviceManager = new GraphicsDeviceManager(this);

            // Share GraphicsDeviceManager as a service.
            Services.AddService(typeof(GraphicsDeviceManager), _graphicsDeviceManager);

            Content.RootDirectory = "Content";

            // Configure screen orientations.
            _graphicsDeviceManager.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;

            _loadStopwatch = new Stopwatch();
            _renderStopwatch = new Stopwatch();
            _presentStopwatch = new Stopwatch();

            //_contentManagers = new List<ContentManager>(LoadMultiplier);
            _contentManagers = new ConcurrentBag<ContentManager>();
            //_textures = new List<Texture2D>(100_000);
            _textures = new ConcurrentBag<Texture2D>();
        }

        /// <summary>
        /// Initializes the game, including setting up localization and adding the 
        /// initial screens to the ScreenManager.
        /// </summary>
        protected override void Initialize()
        {
            base.Initialize();

            // Load supported languages and set the default language.
            List<CultureInfo> cultures = LocalizationManager.GetSupportedCultures();
            var languages = new List<CultureInfo>();
            for (int i = 0; i < cultures.Count; i++)
            {
                languages.Add(cultures[i]);
            }

            // TODO You should load this from a settings file or similar,
            // based on what the user or operating system selected.
            var selectedLanguage = LocalizationManager.DEFAULT_CULTURE_CODE;
            LocalizationManager.SetCulture(selectedLanguage);

            if (Resize)
            {
                _graphicsDeviceManager.PreferredBackBufferWidth = 1920;
                _graphicsDeviceManager.PreferredBackBufferHeight = 1080;
                _graphicsDeviceManager.ApplyChanges();
            }

            _spriteBatch = new SpriteBatch(GraphicsDevice);
        }

        /// <summary>
        /// Loads game content, such as textures and particle systems.
        /// </summary>
        protected override void LoadContent()
        {
            base.LoadContent();

            var contentRoot = Content.RootDirectory;
            var textureFiles = Directory
                .EnumerateFiles(
                    contentRoot,
                    "*.xnb")
                .Select(Path.GetFileNameWithoutExtension)
                .ToList();

            _loadStopwatch.Start();
            if (LoadStrategy == LoadStrategy.Background)
            {
                for (var i = 0; i < LoadMultiplier; i++)
                {
                    var threadId = i;
                    var backgroundThread = new Thread(() =>
                    {
                        try
                        {
                            Console.WriteLine($@"Loading batch {threadId}...");
                            var contentManager = new ContentManager(Services, contentRoot);
                            _contentManagers.Add(contentManager);

                            //var textures = textureFiles
                            //    .Select(contentManager.Load<Texture2D>);
                            //
                            ////_textures.AddRange(textures);
                            //foreach (var texture in textures)
                            //{
                            //    _textures.Add(texture);
                            //}
                            var textures = new List<Texture2D>(textureFiles.Count);
                            foreach (var textureFile in textureFiles)
                            {
                                //Console.WriteLine($@"Batch {threadId} loading texture: {textureFile}");
                                var texture = contentManager.Load <Texture2D>(textureFile);
                                //Console.WriteLine($@"Batch {threadId} finished texture: {textureFile}");
                                _textures.Add(texture);
                            }

                            Console.WriteLine($@"Loaded batch {threadId}");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(ex);
                            throw;
                        }
                    })
                    {
                        IsBackground = true,
                    };

                    _threads.Add(backgroundThread);
                    backgroundThread.Start();
                }
            }
            else if (LoadStrategy == LoadStrategy.Parallel)
            {
                _parallelLoopResult = Parallel.For(0, LoadMultiplier, (i, state) =>
                {
                    Console.WriteLine($@"Loading batch {i}...");
                    var contentManager = new ContentManager(Services, contentRoot);
                    _contentManagers.Add(contentManager);
                    
                    var textures = textureFiles
                        .Select(contentManager.Load<Texture2D>);

                    foreach (var texture in textures)
                    {
                        _textures.Add(texture);
                    }
                    Console.WriteLine($@"Loaded batch {i}");
                });
            }
            else if (LoadStrategy == LoadStrategy.Serial)
            {
                for (var i = 0; i < LoadMultiplier; i++)
                {
                    Console.WriteLine($@"Loading batch {i}...");
                    var contentManager = new ContentManager(Services, contentRoot);
                    _contentManagers.Add(contentManager);

                    var textures = textureFiles
                        .Select(contentManager.Load<Texture2D>);

                    foreach (var texture in textures)
                    {
                        _textures.Add(texture);
                    }
                }
            }
            else
            {
                throw new NotImplementedException($"{nameof(LoadStrategy)} : {LoadStrategy} not implemented.");
            }
        }

        /// <summary>
        /// Updates the game's logic, called once per frame.
        /// </summary>
        /// <param name="gameTime">
        /// Provides a snapshot of timing values used for game updates.
        /// </param>
        protected override void Update(GameTime gameTime)
        {
            // Exit the game if the Back button (GamePad) or Escape key (Keyboard) is pressed.
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed
                || Keyboard.GetState().IsKeyDown(Keys.Escape))
            {
                Exit();
            }

            var viewportSize = GraphicsDevice.Viewport.Bounds.Size;
            _rectangle = new Rectangle(0, 0, viewportSize.X, viewportSize.Y);

            _tick += 1;

            var isParallelizationActive = LoadStrategy == LoadStrategy.Parallel && !_parallelLoopResult.IsCompleted;
            var isAnyThreadActive = _threads.Any(t => t.IsAlive);
            _pendingLoad = isParallelizationActive || isAnyThreadActive;

            if (!_pendingLoad && (!SkipFrame || _frame > 0) && !_texturesLoadedIn.HasValue)
            {
                _loadStopwatch.Stop();
                _texturesLoadedIn = _loadStopwatch.ElapsedMilliseconds;

                Console.WriteLine($@"Textures loaded in: {_texturesLoadedIn} ms");
            }

            base.Update(gameTime);
        }

        /// <summary>
        /// Draws the game's graphics, called once per frame.
        /// </summary>
        /// <param name="gameTime">
        /// Provides a snapshot of timing values used for rendering.
        /// </param>
        protected override void Draw(GameTime gameTime)
        {
            // Clears the screen with the MonoGame orange color before drawing.
            GraphicsDevice.Clear(Color.MonoGameOrange);

            if (!_pendingLoad && (!SkipFrame || _frame > 0))
            {
                if (!_presentedIn.HasValue)
                {
                    _renderStopwatch.Start();
                }

                _spriteBatch.Begin();
                
                foreach (var texture in _textures)
                {
                    _spriteBatch.Draw(texture, _rectangle, Color.White * 0.5f);
                }

                _spriteBatch.End();
            }

            base.Draw(gameTime);
            
            if (!_pendingLoad && (!SkipFrame || _frame > 0) && !_texturesRenderedIn.HasValue)
            {
                _renderStopwatch.Stop();
                _texturesRenderedIn = _renderStopwatch.ElapsedMilliseconds;

                Console.WriteLine($@"{_textures.Count} textures rendered in: {_texturesRenderedIn} ms");

                _presentStopwatch.Start();
            }
        }

        protected override void EndDraw()
        {
            base.EndDraw();

            if (!_pendingLoad && (!SkipFrame || _frame > 0) && !_presentedIn.HasValue)
            {
                _presentStopwatch.Stop();
                _presentedIn = _presentStopwatch.ElapsedMilliseconds;

                Console.WriteLine($@"Presented in: {_presentedIn} ms");
            }

            _frame += 1;
        }
    }
}