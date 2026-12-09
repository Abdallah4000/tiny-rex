# Tiny Rex: ads, purchases and store builds

The game code is ready. These steps connect it to the real ad networks and stores. Until a step is done, the game
falls back safely: test ads and a test store in the Editor; no ads and no purchases in builds.

## What the game does (already built)

| System | Where | Rule |
|---|---|---|
| Reward offers | `UI/Monetization.cs` → `OfferBubble` | A bubble on the right every 2.5–4 min, 45 s countdown: coins (5 min of income), 5 gems, 1 egg or ×2 for 10 min. Watch a video → reward. Never in the tutorial or while a window is open. |
| Interstitial ads | `UIRoot.TickMoney` | At most one every 10 min of play, only right after a window closes. None in the tutorial, hatching, or after a rewarded video. None after No Ads. |
| No Ads | Shop → Special offers, Settings → Remove ads | Non-consumable. Rewarded videos stay (the player chooses them). |
| Shop | `UI/Popups.cs` → `ShopPanel` | Starter pack (once), No Ads, eggs (video / gems), boosts and coin piles (gems), dino clothes, gem packs. |
| Dino clothes | `Dinos/Wardrobe.cs` | Each piece is for one species and is worn by every dino of it. 3 for coins (Red Cap, T-shirt, Glasses: minutes of income, so they fit every town); the other 11 are real-money products (hidden where there's no store). |
| Platforms | `Platform/TinyRexPlatform.cs` | Android: AdMob + Google Play Billing. CrazyGames: CrazyGames ads. itch.io: no ads, no store (hidden). |

## Product ids (create these in Google Play Console → Monetize → Products)

| Id | Type | Suggested price | Gives |
|---|---|---|---|
| `com.plunkivastudio.tinyrex.gems_80` | In-app product (consumable) | $0.99 | 80 gems |
| `com.plunkivastudio.tinyrex.gems_500` | consumable | $4.99 | 500 gems |
| `com.plunkivastudio.tinyrex.gems_1200` | consumable | $9.99 | 1200 gems |
| `com.plunkivastudio.tinyrex.starter_pack` | consumable (offered once) | $1.99 | 300 gems, 5 eggs, Skateboard |
| `com.plunkivastudio.tinyrex.noads` | non-consumable | $2.99 | no interstitial ads |

Dino clothes (all non-consumable, id = `com.plunkivastudio.tinyrex.outfit_` + piece id; worn by every dino of that species):

| Id suffix | Piece | Dino | Suggested price |
|---|---|---|---|
| `flowercrown` | Flower Crown | Trike | $0.99 |
| `scarf` | Striped Scarf | Long-neck | $0.99 |
| `bluewool` | Woolly Hat | Stego | $0.99 |
| `pinkbow` | Pink Bow | Long-neck | $0.99 |
| `tophat` | Top Hat | Rex | $1.49 |
| `sunglasses` | Cool Shades | Stego | $1.49 |
| `skateboard` | Skateboard | Rex | $1.99 |
| `bicycle` | Little Bike | Trike | $1.99 |
| `cape` | Hero Cape | Golden Rex | $1.99 |
| `car` | Toy Car | Stego | $2.99 |
| `royal` | Royal Crown | Golden Rex | $2.99 |

## Google Play (Android)

1. **Unity In-App Purchasing**: Window → Package Manager → Unity Registry → *In-App Purchasing* → Install.
   Then Player Settings → Android → Scripting Define Symbols: add `PLK_UNITY_IAP`.
2. **AdMob**: download the Google Mobile Ads Unity plugin (v9+) from GitHub (googleads-googlemobileads-unity →
   Releases) and import the .unitypackage. Assets → Google Mobile Ads → Settings: paste your **AdMob App ID**.
   Add `PLK_ADMOB` to the Android Scripting Define Symbols.
3. **Ad units**: in the AdMob console create one *Interstitial* and one *Rewarded* unit. Paste the ids in
   `Assets/_Game/Resources/TinyRexAdsConfig.asset`, fill **Privacy Policy URL**, and turn **Use Test Ads** off only
   for the real release.
4. **Keystore**: Player Settings → Android → Publishing Settings → Keystore Manager → create one. Back up the file and
   both passwords: every update must be signed with it.
5. **Build**: Tiny Rex → Build → Google Play - App Bundle (AAB). Upload it to *Internal testing* first.

## CrazyGames

1. Import the CrazyGames Unity SDK v3 (developer portal → Docs → Unity SDK). Add `PLK_CRAZYGAMES` to the
   **WebGL** Scripting Define Symbols.
2. Tiny Rex → Build → CrazyGames - WebGL folder. Upload the whole `Builds/CrazyGames` folder (portrait 9:16).

## itch.io

Tiny Rex → Build → itch.io - Release ZIP. Upload the ZIP as an HTML game played in the browser (540 × 960, mobile
friendly, fullscreen button). There are no ads or purchases on itch.io: the game hides them by itself.
