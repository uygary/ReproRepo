
using Vsync;

var startWithVSync = args.Length > 0 && args[0] == "vsync";
using var game = new VsyncReproGame(startWithVSync: startWithVSync);
game.Run();
