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
A cloud save has a `revision`. Send the one you loaded; when another device saved in between, `onConflict` gets the newer save and nothing is overwritten.

## Server
`Server~` is one small Node.js server for **all** your games: no packages to install, data in one SQLite file. It needs Node.js 22.13 or newer, and HTTPS in front of it (for example a reverse proxy).

1. Copy `Server~` to the server and `config.example.json` to `config.json`.
2. Add each game: its id, products with prices **in rials**, and its tokens. A value `env:NAME` is read from the environment, so tokens stay out of the file. `origins` lists the web addresses of your games.
3. Run `npm start`.
4. In the game's `BaleConfig` turn on `useServer` and enter the address and the game id.

To test payments, use Bale's test wallet token from its [docs](https://docs.bale.ai/) as `providerToken`; only the bot's owner can pay with it and no money moves.

The server reads the bot's messages itself (`getUpdates`), so a bot used here cannot also have a webhook or another program reading its messages.

## Security
- Every request carries Bale's signed player data and the server checks it, so a player cannot act as someone else. Prices always come from the server's config.
- A purchase counts only after Bale's own payment message reached the server.
- Scores are sent by the game, so a determined player can fake their own. Don't give prizes of real value by leaderboard.

## Changelog
- 1.1.0: the web page keeps a 9:16 portrait shape on computers and wide screens; the page no longer stops in a normal browser outside Bale. A project that already has the page gets this with `OneUp/Bale/Reset Web Page To Package Version` (it replaces your own changes to the page).
- 1.0.0: first version.
