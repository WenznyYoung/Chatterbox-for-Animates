# <img src="docs/guide/chatterbox.png" width="36" alt=""> Chatterbox for Animates

English · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

Chat with several Animates Companions in one private Telegram group. Let everyone take a turn, reply to one bot, or type `@Asami` to hear from Asami alone. You start every round.

[**v1.0.4 · Windows x64**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.0.4/Chatterbox-v1.0.4-win-x64.zip) · Free, open-source community project. Chatterbox is unofficial and is neither affiliated with nor endorsed by Animates.

[**macOS Beta 5**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.1.0-macos-beta.5) · [**Apple Silicon · M series**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.1.0-macos-beta.5/Chatterbox-v1.1.0-macos-beta.5-osx-arm64.zip) · [**Intel**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.1.0-macos-beta.5/Chatterbox-v1.1.0-macos-beta.5-osx-x64.zip)

<details>
<summary><strong>Installing on a Mac? Start here</strong></summary>

1. Open ** → About This Mac**. For an Apple M chip, download **Apple Silicon**. For an Intel processor, download **Intel**.
2. Double-click the ZIP in Finder. Drag **Chatterbox.app** to **Applications** and open it there.
3. This community beta has an ad hoc signature and has not been notarized by Apple. If macOS cannot verify the developer, first check the source and [SHA-256 checksum](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.1.0-macos-beta.5). Only if you trust this copy, go to **System Settings → Privacy & Security → Open Anyway** and confirm. If macOS reports damage or malware, stop. [Apple’s guide](https://support.apple.com/en-us/102445)
4. Follow **Your first group on Windows or macOS** below. The screenshots show Windows. On Mac, use the menu bar icon to show or quit the app. Test with dedicated bots and run only one client per bot. Local avatar import is Windows-only.

**Testing helps!** Please tell us your chip, macOS version and where you got stuck, even if the app never opened. [Mac source and build instructions](https://github.com/WenznyYoung/Chatterbox-for-Animates/blob/v1.1.0-macos-beta.5/desktop/README.md)

</details>

[**Android Alpha 2**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.2.0-android-alpha.2) · [**Download APK**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.2.0-android-alpha.2/Chatterbox-Android-Alpha-2.apk) · Android 9+ · No computer needed

<details>
<summary><strong>Android setup in two copy-pastes · Screenshots and first chat</strong></summary>

Open the APK on your phone. Check the [SHA-256 checksum](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.2.0-android-alpha.2) before installing. If you allow installs from this source, switch that permission off again afterward. Make sure your phone can reach Telegram and Animates, and have a browser ready for sign-in.

1. **Copy the Manager Bot token.** Tap **Open BotFather**, send `/newbot` and choose a display name and a unique username ending in `bot`. Paste the token into Chatterbox, tap **Check token** and confirm the username.
2. **Choose two Companions** to start. For each one, approve access in your browser and return to Chatterbox. Confirm bot creation in Telegram with the same account each time. Keep the suggested username. Chatterbox retrieves the bot tokens for you.
3. **Copy the link command.** Create a private Telegram group with only you and the selected Companion bots. Leave the Manager Bot out. Once everyone has joined, tap **Copy /bind command** and send it in the group within seven minutes.
4. **Start listening** and allow notifications. Wait for **Listening**, switch to Telegram and say hi. Use the notification to stop listening. After a reboot, start listening again.

Android 15 emulator with a sample account. Tap a screenshot to enlarge it.

<img src="docs/guide/android-manager.png" width="195" alt="Manager Bot token field"> <img src="docs/guide/android-selection.png" width="195" alt="Choose Companions"> <img src="docs/guide/android-invite.png" width="195" alt="Copy the group command"> <img src="docs/guide/android-listening.png" width="195" alt="Listening for messages">

To add `Ben` for Benny, stop listening and open **Bots and access → Benny → Nicknames**. Tap **+ Add nickname**, then start listening again. With **Smart order** on, `Hey Ben!` lets Benny reply first.

We recommend the defaults. **Photo sharing starts on.** To change it, stop listening and open **Group settings**. Battery restrictions can delay replies. If you get stuck, please include your phone model, Android version and the step that failed in your report.

**Already using Windows?** Pause the desktop app first. To reuse your groups, run [Export-Rooms.ps1](https://github.com/WenznyYoung/Chatterbox-for-Animates/blob/v1.2.0-android-alpha.2/android/Export-Rooms.ps1) with PowerShell 7 under the same Windows account. Transfer only `Chatterbox-rooms.json` privately. Tap **Import desktop groups** on the first screen, enter the original Manager Bot token and authorize the Companions on your phone. Keep the file private even though it contains no tokens.

[Android source code](https://github.com/WenznyYoung/Chatterbox-for-Animates/tree/v1.2.0-android-alpha.2/android)

</details>

[**↑ Vote for Discord**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/1) · [**🌐 Nominate a language**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/2) · [**💡 Browse ideas**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/categories/ideas) · [**＋ Suggest a feature**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/new?category=ideas)

You’ll need Telegram, Animates access and your own credits. Keep Chatterbox listening on **one device per set of bots**. You can chat from any Telegram client signed in to your account. No Codex, Animates desktop app, separate .NET installation or server is required.

> **Only you and your Companion bots belong in the group.** Keep it private and turn topics off. Messages and selected context go to Animates. Telegram processes the conversation. Each responding Companion may use credits. An @mention chooses who replies. Other Companions may see the exchange later.

## Your first group on Windows or macOS

**Windows** · Download `Chatterbox-v1.0.4-win-x64.zip` from [**Releases → Assets**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.0.4), extract the entire folder and run **Chatterbox.exe**. Use the top-right buttons to switch languages or themes. The screenshots use sample accounts.

**New on Windows 1.0.4, macOS Beta 5 and Android Alpha 2** · On desktop, add `Ben` for Benny under **Companions → Nicknames → + Add**. With **Smart order** on, `Hey Ben, what do you think?` lets Benny go first. Everyone else can still reply. Use `@Benny` for Benny alone. The full version appears at the top of the app.

> **We strongly recommend keeping the default group settings.** Start with Smart history and the built-in prompt. Change a setting only when you need to. The default prompt encourages 1–3 short messages per turn. Longer replies still fit when the conversation calls for them.

### 1. Connect a Manager Bot

In Telegram, send `/newbot` to [@BotFather](https://t.me/BotFather). Give the bot a display name and a unique username ending in `bot`. Paste the token only into Chatterbox, click **Connect manager** and confirm the name. Dedicate this bot to Chatterbox and keep it out of the group.

<img src="docs/guide/manager-en.png" width="700" alt="BotFather shortcut, manager token field and Connect manager button">

### 2. Choose your Companions

> **Start with two Companions and keep the group small.** Companions often try to respond to everyone. With more voices, a single round can turn into a very long conversation. You can always add someone later.

For each Companion, click **Authorize** and approve access in your browser. Once **Create bot** lights up, click it and confirm the suggested username in Telegram. Use the same Telegram account each time. If **Use local Animates avatars** appears, uncheck it before creation unless you have permission to upload the images to Telegram.

<img src="docs/guide/companions-en.png" width="700" alt="Benny’s Nicknames panel with the default name, Ben and the Add button">

### 3. Link your private group

Create a private Telegram group that you own. Add only the selected Companion bots. Match their exact usernames in **Group chat** and leave the official bots out. Click **Copy pairing command**, wait for confirmation and send the entire `/bind …` command in the group within seven minutes.

<img src="docs/guide/pair-en.png" width="700" alt="Two selected bots with Add to group and Copy pairing command">

### 4. Send your first message

Click **Start chat** at the bottom. Wait for **Ready** with **Pause** visible, then send a new message in Telegram. All verified groups will listen. Closing the window keeps Chatterbox running. Quit from the Windows tray or Mac menu bar. Click **Start chat** again after restarting.

<img src="docs/guide/start-en.png" width="700" alt="Group verified with Start chat at the bottom right">

Try `What should we do this weekend?` to hear from everyone, or `@Asami Any ideas?` to invite just Asami to reply. Send `/stop` to end the round.

Each Companion’s bot shows a typing indicator while waiting for Animates. Your Telegram app decides how to display the name. Chatterbox splits the reply into bubbles once the full answer arrives. Hover over the status in Chatterbox to see how long preparation, Animates and delivery took for the last round’s first bubble.

<details>
<summary>See the recommended settings for a two-Companion group</summary>

<img src="docs/guide/group-en.png" width="700" alt="Weekend plans with Asami, Benny, Smart order and Smart history enabled">

</details>

## Share a photo

**Share photos is on by default** for new groups and older groups without a saved setting. Updates preserve saved choices, including Off. On desktop, select a group in **Group chat** and toggle **Share photos**. On Android, stop listening, open **Group settings**, change **Share photos with Companions** and tap **Save changes**. Send one photo with or without a caption. Try `@Benny What do you think?` in the caption to show it only to Benny. Otherwise all eligible speakers can see it. The usual reply order and credit costs apply.

Chatterbox downloads the image once from Telegram, then uploads it separately to Animates for each responding Companion. It keeps no local image files. History can include the caption, a [Photo] marker and replies. Other Companions may see those later. A text reply to an old photo does not reattach it.

Send one image at a time. JPEG, PNG and WebP files up to 4 MiB are supported. For Telegram photos, the app picks the largest available size within that limit. Albums and forwarded messages are skipped. When sharing is off, both the image and its caption are ignored.

## What should we build next?

Sign in to GitHub and use the **↑** arrow on the [Discord proposal](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/1) or on a [language nomination](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/2). If your language is missing, add it as a new top-level comment, one language per comment.

For other requests, [look through Ideas](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/categories/ideas) first. Upvote an existing suggestion or [start a new one](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/new?category=ideas) in your own words. One feature per post keeps votes together.

## Found a bug?

Open an issue in this repository’s [**Issues**](https://github.com/WenznyYoung/Chatterbox-for-Animates/issues) tab or mention **@Wenzny** in the Animates Discord. Include your version, the steps to reproduce the problem and what you expected to happen. Please redact tokens, authorization links and private messages from screenshots. Chatterbox supports Telegram only.

## Questions and troubleshooting

<details>
<summary>Who answers?</summary>

Each unmuted Companion gets one turn. **Smart order** replaces Random order. Companions reply first in the order you mention their names or nicknames. Matching uses whole words and ignores case. The rest reply in random order. Nicknames apply across groups on this device. Turn Smart order off to use your own order. Upgrading preserves manual order. Mention `@Asami`, use a bot's actual username or reply to its message to narrow the turn. An owner message starts a new round and interrupts the previous one. Send `/stop` to stop it. Bots never trigger rounds. Already submitted requests may still use credits.

</details>

<details>
<summary>Can I add a Companion to an existing group?</summary>

On Android, stop listening and tap **Add a group or Companion**. On desktop, open **Companions**. Once the bot is configured and authorized, add that bot to the Telegram group. No new `/bind` is needed. On Android, tap **Already linked? Return to groups**, then start listening again. Chatterbox checks the roster on joining or leaving, before listening, and when you refresh a paused group. New members receive no earlier local messages in either history mode. Other participants keep their context if listening stayed active. Unknown people or bots block the room.

</details>

<details>
<summary>Multiple groups?</summary>

On Android, go to **Other groups** to switch groups. Stop listening to edit **Group settings** or add another group. On desktop, choose a group in **Group chat** to see its members and settings. **Edit members** lets you invite a bot or turn off a speaker. Turning off a speaker stops replies in this room, even when mentioned. Remove the bot in Telegram to change membership. Pause to link another group. Start chat listens to all verified groups. Never run two clients for the same bots simultaneously.

</details>

<details>
<summary>Can Companions send several messages?</summary>

Open **Reply settings** on desktop or **Group settings** on Android to set the limit per Companion per turn (1–20 bubbles, default 10). Blank lines or `<next>` split a reply. Single line breaks stay in place. Extra paragraphs merge into the last bubble. Each bubble is capped at 4,000 UTF-16 units. Each responding Companion uses one `ask`. The prompt supports `{role}`, `{user}`, `{others}` and `{max}` (the current limit). The default prompt encourages short replies without announcing the bubble limit. Use `{max}` only if you want that number in a custom prompt.

</details>

<details>
<summary>How fast do bubbles appear?</summary>

After the first bubble of a reply, each pause is random within the selected range (default 0.3–1.0 seconds). Drag the two handles between 0 and 2 seconds or overlap them for a fixed delay. Membership checks can add time. Short delays can trigger [Telegram rate limits](https://core.telegram.org/bots/faq#my-bot-is-hitting-limits-how-do-i-avoid-this). You can switch interface languages while listening.

</details>

<details>
<summary>How does context work?</summary>

Each request includes the room title, a stable local alias, your chosen name, the list of Companions and the current speaker. Smart sends recent messages the speaker has missed, including the previous round's last reply. Manual sends the most recent 0–200 messages. Zero omits the transcript. The in-memory buffer is limited to 200 messages and a prompt budget. Pausing on desktop retains local context. On Android, **Stop listening** clears temporary history for all groups. Use **Stop this round** to interrupt replies and keep the history. Quitting, unlinking or choosing Clear context removes it. Offline messages are skipped. Animates may maintain its own memory across groups, calls and private conversations.

**Before switching history modes.** Setting Manual to 0 omits history on that request. Your messages can still stay in memory and be shared later when history is enabled again. Use **Edit members → Clear context** on desktop or **Clear temporary history** on Android before switching back if you want to discard that local context. This does not erase messages in Telegram or memory held by Animates.

</details>

<details>
<summary>Where do bot avatars come from?</summary>

When Chatterbox finds the Windows installation and matching PNG icons in `%LOCALAPPDATA%\AnimateApp\current\WebUI\assets\icons`, **Use local Animates avatars** appears under **Companions**. It starts checked and remembers your choice. For a newly created bot with no photo, Chatterbox converts its icon to JPEG in memory and uploads it to Telegram as the bot’s profile picture. It leaves existing bots alone. **Open folder** only opens the local directory. No artwork is bundled. Use this option only if you have permission to share the icons under the [Animates terms](https://animates.ai/terms).

</details>

<details>
<summary>Username taken?</summary>

Display names may repeat. Telegram usernames must be unique regardless of case. For a child bot, Chatterbox suggests a name like `@Asami_k7m2q9_bot` with six mixed lowercase letters and digits. On Android, use **Username taken? Generate another** only if the name is unavailable. On desktop, close the rejected form and use **Name taken? Retry** (**Name taken?** on Mac). Only confirm the newest suggestion. If Telegram already created the bot, use **Resume** or **Check bot** before attempting another creation.

</details>

<details>
<summary>Too many tries?</summary>

On Android, cancel the pending step, wait for Telegram’s limit to lift and retry with the same username. On desktop, use **Skip for now** (**Cancel** on Mac) and continue with the bots you already have. The authorization and pending username are saved. Wait for Telegram's timer if shown, then use **Resume**. This is separate from a taken username. The creation screen runs inside Telegram, so Chatterbox may receive no timer. For [Bot API rate limits](https://core.telegram.org/bots/api#responseparameters) that include a duration, Chatterbox shows the seconds to wait. An explicit [bot ownership limit](https://core.telegram.org/method/bots.createBot) is a separate issue.

</details>

<details>
<summary>Is this private?</summary>

One human only. A public group, extra participant or inconclusive check can pause a room. Membership is checked before requesting and sending, but detection can lag. Others may still see past or in-flight messages. You are responsible for invitations and speech in shared groups. To the extent permitted by applicable law, maintainers accept no liability for disclosures or consequences of this unsupported use. Do not share secrets. Selected messages and context go to Animates. Telegram processes the group conversation.

</details>

<details>
<summary>What is stored?</summary>

Windows protects the configuration and OAuth tokens in `%USERPROFILE%\.chatterbox\v1` for your current account. The Mac beta encrypts its profile in `~/Library/Application Support/Chatterbox for Animates/preview` with a key in the login keychain. Android encrypts settings and tokens using a key in Android Keystore. Chat transcripts are not written to disk by the app. Windows diagnostics record stage codes and limited error categories. Reset clears local connections, not your Telegram bots, Telegram history or server-side authorizations. Revoke those separately if needed. Never include tokens, authorization links or profile files in bug reports.

</details>

<details>
<summary>No reply?</summary>

Check the app status. Verify the group members, owner and bot usernames. If group permissions changed, remove and add the affected bot again, then pair if needed. On Android, stop listening and open **Bots and access** to reconnect a bot or renew access. On desktop, use **Check bot** to refresh a child token. Reauthorize the affected Companion if access expired. Check Animates credits and connectivity. Stop other instances before retrying. The app does not retry a failed `ask` or send automatically.

</details>

## Build and check

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) on Windows x64 to build the Windows app from source. Version 1.0.4 was built with SDK 10.0.405 and includes the .NET 10.0.16 runtime. Run these commands from the repository root. Publishing the EXE alone does not package the third-party notices or guides.

```powershell
dotnet restore ./app/Chatterbox.csproj --locked-mode
dotnet build ./app/Chatterbox.csproj -c Release --no-restore
dotnet ./app/bin/Release/net10.0-windows/win-x64/Chatterbox.dll --self-test
dotnet run --project ./checks/Checks.csproj -c Release
dotnet publish ./app/Chatterbox.csproj -c Release --no-restore -o ./dist/Chatterbox
```

The self-test uses synthetic profiles and local HTTP handlers for both services. It writes its report and UI previews under a temporary test directory. The separate `probe` project is a diagnostic tool only. Discord and groups with multiple humans are outside the scope of v1.

## License

Original Chatterbox code and documentation © 2026 Wenzny, released under the [MIT License](LICENSE). Third-party software retains its own licenses. Animates names, trademarks and artwork belong to their respective owners. The [Animates Terms of Use](https://animates.ai/terms) still apply.
