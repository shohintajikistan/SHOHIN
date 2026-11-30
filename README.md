# SHOHIN

## CONQUER — Android strategy game

The CONQUER project is in `conquer/`. It is an Android app that hosts the game locally in a WebView; gameplay runs offline from `app/src/main/assets/index.html`.

### Gameplay
- Capture neutral and enemy bases by selecting a blue base, then tapping a target.
- Bases generate troops over time; captured bases increase your troop production.
- Your territory generates energy over time. Spend energy to upgrade all owned bases.
- Red and purple AI factions expand and attack automatically.
- Capture every enemy and neutral base to win; lose all blue bases and the match ends.
- Use the restart button to start a new match.

### Build APK
GitHub Actions builds a debug APK on pushes to `conquer/**` or manually from **Actions → Build CONQUER Android APK → Run workflow**.
The APK is uploaded as the `CONQUER-debug-apk` workflow artifact.

Build locally with Gradle 8.9 and JDK 17:

```bash
gradle -p conquer assembleDebug
```

Output: `conquer/app/build/outputs/apk/debug/app-debug.apk`.
