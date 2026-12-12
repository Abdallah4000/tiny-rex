# Tiny Rex: publishing on Google Play

Everything in the game is ready. These are the steps only you can do (accounts, ids, uploads). Work through them in order.
Ads and purchases code details: MONETIZATION.md.

## 1. Put the privacy policy and terms online (15 min, free)
Google needs a public web address for the privacy policy; the terms go next to it.
The pages are ready, contact e-mail **plunkivastudio@gmail.com**, each folder holds one `index.html`:
`StoreArt/legal/privacy-policy/` and `StoreArt/legal/terms-of-service/` (the same way Doodlenap's privacy page is hosted).
1. Host each folder as its own **Cloudflare Pages** project: dash.cloudflare.com → Workers & Pages → Create →
   Pages → *Upload assets* → project name **`tiny-rex-privacy-policy`** → drop the `privacy-policy` folder → Deploy.
   Again with project name **`tiny-rex-terms`** and the `terms-of-service` folder.
   They are then at `https://tiny-rex-privacy-policy.pages.dev/` and `https://tiny-rex-terms.pages.dev/`.
   (Those names are already in the game and in the pages' links to each other. If Cloudflare gives a different
   address, e.g. the name is taken, change it in both `index.html` files and in step 3.)
2. Open both links on your phone to check them.
3. In Unity, select `Assets/_Game/Resources/TinyRexAdsConfig.asset` and check **Privacy Policy Url**,
   **Terms Of Service Url** and **Support Email** (a new asset gets these values by itself; an older asset made
   before this change still has empty fields, so paste them). The rows then appear in the game's Settings.

## 2. Make ads work (AdMob)
1. **Create the AdMob account**: admob.google.com, sign in with the same Google account as the Play Console, and add
   your payment and tax info (Payments → Settings).
2. **Add the app**: Apps → Add app → Android → "Is it listed on a store?" **No** for now (link it after the Play
   listing is live) → name "Tiny Rex: Dino Town". Copy the **App ID** (`ca-app-pub-XXXX~YYYY`).
3. **Create 2 ad units** in that app: **Interstitial** ("Tiny Rex interstitial") and **Rewarded** ("Tiny Rex rewarded",
   reward: 1 "reward"). Copy both ids (`ca-app-pub-XXXX/ZZZZ`).
4. **Consent form (GDPR, required in Europe)**: Privacy & messaging → GDPR → Create message → pick the app, your
   privacy policy URL, languages → Publish. (The game already shows it at start where needed, and Settings shows a
   "Privacy choices (ads)" row there.)
5. **Plugin in Unity**: download the latest *Google Mobile Ads Unity plugin* `.unitypackage` from
   github.com/googleads/googleads-mobile-unity/releases → Assets → Import Package → Custom Package → import all.
   Let it resolve Android dependencies (Assets → External Dependency Manager → Android Resolver → Force Resolve).
6. Assets → Google Mobile Ads → Settings → paste the **Android App ID**.
7. Edit → Project Settings → Player → Android → Other Settings → **Scripting Define Symbols** → add `PLK_ADMOB` → Apply.
8. Paste the two ad unit ids into `TinyRexAdsConfig.asset`. Keep **Use Test Ads ON** while testing on your phone
   (Google's test ads, safe to tap). Never tap your own real ads.
9. **app-ads.txt** (AdMob asks for it after launch): AdMob → Apps → your app → app-ads.txt shows one line. Put it in
   a file named `app-ads.txt` at the root of the website you list as "Website" on the Play page (with GitHub Pages:
   a repo named `<your-github-name>.github.io` with `app-ads.txt` in it).
10. Only for the release build: turn **Use Test Ads OFF**.

## 3. Purchases (Google Play Billing)
1. Window → Package Manager → Unity Registry → **In-App Purchasing** → Install. Add `PLK_UNITY_IAP` to the Android
   Scripting Define Symbols (next to `PLK_ADMOB`, separated by `;`).
2. Products are created in the Play Console after the first upload (step 5). The ids and prices are in MONETIZATION.md.

## 4. Build the app bundle
1. Player Settings → Android → Publishing Settings → **Keystore Manager** → create a new keystore. Back up the file and
   both passwords somewhere safe. Every update must be signed with it.
2. Player Settings → Android → Other Settings: **Target API Level** = highest installed; **Scripting Backend** IL2CPP;
   **Target Architectures** ARMv7 + ARM64. Version: raise **Bundle Version Code** by 1 for every upload.
3. Run **Tiny Rex → Update Project** once (it sets the app icon and the loading screen), then
   **Tiny Rex → Build → Google Play - App Bundle (AAB)**. It lists anything that's still missing.

## 5. Play Console
1. **Create app**: name "Tiny Rex: Dino Town", Game, Free, accept the declarations.
2. **Testing first (rule for new personal accounts)**: you must run a **Closed test with at least 12 testers for
   14 days in a row** before you can apply for Production. Testing → Closed testing → Create track → add a list of
   testers' Gmail addresses → upload the AAB → roll out → send them the opt-in link. Ask them to keep the game installed
   for the 14 days.
3. **App content** (left menu → Policy → App content), fill every item:
   - Privacy policy: `https://tiny-rex-privacy-policy.pages.dev/`.
   - Ads: **Yes, my app contains ads**.
   - App access: all functionality is available without special access.
   - Content rating: take the IARC questionnaire (category Game; no violence, no gambling with real money, has ads,
     has in-app purchases, no user chat). Expect Everyone / PEGI 3.
   - **Target audience: 13+** (pick "13–15, 16–17, 18 and over"). If you include under-13 ages the game must join the
     Families program and use only Families-certified ad settings; don't pick it unless you want that work.
     Answer "No" to "could the app unintentionally appeal to children" only if you believe so; if you say Yes, Google
     reviews the store page more strictly (keep the screenshots and text mild and honest, which they are).
   - Data safety, answer like this:
     - Collects data: **Yes**. Shared: **Yes** (with the ad network). Encrypted in transit: **Yes**.
       Users can request deletion: **No** (nothing is stored by us; say the data is on the device).
     - Data types: **Device or other IDs** (advertising ID): collected + shared, for Advertising and Analytics, not optional.
       **App activity → App interactions**: collected + shared, for Advertising/Analytics.
       **App info and performance → Crash logs, Diagnostics**: collected, for Analytics.
       **Location → Approximate location** (from IP, by AdMob): collected + shared, for Advertising.
       **Financial info → Purchase history**: collected, for App functionality (only if IAP is on).
   - Government app: No. Financial features: None. Health: No. News: No.
4. **Main store listing** (Grow → Store presence → Main store listing). Upload from `StoreArt/GooglePlay`:
   - App icon: `icon-512.png`
   - Feature graphic: `feature-graphic.png` (1024×500)
   - Phone screenshots: `screenshots/01.png … 05.png` (1080×1920). **Use real captures** (step 6) before you submit:
     Google rejects screenshots that don't show the real game.
   - Short description (80 max): `Hatch cute baby dinos and build the coziest little dino town!`
   - Full description: below.
   - Category: Simulation (or Casual). Tags: Idle, Tycoon, Cute. Contact e-mail: your support e-mail. Website: optional.
5. **Products**: Monetize → Products → In-app products → create each id from MONETIZATION.md (status Active).
6. **Production**: after the 14-day closed test, Dashboard → Apply for production, then create a Production release
   with the AAB. Review usually takes 1–7 days.

## 6. Store screenshots from the real game (15 min)
1. **Tiny Rex → Store Shots** → *Render dinos, Pip and rooms* (sharp 2048 px dinos for the logo and screenshots).
2. Game view → **1080x1920** → Play. In the Store Shots window:
   - *Showcase town* (your own save is backed up first) → *Camera: whole town* → Save as **town** → Capture.
   - Open Hatch, tap Hatch → Save as **hatch**, tick *Include the game UI* → Capture when the baby jumps out.
   - *Dinos go to bed* → wait until they lie in the nursery beds → Save as **bedroom** → Capture.
   - *Camera: café close-up* → **cafe** → Capture. Tap a dino → wardrobe → **wardrobe** (with UI) → Capture.
3. Stop Play → *Restore my save*.
4. `cd Tools/StoreArt` → `npm install` (once) → `node storeart.js`. The store images in `StoreArt/GooglePlay` now
   show your captures with the captions. Logo: `node logo.js` makes the options, `node logo.js StoreArt/logo B` picks one.

## Store text (full description)
```
Welcome to Tiny Rex: Dino Town, the coziest idle town full of baby dinosaurs!

🥚 HATCH CUTE DINOS
Crack open eggs and meet Rexes, Trikes, Long-necks, Stegos and the rare Golden Rex. Every egg is a surprise!

🏡 BUILD YOUR DINO TOWN
Open a Nursery, a Café, a Playground, a School, a Bakery, a Pool and many more. Each place makes your little dinos happy
and earns coins.

🛋️ DECORATE EVERY ROOM
Buy beds, toys, tables, wallpaper and floors. Watch every room grow cozier as you upgrade it.

💼 HIRE MANAGERS, EARN WHILE YOU RELAX
Managers collect coins for you, even while you're away. Come back to a pile of coins!

🎩 DRESS UP YOUR DINOS
Caps, crowns, capes, skateboards and little bikes. Make your dinos the most stylish in town.

🗺️ TRAVEL TO NEW TOWNS
Finish a town and travel to the next one, each with its own look and its own little hats.

Pip the explorer dino guides you every step of the way. Relaxing, cute and easy to play, perfect for short breaks.

Tiny Rex: Dino Town is free to play. It contains ads and optional in-app purchases.
```
