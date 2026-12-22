# Rockstar Games Launcher / Social Club: research notes

> **Nothing here is implemented.** This is a feasibility study of the Rockstar Games Launcher and its
> Social Club account as a fifth source. Everything below comes from reading the source of a
> third-party plugin, not from running anything: no Rockstar account was used and no request was sent.
> Treat every endpoint and field as **unverified** until it has been tried against a live account.

The study is based on
[Galaxy-Plugin-Rockstar](https://github.com/tylerbrawl/Galaxy-Plugin-Rockstar) by tylerbrawl, a plugin for
GOG Galaxy 2.0. The repository has a `LICENSE` file; **it was not read.** Until it is, nothing from the plugin
may be copied, and a file written from this note must name what it derives from (see Conventions in
`CLAUDE.md` and [ATTRIBUTION.md](ATTRIBUTION.md)). Rockstar publishes no API for any of this; a web
search for official documentation found none. The plugin is old: a GOG forum post of January 2024 lists the
Rockstar integration under "no current fix", and the plugin's own notes say Rockstar changed its API
before. Assume the endpoints have moved since.

## Verdict

- **Read only.** No way to award or change an achievement was found. The games award them. It would sit
  with Epic, not with GOG or Ubisoft Connect.
- **Few games.** The plugin lists achievements for about eight titles (below), not a whole library.
- **The sign-in is the unknown.** Social Club keeps its session in cookies and asks for a browser
  fingerprint when it renews it. Whether the embedded browser can hand that over to us at all is not known.

## What is read

| What | Where | Gives |
|---|---|---|
| The library | the Social Club site: `https://www.rockstargames.com/games/get-games.json` and `https://graph.rockstargames.com/` (operation `UserData`) | the games the account has played (the plugin keeps the list the site gives) |
| Installed games | the registry (`SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\<game>` and `Rockstar Games Launcher`) and the launcher's log | which games are installed and where; on this computer only, Windows only |
| Earned achievements | `GET https://scapi.rockstargames.com/achievements/awardedAchievements?title=<id>&platform=pc&rockstarId=<id>` with `Authorization: Bearer <token>` | an object keyed by achievement id; each value has `dateAchieved` (an ISO date) |
| The profile | `https://scapi.rockstargames.com/profile/getbasicprofile` | the Rockstar id and name; the plugin treats a request to it as the end of the sign-in |

The plugin keeps a hand-written table of games, with the `title=` value the achievements service wants:

| Game | `title=` |
|---|---|
| Grand Theft Auto V | `gtav` |
| L.A. Noire | `lan` |
| Max Payne 3 | `mp3` |
| Red Dead Redemption 2 | `rdr2` |
| Grand Theft Auto IV | `gtaiv` |
| GTA III, Vice City, San Andreas (Definitive Editions) | `gta3unreal`, `gtavcunreal`, `gtasaunreal` |
| Bully | none (the site's achievements are for the mobile game only) |

A game outside that table has to be added by hand when Rockstar releases one; nothing lists the games that
have achievements.

What is **not** there, so far as the plugin shows: a name, a description, an icon or a point value for an
achievement (the plugin returns only the id and the time), and a list of the achievements a player has
**not** earned. Where those would come from was not established. The `awardedAchievements` call lists
what is earned; without a second source "earned out of N" cannot be shown, and a count that looks complete
would be wrong. Unknown must stay `null`, not zero (see `CLAUDE.md`).

## Signing in

The plugin shows `https://signin.rockstargames.com/connect/authorize/rsg?lang=en-US&returnUrl=/` in a web
view and counts the sign-in as done when the page requests `https://scapi.rockstargames.com/profile/getbasicprofile`.
What it keeps afterwards is **cookies**, not a refresh token:

| Cookie | Role (as the plugin describes it) |
|---|---|
| `rsso*` (the name changes) | the long-lived sign-in; the plugin deletes the old one by pattern when a new one arrives |
| `RMT` | a refresh token, blank when it is not needed |
| `BearerToken`, `ScAuthTokenData2020` | the access token sent as `Authorization: Bearer` |

The session is renewed by requests to `https://socialclub.rockstargames.com/connect/refreshaccess` and
`https://www.rockstargames.com/auth/gateway.json?code=<refresh code>`, and a re-authentication `POST`s a
**browser fingerprint** as form data (`fingerprint2.js` and `HashGen.js` in the plugin compute it in the page).
The fingerprint is of the browser, not of the hardware, which is milder than EA's `pc_sign`, but it is
still a stable identifier we would send and have to say so in `PRIVACY.md`.

Things that do not fit the project as it is:

1. **Cookies may be `HttpOnly`.** The project's rule is that the page leaves the result in its address or its
   text or its local storage and a script on the page moves it to an address (see `IStoreAccount.SignInScript`).
   A script cannot read an `HttpOnly` cookie. If the bearer token only lives in one, the embedded browser
   gives us nothing to take, and the pattern fails. **Not known**; it is the first thing to look at.
2. **A session is more than a string.** A cookie jar (several cookies, with domains and paths) has to be kept
   in `~/.sac/rockstar.json` through `ISessionStore` and played back on every request.
3. **The fingerprint script** has to be run in the page, which brings in a 60 KB third-party script
   (`fingerprint2.js`) whose licence would also have to be checked.

## On this computer

The registry and the launcher's log say what is installed, and the launcher's folder
(`%LOCALAPPDATA%\Rockstar Games`) and the `Documents\Rockstar Games` folder hold logs, settings and save
files. **Nothing found says that any of them holds achievements.** Without a sign-in this source would
list installed games and no progress.

## If it were built

A new `AchievementCaretaker.Providers.Rockstar` assembly following the pattern of Epic: `RockstarProvider` as an
`IStoreProvider` and an `IStoreAccount`, every endpoint in `RockstarProvider.cs`, a named `HttpClient` per
request with a response size limit, the session through `ISessionStore` (a cookie jar, written atomically), the
sign-in end address checked to be `https` on `rockstargames.com`, and tests over a played-out store. The
library of a game with no entry in the table has no achievements and says so. No unlock, so no checkboxes
and no Commit. About the size of the Epic provider, with the sign-in and the missing definitions the unknowns.

## Before anything is built

1. **Where does the bearer token live after a sign-in?** Sign in on the page in the built-in browser and look
   at what script can reach (`localStorage`, `sessionStorage`, non-`HttpOnly` cookies). If nothing, stop.
2. **Do the endpoints above still answer**, with the token from step 1 and from outside the page?
3. **Where do names, descriptions, icons and the full list of a game's achievements come from?** Without that a
   count shows what was earned and not how many there are.
4. **Does the sign-in need the fingerprint**, or only its renewal?
5. **Licence of the plugin and of `fingerprint2.js`**, and whether anything is borrowed or only the endpoints
   are described.
6. A real account, and the project owner's go before a request is sent.

## Sources

- [Galaxy-Plugin-Rockstar](https://github.com/tylerbrawl/Galaxy-Plugin-Rockstar): `consts.py` (the sign-in
  address and the manifest), `plugin.py` (`get_unlocked_achievements`), `http_client.py` (the cookies, the
  renewal and the fingerprint), `game_cache.py` (the table of games and their `title=` values), `local.py`
  (the registry).
- [GOG forum: Rockstar integration not working](https://gog.com/forum/general_beta_gog_galaxy_2.0/rockstar_integration_not_working).
