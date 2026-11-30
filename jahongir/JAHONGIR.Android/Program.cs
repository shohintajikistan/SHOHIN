using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;

namespace JAHONGIR;

[Activity(
    Label = "JAHONGIR",
    MainLauncher = true,
    Exported = true,
    ScreenOrientation = ScreenOrientation.Landscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : AndroidGameActivity
{
    private Game1? _game;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _game = new Game1();
        var gameView = _game.Services.GetService(typeof(View)) as View;
        if (gameView is null)
            throw new InvalidOperationException("MonoGame Android view was not initialized.");
        SetContentView(gameView);
        _game.Run();
    }

    protected override void OnPause()
    {
        _game?.PauseGame();
        base.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();
        _game?.ResumeGame();
    }
}
