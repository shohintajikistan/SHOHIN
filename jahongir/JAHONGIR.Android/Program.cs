using Android.App;
using Android.Content.PM;
using Android.OS;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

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
        SetContentView(_game.Window);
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
