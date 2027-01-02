Bale Unity Package
===

## Description
Runs a Unity web build as a mini app inside [Bale](https://bale.ai). It works **without a server** or **with one**, chosen in the config.

| | Without a server | With a server |
|---|---|---|
| Player name, photo, back button, haptics, theme, closing | yes | yes |
| Invite links, home screen shortcut, review form | yes | yes |
| Saves on the device | yes | yes |
| Invites counted for the inviter | no | yes |
| Cloud saves, leaderboards | no | yes |
| Errors from players' phones | no | yes |
| Bale wallet payments | no | yes |

Payments need a server because Bale cancels a payment the bot does not approve within 10 seconds, and the bot's token must never be inside a game.

## Dependencies
Add this to `Packages/manifest.json` before this package, or it cannot compile:
- [noname-oneup-singleton](https://github.com/sajadimn/noname-oneup-singleton)

Optional, each uses this package when both are in the project:
- [noname-oneup-marketplace](https://github.com/sajadimn/noname-oneup-marketplace) 1.8.0: the Bale wallet as a store
- [noname-oneup-vibration](https://github.com/sajadimn/noname-oneup-vibration) 1.1.0: vibrations as Bale haptics
- [noname-oneup-build-pipeline](https://github.com/sajadimn/noname-oneup-build-pipeline) 1.4.0: the `Web_Bale` and `Dev_Bale` builds; from 1.6.0 also the one-click setup, the check before publishing and the upload
- Unity Localization: a start scene that loads the texts and fonts before the game

## How to use
1. Add this package. It creates `BaleConfig` in `Assets/Settings/Bale/Resources` and the web page in `Assets/WebGLTemplates/Bale` (yours to change; `OneUp/Bale/Reset Web Page To Package Version` brings the original back).
   With [noname-oneup-build-pipeline](https://github.com/sajadimn/noname-oneup-build-pipeline), run `OneUp/Bale/Set Up This Game`: it also makes the two Bale build configs from your phone builds' names and scenes, the game id, the server settings and the web start scene, then lists what is left for you. What you already have is never changed, so it can run again at any time.
2. Create a bot with `@botfather` in Bale and enter its username in `OneUp/Bale/Config`.
3. Build for web with the `Bale` template (the build pipeline's `BaleWeb` config already uses it).
4. Upload the build folder to any web hosting with HTTPS. The page opens inside Bale for web only when the host sends no `X-Frame-Options` header; if it sends a `Content-Security-Policy`, that must allow `frame-ancestors https://*.bale.ai`.
5. In `@botfather`, set the address as the bot's main mini app.

On phones and upright tablets the game fills the whole screen. On computers and wide screens it keeps a 9:16 portrait shape in the middle, so it is never stretched. This is part of the web page, nothing has to be set; a landscape game changes `9 / 16` in its own page, and `body.playing` there is the color of the sides.

Nothing has to be called at start. Outside Bale (Editor, phone builds, a normal browser) every call is safe and does nothing, except `Share`, which copies the text, and `OpenLink`, which opens it.

## Examples

✅️ Player and back button
```c#
if (BaleManager.IsInBale)
    nameText.text = BaleManager.Instance.User?.first_name;

BaleManager.Instance.BackPressed += ClosePopup;
BaleManager.Instance.SetBackButton(true);
```

✅️ Invite
```c#
BaleManager.Instance.ShareInvite(message, result => Show(result));
long inviter = BaleRules.GetInviter(BaleManager.Instance.StartParam);
```
The phone's share window opens when the browser has one, otherwise the text is copied (`BaleShareResult.Copied`), so tell the player. Without a server an invite cannot be proven: never give the inviter a reward for it.

✅️ Server features
```c#
if (BaleManager.Instance.HasServer)
{
    BaleManager.Instance.Server.StartSession(session => GiveInviteRewards(session.invited));
    BaleManager.Instance.Server.SendScore("level", level);
    BaleManager.Instance.Server.GetLeaderboard("level", 20, Show);
    BaleManager.Instance.Server.WriteCloudSave(save, Saved, AskWhichSave, ShowError);
}
```

✅️ Ready cloud save
```c#
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void Begin()
{
    BaleGameSaves.Begin(new BaleGameSave
    {
        Parts = new[] { BaleSavePart.Pref("user", "UserData") },
        CanUse = save => CanRead(save.Get("user")),
        Describe = save => new[] { ("level", LevelOf(save)), ("coins", CoinsOf(save)) },
        GetText = GetText,
        ShowPopup = ShowPopup,
        CanAsk = () => isMenuOpen,
        Reload = ReloadGame,
        KeepPaid = save => AddPurchasesOf(save)
    });
}
```
This is everything: it loads a newer save before the game starts, finds changes by itself every 5 seconds, sends them at most every 30 seconds and when the player leaves, and asks which game to keep when two devices differ. Without a server it does nothing.
- `Parts`: what your game saves, with `File`, `Pref` (a PlayerPrefs text) or your own read and write. Leave out anything that changes without the player doing something, such as a clock.
- `Describe`: the numbers in the question. `level` becomes `{level}` and `{otherLevel}` in the text.
- `KeepPaid`: gets the save that was not chosen; add what was bought there to the current one.
- `BaleGameSaves.SendNow()` after a purchase.
- The web start scene waits for it. Without that scene, wait until `BaleGameSaves.IsLoading` is false before you read the save.

Late purchases need no code here: `PurchaseDeliveryManager` in [noname-oneup-marketplace](https://github.com/sajadimn/noname-oneup-marketplace) gives them, on Bale too; set its `GiveRewards` and call `Init`.

✅️ Cloud save, step by step
```c#
BaleSaves saves = BaleSaves.InBale(new[]
{
    BaleSavePart.File("profile", profilePath),
    new BaleSavePart("settings", ReadSettings, WriteSettings)
}, save => CanRead(save.Get("profile")));

saves?.LoadNewer(() => WebStart.IsStarting, StartGame);
saves?.MarkChanged();
saves?.Update(Time.unscaledTime);
saves?.Flush();
```
List what your game saves; the first part is the one every saved game has. `InBale` is null without a server. Call `LoadNewer` at start: it writes the cloud's save only when that can safely replace the one on the device. Call `MarkChanged` after every save and `Update` every frame: it sends at most every 30 seconds. `Flush` sends now (after a purchase). The last argument refuses a save your game can't read, such as one from a newer version.

✅️ Two devices, two saved games
```c#
BaleSaveQuestion question = new BaleSaveQuestion(saves, GetText, ShowPopup);
if (question.IsNeeded && canShowPopup)
    question.Ask(UseOther, KeepThis, ("otherLevel", "7"), ("otherCoins", "900"), ("level", "1"), ("coins", "50"));
```
Nothing is sent until the player chose. `saves.Other.Get("profile")` is the other game's save, for the numbers in the question. In `UseOther` call `saves.UseOther()` and load your game again; in `KeepThis` call `saves.KeepThisDevice()`. Keep what the player paid for with either choice: that part is your game's.

`BaleCloudSync` underneath works with any single text. Without either, a cloud save has a `revision`: send the one you loaded; when another device saved in between, `onConflict` gets the newer save and nothing is overwritten.

✅️ Weekly leaderboard
```c#
BaleWeeklyList weekly = BaleWeeklyList.InBale("stars", 5);
weekly?.Add(stars);
weekly?.Update(Time.unscaledTime);

weekly.Changed += Refresh;
weekly.Load();
```
`Rows` has the best players, or the best and the player with the real rank when they are not among them. Names keep only Latin and Persian letters, so an emoji never shows as an empty box; a name with nothing left is empty. While `State` is not `Ready`, show the text of `TextKey`; `TimeLeft` is the time to the new week.

What the player earns is added up on the server, from every device, and starts again each Saturday at 00:00 in Tehran. What could not be sent is kept and sent later, and never counted twice.

✅️ Ready page for the weekly leaderboard
`GameObject/OneUp/Bale Weekly List` adds a working list to your page: rows, the player's own row, the time left and the loading, empty and failed texts. Change its look as you like. It uses `RTLTextMeshPro` when the project has it, and any text component can be connected in the inspector.
```c#
BaleWeeklyList weekly = BaleWeeklyList.InBale("stars", view.RowCount);
view.Setup(weekly, GetText);
view.Load();
```
Call `Load` each time the page opens. `GetText` returns your text for a key of `BaleTexts`; a third argument writes the time left your way. For rows with more in them (a picture, a prize) inherit from `BaleWeeklyRowView` and override `Show`.

## Web start scene
On the web, Unity Localization can't load a text or font at the moment it is asked for, so a game that does this stops. `Set Up This Game` adds a first scene, for web builds only, that loads every text table, font and font material and then opens your first scene. It uses the start scene of [noname-oneup-localization](https://github.com/sajadimn/noname-oneup-localization) when the project has that package, and `BaleWebStart` when it doesn't, for example in an older game with its own copy of the text code. `BaleWebStart.WaitFor(() => isReady)` makes it wait for something of yours, at most 8 seconds.

Pictures and sounds in localization tables are not loaded ahead; load those in the background.

## Errors from players' phones
With a server, errors of the game are sent to it: the message, the place in the code, the version and the browser, each once and at most 10 in a visit. No player name or id is kept with them. When the page itself could not open the game, that is sent at the next visit that works. See them with `sudo bale-server-errors my-game`; they are deleted after 30 days. `sendErrors` in the config turns it off.

### Texts
With Unity Localization in the project and a server in the config, the texts of `BaleTexts` are added in English and Persian to the `UI` table. Texts you already have are never changed, so write your own there. `OneUp/Bale/Add Texts` does it by hand.

## Test bot and release bot
`OneUp/Bale/Switch Test And Release Bot` changes the bot, the web address, where the build is uploaded and the server together. Each side keeps its own values. The first time, the release side starts with an empty bot and address and the same server. When the server's file exists, it is written again for the new side.

## Check and upload
With [noname-oneup-build-pipeline](https://github.com/sajadimn/noname-oneup-build-pipeline) 1.6.0, `OneUp/Bale/Check Before Publishing` lists what is still wrong: an empty bot name or address, products without a price, a release build on the test bot, code that does not work on the web. Every Bale build runs the same check. Enter `uploadTo` in `OneUp/Bale/Server Settings` and `./Tools/Build/upload.sh Web_Bale` builds, uploads and checks the page online.

## Server
`Server~` is one small Node.js server for **all** your games: no packages to install, data in one SQLite file. It needs Node.js 22.13 or newer, and HTTPS in front of it (for example a reverse proxy).

### Set up
You need an Ubuntu or Debian server and a domain that points to it.

1. Open `OneUp/Bale/Server Settings`, fill it in and press **Create The Server's File**. It writes the game's `config.json` (`Docs/Bale/server-config.json` by default), or lists what is missing. Prices are **in rials**; the inspector shows them in tomans too. Tokens never go in the file: setup asks for them by name, with `TEST` in the name while `testBot` is on, so the test and the release bot keep separate tokens. (`config.example.json` shows every field for writing one by hand.)
2. Copy the `Server~` folder and your `config.json` to the server and run `sudo bash setup.sh api.example.com config.json`. It asks for the tokens (hidden), installs Node.js, nginx and an HTTPS certificate, checks the settings with Bale, and starts the server. It starts again by itself after a crash or a reboot.
3. In the game's `BaleConfig` turn on `useServer` and enter `https://api.example.com` and the game id.

To change the settings or update the server, run the same command again; the data and tokens stay. **For another game, run it with that game's file:** the other games stay, and a game already there is replaced. To remove a game, or change the server's own settings such as `port` and `backupDays`, edit `/etc/bale-server/config.json` and run the command without a file. `sudo bale-server-check` checks the settings, `journalctl -u bale-server` shows the log.

On another system: Node.js 22.13 or newer, `npm start` and an HTTPS proxy to port 8080. The server listens only on its own machine unless `host` is set.

### Your games on the same server
Setup also makes a place for each game's build and prints its two lines at the end:
- `web address`: `https://api.example.com/play/my-game/`. Enter it as `webAddress`, and in `@botfather`.
- `upload to`: `you@api.example.com:/var/www/bale-games/play/my-game/`. Enter it as `uploadTo`; `./Tools/Build/upload.sh Web_Bale` then sends each new build there over SSH. Your computer needs an SSH key on the server.

Both are known as soon as you have the domain, so enter them in `OneUp/Bale/Server Settings` before **Create The Server's File**: the server accepts a game only from its own address. Old builds are deleted after a week.

A game that moves to another address starts with an empty save on each device; only cloud saves move with the player. So choose the address before you publish.

### Products from your game
Give your game's products once, in an editor script, and **Get Products From The Game** adds the missing ones and names those your game no longer has. Prices and titles you entered are never changed.
```c#
[InitializeOnLoadMethod]
private static void Register()
{
    BaleServerSettings.GameProducts = () => shopItems.Select(x => new BaleServerProduct(x.Id, x.Title));
}
```

### `/start` reply
With `start` in a game's settings, the bot answers `/start` in a private chat with your text and a button that opens the game at `url`.

### Weekly leaderboard and posts
- `weekly.board` turns on a weekly leaderboard with that name.
- With `weekly.chat`, the bot posts the best players of the last week there on Saturday at `hour` (Tehran time), once, and only when somebody played. `text` holds `{winners}`, and `line` holds `{place}`, `{name}` and `{score}`. Links, tags and markup are removed from players' names.
- `sudo bale-server-post my-game "Your news"` posts your text in every channel and group in `news`. Use `\n` for a new line.
- Posts get a button that opens `link`. The bot must be a member of the group and an admin of the channel.

### Backups
With `backups` set to a folder, the server writes one copy of its data there per day and keeps the last `backupDays` (14). They are on the same server (`/var/lib/bale-server/backups`), so copy them somewhere else too.

To test payments, use Bale's test wallet token from its [docs](https://docs.bale.ai/) as `providerToken`; only the bot's owner can pay with it and no money moves.

The server reads the bot's messages itself (`getUpdates`), so a bot used here cannot also have a webhook or another program reading its messages.

## Security
- Every request carries Bale's signed player data and the server checks it, so a player cannot act as someone else. Prices always come from the server's config.
- A purchase counts only after Bale's own payment message reached the server.
- Scores are sent by the game, so a determined player can fake their own. Don't give prizes of real value by leaderboard.

## Changelog
- 1.7.0: `OneUp/Bale/Set Up This Game`, a web start scene for games without the localization package, ready cloud saves (`BaleGameSaves`), errors from players' phones, and the server also hosts the games. Run `setup.sh` again on a server you already have, and `OneUp/Bale/Reset Web Page To Package Version` for errors of the page itself. Setup no longer empties its settings when it is run through a linked folder.
- 1.6.0: one switch for the test and release bot, a check before publishing, the place to upload to, and a ready page for the weekly leaderboard with two new texts.
- 1.5.0: `OneUp/Bale/Server Settings` writes the game's server file and names what is missing. Setup adds a game to a server that already has others; before, the new file replaced them. The server's tests are in `ServerTests~` (only in this repo, not in the release).
- 1.4.0: `BaleSaves` collects and restores the game's save files, `BaleSaveQuestion` asks which saved game to keep, `BaleWeeklyList` prepares the weekly leaderboard for the screen, and their English and Persian texts.
- 1.3.0: weekly leaderboard (`BaleWeeklyBoard`), a weekly post of the best players, `bale-server-post` for news. Players' names are cleaned of links, tags and markup.
- 1.2.0: `setup.sh` installs the server with one command; a settings check; daily backups; a reply to `/start`; `BaleCloudSync` keeps a save in the cloud. The server now listens only on its own machine by default (`host`) and does not start with wrong settings.
- 1.1.0: the web page keeps a 9:16 portrait shape on computers and wide screens; the page no longer stops in a normal browser outside Bale. A project that already has the page gets this with `OneUp/Bale/Reset Web Page To Package Version` (it replaces your own changes to the page).
- 1.0.0: first version.
