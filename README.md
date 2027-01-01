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
| Bale wallet payments | no | yes |

Payments need a server because Bale cancels a payment the bot does not approve within 10 seconds, and the bot's token must never be inside a game.

## Dependencies
Add this to `Packages/manifest.json` before this package, or it cannot compile:
- [noname-oneup-singleton](https://github.com/sajadimn/noname-oneup-singleton)

Optional, each uses this package when both are in the project:
- [noname-oneup-marketplace](https://github.com/sajadimn/noname-oneup-marketplace) 1.8.0: the Bale wallet as a store
- [noname-oneup-vibration](https://github.com/sajadimn/noname-oneup-vibration) 1.1.0: vibrations as Bale haptics
- [noname-oneup-build-pipeline](https://github.com/sajadimn/noname-oneup-build-pipeline) 1.4.0: the `Web_Bale` and `Dev_Bale` builds

## How to use
1. Add this package. It creates `BaleConfig` in `Assets/Settings/Bale/Resources` and the web page in `Assets/WebGLTemplates/Bale` (yours to change; `OneUp/Bale/Reset Web Page To Package Version` brings the original back).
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

✅️ Cloud save
```c#
BaleCloudSync sync = new BaleCloudSync(BaleManager.Instance.Server, BaleManager.Instance.User.id, ReadMySave);
sync.LoadNewer(hasLocalSave, newer => TryWriteMySave(newer), StartGame);

sync.MarkChanged();
sync.Update(Time.unscaledTime);
sync.Flush();

if (sync.HasConflict)
    AskPlayer(sync.OtherSave, useOther: sync.UseOther, keepThis: sync.KeepThisDevice);
```
Call `LoadNewer` at start: it hands over the cloud's save only when that can safely replace the one on the device. Return `false` to refuse it. Call `MarkChanged` after every save and `Update` every frame: it sends at most every 30 seconds. `Flush` sends now (after a purchase). When the player played on two devices, nothing is sent until you call `UseOther` or `KeepThisDevice`.

Without the helper, a cloud save has a `revision`. Send the one you loaded; when another device saved in between, `onConflict` gets the newer save and nothing is overwritten.

✅️ Weekly leaderboard
```c#
BaleWeeklyBoard weekly = new BaleWeeklyBoard(BaleManager.Instance.Server, "stars", BaleManager.Instance.User.id);
weekly.Add(stars);
weekly.Update(Time.unscaledTime);
weekly.Load(5, week => Show(week.top, week.me, week.secondsLeft), ShowError);
```
What the player earns is added up on the server, from every device, and starts again each Saturday at 00:00 in Tehran. What could not be sent is kept and sent later, and never counted twice.

## Server
`Server~` is one small Node.js server for **all** your games: no packages to install, data in one SQLite file. It needs Node.js 22.13 or newer, and HTTPS in front of it (for example a reverse proxy).

### Set up
You need an Ubuntu or Debian server and a domain that points to it.

1. Write a `config.json` like `config.example.json`: each game's id, its web address in `origins`, and its products with prices **in rials**. Tokens stay out of the file: `env:NAME` is asked for during setup.
2. Copy the `Server~` folder and your `config.json` to the server and run `sudo bash setup.sh api.example.com config.json`. It asks for the tokens (hidden), installs Node.js, nginx and an HTTPS certificate, checks the settings with Bale, and starts the server. It starts again by itself after a crash or a reboot.
3. In the game's `BaleConfig` turn on `useServer` and enter `https://api.example.com` and the game id.

To change the settings or update the server, run the same command again; the data and tokens stay. `sudo bale-server-check` checks the settings, `journalctl -u bale-server` shows the log.

On another system: Node.js 22.13 or newer, `npm start` and an HTTPS proxy to port 8080. The server listens only on its own machine unless `host` is set.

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
- 1.3.0: weekly leaderboard (`BaleWeeklyBoard`), a weekly post of the best players, `bale-server-post` for news. Players' names are cleaned of links, tags and markup.
- 1.2.0: `setup.sh` installs the server with one command; a settings check; daily backups; a reply to `/start`; `BaleCloudSync` keeps a save in the cloud. The server now listens only on its own machine by default (`host`) and does not start with wrong settings.
- 1.1.0: the web page keeps a 9:16 portrait shape on computers and wide screens; the page no longer stops in a normal browser outside Bale. A project that already has the page gets this with `OneUp/Bale/Reset Web Page To Package Version` (it replaces your own changes to the page).
- 1.0.0: first version.
