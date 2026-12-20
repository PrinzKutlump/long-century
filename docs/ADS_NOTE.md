# Ads design note (ADS1a)

Status: approved by the owner on the 20 Dec 2026 card (N1): rewarded video ads only, outside the map, never during a month, consent for EU/UK, and the game must still work fully offline. This note feeds ADS1b to ADS1e (#1506 to #1509). It changes no game rules, no save format, and no state hash.

## 1. What ads are allowed

- **Rewarded video only.** No banners, no interstitials, no splash ads, no ads in the simulation or in the map area. The player chooses to watch; nothing plays on its own.
- **Outside the map.** The ad button lives in the shell or settings, never on the map canvas, a province card, a decision card, a dispatch or the top bar over the map. The button is hidden while the map is the active screen.
- **Never during a month.** No ad may start while a month is running or pending a player choice. If the player opens the ad button while a month is in progress,
  the button is disabled and says why ("Pause the game before watching an ad"). If an ad is open, the game clock is paused; no month tick, no auto-advance
  and no event card timer runs behind the ad.
- **Fully playable without ads.** Refusing consent, being offline, or an ad failing to load leaves every game feature available. The ad button shows the reason in plain English when no ad is available.

## 2. Flow and reward

- The button opens a short confirmation that names the reward and that the grant is once per completed watch.
- The ad plugin runs outside the Godot game loop. On completion, the plugin returns a one-use completion token; on cancel, failure, or app background, nothing is granted.
- `ad_reward.gd` accepts a completion token at most once: it records the token/id (and month/wall time only for the log) in the player's local settings,
  grants the reward through the normal command layer, and ignores a duplicate delivery of the same token. A save/load between watch and grant must not grant twice.
- The reward is a small in-game grant defined in one data table, the same for every nation. It is applied through the same commands as a normal player action,
  so the state hash changes only if a reward is actually claimed and never during a month tick. No reward changes combat odds, nation rules or other nations.
- The reward id, token used and grant result go into the normal dispatch/news log in plain English.

## 3. Consent (EU and UK)

- On first run in the EU or UK (region from the store/device locale setting, no network lookup), `ad_consent.gd` shows the consent text before any ad SDK is initialised.
  The text names the ad provider, says game progress is stored on the device, and explains that refusing consent still allows full offline play.
- Consent choice is stored locally. No ad request is made before a choice. "Refuse" keeps ads off (the ad button stays disabled with the reason) and uses no personalised ads. "Change consent" is always reachable in Settings.
- Outside the EU/UK the standard non-personal ads setting is shown once with the same wording. The consent text is in `godot/ui/strings.csv` and is shared by all screens.
- The game itself makes no network calls. Only the ad plugin talks to the network, and only after consent and an explicit button tap.

## 4. Offline and privacy

- With no connection, the game runs exactly as before: no retries, no blocking dialogs, no error in the simulation. An ad request just fails and the button says "No ad available offline".
- No credentials, account, personal details or user content leave the device. The game keeps its current offline save path; the ad plugin is the only boundary and is covered by the consent text.
- No player-generated content or chat is involved.

## 5. Where it lives (tickets ADS1b to ADS1e)

| Ticket | File | Acceptance check |
|---|---|---|
| ADS1b | `godot/tests/test_ad_not_in_month.gd` | An ad cannot show while a month is running or a card is pending; the button is disabled with its reason |
| ADS1c | `godot/ui/ad_button.gd`, `godot/ui/strings.csv` | Button is visible only outside the map; disabled state explains why; waits for consent |
| ADS1d | `godot/ui/ad_reward.gd` | Reward granted once per completed watch; duplicate/cancel/failure grants nothing |
| ADS1e | `godot/ui/ad_consent.gd`, `godot/ui/strings.csv` | EU and UK first-run consent text is shown before the ad plugin; refusal still allows full offline play |

## 6. Hash, tests and open points

- Seed-7 state hash: unchanged unless a reward is claimed; the normal new-game and seed-7 checks are unaffected because no ad runs in the simulation.
- The layout rules stay landscape-only: the ad button and consent text pass the 915x412 and 640x360 layout checks, with 44 px targets and no text overflow at 125%.
- Not covered here: the Play/AdMob account setup, privacy policy URL and store data-safety form (release work); ad mediation choice; reward amounts (to be set in data before ADS1d).
