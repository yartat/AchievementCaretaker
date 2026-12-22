# EA app: research notes

> **Nothing here is implemented.** This is a feasibility study of the EA app (EA Desktop, the
> successor of Origin) as a fifth source. Everything below comes from reading the source of a
> third-party plugin, not from running anything: no EA account was used and no request was sent.
> Treat every endpoint and field as **unverified** until it has been tried against a live account.

The study is based on reading
[galaxy-integration-ead](https://github.com/BellezaEmporium/galaxy-integration-ead), a fork by
BellezaEmporium of FriendsOfGalaxy's Origin plugin for GOG Galaxy. **Its licence was not checked.** Until it
is, nothing from it may be copied, and a file written from this note must name what it derives from
(see Conventions in `CLAUDE.md` and [ATTRIBUTION.md](ATTRIBUTION.md)). EA publishes no API for any of this;
a web search for official documentation found none.

## Verdict

- **Read only.** No way to unlock or change an achievement was found. The games award them through EA's
  services. It would sit with Epic, not with GOG or Ubisoft Connect.
- **Technically reachable**: a library and the earned achievements are one GraphQL service away.
- **Blocked in practice by the sign-in.** The login the plugin uses needs a `pc_sign` value, a hash of
  this computer's hardware signed with a key taken out of EA Desktop. See below. That, and not the
  endpoints, is the reason not to build it as is.

## What is read

All requests go to one GraphQL endpoint, `https://service-aggregation-layer.juno.ea.com/graphql`, with
`Authorization: Bearer <access token>` and the headers `x-client-id: EAX-JUNO-CLIENT` and
`referer: https://pc.ea.com/`. The plugin sends them as `GET` with the query in the address.

| What | Query (shortened) | Gives |
|---|---|---|
| Who | `me { player { pd psd displayName } }` | the player id (`pd`), the persona id (`psd`) and the name |
| The library | `me { ownedGameProducts(storefronts: [EA], platforms: [PC], ownershipMethod: [PURCHASE, REDEMPTION, ENTITLEMENT_GRANT], paging: {limit: 9999}) { items { originOfferId status product { id name gameSlug baseItem { title gameType } gameProductUser { ownershipMethods initialEntitlementDate entitlementId } } } } }` | the owned games, with a slug per game |
| A game's offer | a `games` query by slug | `achievementSetOverride` (the id of the game's achievement set), `installCheckOverride`, `executePathOverride`, `multiplayerId` |
| Earned achievements | `achievements(achievementSetIds: [...], playerPsd: "<persona>", showHidden: true) { id achievements { id name awardCount date } }` | the achievements of a set; one is earned when `awardCount == 1`, and `date` says when |
| Playtime | `me { recentGames(gameSlugs: [...]) { items { lastSessionEndDate totalPlayTimeSeconds } } }` | last played and playtime |

What is **not** there, so far as the plugin shows: a description, an icon, a rarity or a point value for an
achievement, and a list of the achievements a player has *not* earned. The achievements query returns the
set's entries with `awardCount`, but whether it lists the locked ones, and where a description or picture
would come from, was not established. A game with no `achievementSetOverride` has no achievements to show.

### Coverage is partial and has been unreliable

EA moved achievements with the account when it replaced Origin by the EA app, but players report that
tracking stopped for some games after the change (Mirror's Edge Catalyst and NFS Hot Pursuit Remastered are
named on EA's forums), and some EA titles carry their achievements on Steam or Xbox instead. A count
read from this service for such a game could be low or absent. If this source is ever built, "no
achievements" and "not tracked" must stay different answers (see "Unknown is null, not zero" in
`CLAUDE.md`).

## Signing in

The plugin signs in with an OAuth 2 authorization code and PKCE, in a web view.

| Step | Detail |
|---|---|
| Start | `https://accounts.ea.com/connect/auth?` with `response_type=code`, `client_id=JUNO_PC_CLIENT`, `display=junoClient/login`, `redirect_uri=qrc:///html/login_successful.html`, `locale`, `pc_sign`, `code_challenge` and `code_challenge_method=S256` |
| End | the page navigates to the redirect, `qrc:/html/login_successful.html?code=...`. The scheme is a Qt resource scheme of EA Desktop's own browser; whether the embedded web view reports a navigation to it was not checked |
| Exchange | `POST https://accounts.ea.com/connect/token` (`grant_type=authorization_code`, the code, the PKCE verifier, `token_format=JWS`) with the **client's secret** |
| Renew | the same endpoint with `grant_type=refresh_token` |
| Identity | read from the access token (a JWT): the plugin takes the user and persona ids from its claims |

Two things in that table are the problem.

1. **`pc_sign`.** It is built from the BIOS manufacturer and serial number, the baseboard serial, the
   OS serial and install date, the video controller's PCI id, the first disk's serial, a network adapter's
   MAC address and CPU identification (`cpuid`) data, plus a timestamp, hashed and signed with HMAC-SHA256
   under one of two keys that the plugin ships and that were taken from EA Desktop. The plugin refuses to
   start the sign-in if it cannot compute it. Using it would mean (a) reading this computer's hardware
   serials, (b) sending a fingerprint of the machine to EA in the address of the login page, and (c)
   presenting ourselves as EA Desktop with a credential that was extracted from it. The project does not
   read other applications' credentials and does not hide what it is; `PRIVACY.md` would also have to say
   that hardware identifiers leave the computer. **Whether the server accepts a sign-in without
   `pc_sign` is not known** and is the first thing to test (see below).
2. **The client secret.** `JUNO_PC_CLIENT` has a secret that comes from EA Desktop. This is the same kind
   of thing as Epic's launcher client, which the project already uses on the strength of Legendary, so by
   itself it has a precedent. Together with `pc_sign` it does not.

A session would be a refresh token and an access token, which fit `ISessionStore` (`~/.sac/ea.json`)
without change. The login page's own script (the plugin ticks `rememberMe` in it) would go in
`IStoreAccount.SignInScript`.

## On this computer

`%ProgramData%\EA Desktop\InstallData` (and `~/Library/Application Support/EA Desktop/InstallData` on macOS)
and the registry keys the games' manifests name tell **which games are installed and where**. They say
nothing about what the account owns and nothing about achievements. Without a sign-in this source would
be empty, so it is not an `ILocalStoreAccount` the way Ubisoft Connect is.

## If it were built

A new `AchievementCaretaker.Providers.Ea` assembly following the pattern of Epic: `EaProvider` as an
`IStoreProvider` and an `IStoreAccount` (one object, two roles), every endpoint in `EaProvider.cs`, a named
`HttpClient` per request with a response size limit, the session through `ISessionStore`, the sign-in end
address checked to be `qrc:` with the exact expected path, and tests over a played-out store like `FakeStore`.
Libraries are saved per account by the persona id. No unlock, so the window shows no checkboxes and no
Commit, as for Epic. Roughly the size of the Epic provider, with the sign-in the unknown part.

## Before anything is built

1. **Does the login need `pc_sign`?** Open the start address without it in a browser and see whether the
   login page loads and completes. If the server refuses, stop: the only way in is to forge a machine
   signature, and this project should not do that.
2. **Does the web view report the `qrc:` redirect?** If it does not, the code cannot be taken from the address
   and the way the Epic sign-in reads the page's text is the fallback.
3. **What does the achievements query return for a game the account has earned nothing in?** That
   decides whether locked achievements, descriptions and pictures can be shown at all.
4. **Licence of the plugin**, and whether anything is borrowed or only the endpoints are described.
5. A real account, and the project owner's go for each request that changes nothing but sends their
   identifiers to EA.

## Sources

- [galaxy-integration-ead](https://github.com/BellezaEmporium/galaxy-integration-ead): `backend.py` (the GraphQL
  queries), `http_client.py` (the token requests), `plugin.py` (the sign-in and the achievements flow),
  `pcsign_hash.py` and `pc_sign_ps.ps1` (the hardware signature), `lgames_manifests.py` (installed games).
- [EA: the EA app replaces Origin](https://www.ea.com/ea-app).
- EA's forums, for the reports of achievements not recorded after the move to the EA app.
