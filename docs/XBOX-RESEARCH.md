# Xbox / Microsoft Store: research notes

> **Nothing here is implemented.** This is a feasibility study of the Xbox app and the Microsoft Store
> (Game Pass for PC) as a fifth source. It rests on web search results, Microsoft's published Xbox Live
> reference as the search engine summarised it, and the author's knowledge of community libraries. **The
> reference pages themselves could not be read** (the documentation site served an empty shell to a plain
> request), no Microsoft account was used and no request was sent. Anything marked *unverified* below is
> from memory of how community clients work and must be tried against a live account before a line of
> code depends on it.

Of the launchers not yet in Caretaker, this is the only one with an achievement system of its own that a
client outside the game can read. The others were looked at and have nothing to manage; see the last section.

## Verdict

- **Read only.** Xbox Live achievements are awarded by the game, through the Xbox Live service. No call
  open to an ordinary application that awards or changes one was found. The source would sit with Epic,
  not with GOG or Ubisoft Connect: no checkboxes, no Commit.
- **The best documented of the candidates.** The service is Microsoft's own, its REST reference is
  public, and signing in is the standard Microsoft account flow. There is no extracted client secret and no
  forged device signature of the kind the EA app asks for (see [EA-RESEARCH.md](EA-RESEARCH.md)).
- **Partial coverage.** Only games that report to Xbox Live have anything: Game Pass for PC, Microsoft
  Store games, Xbox Play Anywhere titles. A game bought on Steam or Epic normally has none.
- **Needs a registered application.** Signing in to Xbox Live as a user goes through a Microsoft Entra ID
  (formerly Azure AD) application. The project would register one of its own, as a public client with no
  secret.

## What is read

The host for achievements is `achievements.xboxlive.com`. From the Xbox Live REST reference (found by search,
the pages not read in full):

| What | Address | Gives |
|---|---|---|
| A player's achievements | `GET https://achievements.xboxlive.com/users/xuid({xuid})/achievements` (filters such as `titleId` as query parameters) | the achievements, with the player's progress on each |
| One achievement | `GET https://achievements.xboxlive.com/users/xuid({xuid})/achievements/{scid}/{achievementid}` | its metadata and the player's data |

**Unverified**, from community clients such as `xbox-webapi-python`:

- The achievements calls carry the header `x-xbl-contract-version: 2` and
  `Authorization: XBL3.0 x=<user hash>;<XSTS token>`. The search did not confirm either; the header
  format it showed belonged to a different (purchase) endpoint.
- **The library and counts in one call.** `GET https://titlehub.xboxlive.com/users/xuid({xuid})/titles/titlehistory/decoration/achievement,image`
  lists the games the player has used, each with `currentAchievements`, `totalAchievements`,
  `currentGamerscore` and `totalGamerscore`, and a picture. If that holds, **a library listing already
  carries the counts**, unlike Epic and GOG, where counts cost a request per game. It would also mean there
  is no "Load progress" step for this source.
- A game's achievement list (names, descriptions, icons, gamerscore, whether it is secret or rare) is the first
  call above with a `titleId`. Rarity would come from `rarity` on each entry. Whether locked achievements
  and their descriptions are listed for a game the player has earned nothing in was not established.

The XUID (the account id) comes from the sign-in itself (below) and would be `IStoreAccount.AccountId`.

## Signing in

The chain, as one developer guide and a Microsoft document describe it (the order is confirmed, the
parameters are not):

| Step | Detail |
|---|---|
| 1. Microsoft account | an OAuth 2 authorization code with PKCE at `login.microsoftonline.com` / `login.live.com`, for the project's own Entra ID application. Scope, *unverified*: `XboxLive.signin XboxLive.offline_access` |
| 2. Xbox user token | `POST https://user.auth.xboxlive.com/user/authenticate` with the Microsoft access token (*unverified* address) |
| 3. XSTS token | `POST https://xsts.auth.xboxlive.com/xsts/authorize` for a relying party. Which one the achievements and title-history services want was **not** established; community clients use `http://xboxlive.com` (*unverified*) |
| 4. Calls | the XSTS token and the user hash go in the `Authorization` header |

The player needs an Xbox identity (a gamertag) tied to the Microsoft account, as Microsoft's own documents note.

How that fits the project:

- **The page does the signing in and we never see a password.** The Microsoft page is shown in
  `StoreSignInWindow`. A native application's redirect (`https://login.live.com/oauth20_desktop.srf`, *unverified*)
  carries the `code` in its address, which is what `SignInResultKind.Address` and `GetSignInResultKind`
  already do for GOG. The end address must be `https` on Microsoft's own host and the window shows the
  host, as the other stores' do.
- **The session is tokens**, which is what `ISessionStore` is for (`~/.sac/xbox.json`): the Microsoft
  refresh token, from which the Xbox user token and the XSTS token are renewed. Both are short-lived
  and are not saved. Never logged, printed or put in a message (see "A session file holds a refresh token" in
  `CLAUDE.md`).
- **The embedded browser is private**, as for the other stores, so a second account can sign in.
- **A registered application is a project-level fact.** Its client id is not a secret but belongs to
  whoever registers it, and Microsoft can restrict it. The project owner would register it, and its
  name, the permissions it asks for and the page where it is described would be listed in `PRIVACY.md`.

## On this computer

The Xbox app and the Microsoft Store keep installed games under `C:\Program Files\WindowsApps` and
`%LOCALAPPDATA%\Packages`, which an ordinary process cannot list. Nothing was found that says achievements
are cached on this computer in a readable form. Without a sign-in this source would be empty, so it is
an `IStoreAccount` and not an `ILocalStoreAccount` as Ubisoft Connect is.

## Risks and open questions

1. **Microsoft's terms for third-party clients of the Xbox Live services** were not read. They decide
   whether a public application may do this at all and what the registration must say.
2. **Whether an application of ours can obtain an XSTS token the achievements service accepts.** Community clients
   do, but Microsoft has tightened access to these services more than once, and a registration may be
   refused or limited.
3. **The reference could not be read.** Every address, header and field above marked *unverified* is a guess
   until a live request has been seen to succeed.
4. **Coverage.** A library made of the games on one Microsoft account is small and uneven, and mostly
   Game Pass. The usefulness is real but narrow.
5. **No unlocking.** A user who wants to set an achievement gets nothing from this source.

## If it were built

A new `AchievementCaretaker.Providers.Xbox` assembly following the pattern of Epic: `XboxProvider` as an
`IStoreProvider` and an `IStoreAccount` (one object, two roles), every endpoint in `XboxProvider.cs`, a named
`HttpClient` per request with a response size limit, the session through `ISessionStore`, a registration
in `AddXboxProvider` and tests over a played-out store (`FakeStore`). Libraries are saved per account by
the XUID. Counts that are not given are `null`, never zero. About the size of the Epic provider; the sign-in
chain is the largest part and is the part to check first.

## Before anything is built

1. **Register an Entra ID application** (a public client, the redirect and scopes above) and walk the
   chain by hand on a real account with a tool such as `curl`, writing down what each step really asks for
   and returns.
2. **Does `titlehistory` return counts**, and for which of the games on the account?
3. **What does the achievements call return for a game with nothing earned**: the locked entries and their
   descriptions, or nothing?
4. **Read Microsoft's terms** for third-party use of the Xbox Live services, and what the registration must
   promise.
5. A real account, and the project owner's go before a request is sent.

## Other launchers looked at

None of these has an achievement system a client could read or change, on what was found. The searches
were short; a missing result is not a proof.

| Launcher | Finding |
|---|---|
| **Battle.net** | The launcher has no achievements of its own. Blizzard has separate OAuth APIs per game (a World of Warcraft profile with character achievements, Diablo III profiles) that need a developer-registered client and work per character. A forum thread reports the API's WoW achievement points differing from the in-game total. For StarCraft II none was found, and a user on Blizzard's forum concluded there is none. No account-wide endpoint was found. |
| **Amazon Games** | The unofficial client [Nile](https://github.com/imLinguin/nile) lists and installs the library. Nothing about achievements was found. |
| **itch.io** | A documented API (`api.itch.io`) lists owned keys. It has no achievements; an old forum answer says it cannot. |
| **Bethesda.net** | Closed in 2022. |
| **Riot, Wargaming, Paradox, Humble** | Not looked at; none is known to have an achievement system. |

Outside launchers, PlayStation Network (trophies; unofficial; needs the player's `npsso` cookie, which does not
fit the rule against taking a credential from somewhere else) and RetroAchievements (a public API with the
player's own key; the games are emulated) have real achievement systems. Neither was studied.

## Sources

- [Xbox Live REST: achievements URIs](https://docs.microsoft.com/cs-CZ/gaming/xbox-live/api-ref/xbox-live-rest/uri/achievements/atoc-reference-achievementsv2)
  and [title history](https://devdocs.xbox.com/reference/live/rest/uri/titlehistory/atoc-reference-titlehistoryv2),
  as found by search; not read in full.
- Microsoft's [Xbox Live and Microsoft Store service-to-service documents](https://learn.microsoft.com/en-us/gaming/gdk/_content/gc/commerce/service-to-service/xstore-requesting-a-userstoreid-from-services)
  for the Microsoft account, Xbox user token and XSTS token order.
- Community clients such as `xbox-webapi-python`, from memory, for the headers and the title history address.
- [Blizzard's forum: WoW API update](https://us.forums.blizzard.com/en/blizzard/t/world-of-warcraft-api-update-visions-of-nzoth/3461),
  [StarCraft II achievements API](https://us.forums.blizzard.com/en/sc2/t/achievements-api-or-data-scrapping/602),
  [itch.io: scoreboard and achievements API](https://itch.io/t/17579/scoreboard-and-achievements-api).
