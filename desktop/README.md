# Chatterbox for Animates · macOS development preview

This branch builds an experimental Mac client. The Windows release remains on main. There is no downloadable Mac release yet.

## Build on a Mac

Install the .NET 10 SDK and Apple command line tools. From the repository root, select `osx-arm64` for Apple silicon or `osx-x64` for Intel. Use a fresh output path for each build.

```bash
bash desktop/build-macos.sh osx-arm64 "$PWD/out/Chatterbox.app"
app="$PWD/out/Chatterbox.app/Contents/MacOS/Chatterbox"
"$app" --self-test
"$app" --keychain-test
"$app" --ui-test "$PWD/out/shots"
```

The self-contained app has an ad hoc signature for local development. It has no Developer ID signature or Apple notarization. macOS may block a downloaded copy. Leave system security settings enabled.

## What to test

The branch workflow runs both architectures on native macOS hosts. It uses mock Telegram and Animates services, a disposable Keychain item and a synthetic profile for screenshots. Only screenshots are uploaded. Never submit tokens, private messages or authorization links with bug reports.

To test manually, open the locally built app in Finder. Check browser authorization, Telegram bot creation, binding a private group, sending a message and reopening after a full quit. Real messages can use Animates credits. Use dedicated test bots. Running two copies against the same Telegram bots can interrupt polling.

Closing the window keeps the app running. Use the menu bar icon to reopen it or quit. The preview stores its profile in `~/Library/Application Support/Chatterbox for Animates/preview` and its encryption key in the login keychain. Keep the keychain item if you need to reopen the profile. Local Animates avatar import is currently Windows-only.
