> Current analysis/display flow: see [TFT-ANALYSIS.md](TFT-ANALYSIS.md). New analyses use Groq macro estimates with measured grams; the USDA material below describes the retained legacy flow.

# CalFitBot measured-weight nutrition

## Deploy matching backend and app

Both repositories use `feat/calfitbot-weight-nutrition`. The mobile branch reuses the
existing measured-weight V4.1 receiver rather than the subsequent photo-only sketch.
Use the original V4.1 firmware with HX711 capture weights; no firmware changes or
new robot endpoints are required. A photo-only robot cannot supply measured grams.

The new backend identifies food with Groq Vision, searches USDA Foundation/SR Legacy
records, retrieves per-100g nutrients, and scales each known amount as
`per100g * HX711 grams / 100`. Groq is not used to estimate grams or nutrient values.
Foundation/SR Legacy records are used because their values are per 100g; branded
serving-sized records are rejected. All available nutrient IDs/units are retained;
missing required nutrients remain null and true reported zeros remain zero.

### Backend configuration (on the machine running CalFit.Api)

Pull the backend feature branch, then set these using local .NET user-secrets or
backend environment variables. Never put production secrets in GitHub or the APK.

```powershell
Set-Location "C:\Users\azuree\Pictures\CalFit.Api"
git fetch origin
git switch feat/calfitbot-weight-nutrition
git pull --ff-only
dotnet user-secrets set "Groq:ApiKey" "YOUR_GROQ_KEY" --project .\CalFit.Api
dotnet user-secrets set "Groq:Model" "YOUR_CURRENT_GROQ_VISION_CAPABLE_MODEL" --project .\CalFit.Api
dotnet user-secrets set "Usda:ApiKey" "YOUR_USDA_FOODDATA_CENTRAL_KEY" --project .\CalFit.Api
```

Obtain USDA's key at https://fdc.nal.usda.gov/api-key-signup . Select an available
image-capable model from the Groq console. The server deliberately has no fallback
to a text-only model. Keep existing Jwt:Key, Jwt:Issuer, Jwt:Audience and
ConnectionStrings:CalFitDatabase configuration. Their environment equivalents are
`Groq__ApiKey`, `Groq__Model`, `Usda__ApiKey`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`
and `ConnectionStrings__CalFitDatabase`. .NET user-secrets load in Development only;
use environment variables or a secret manager for production.

USDA requests put the API key in the `X-Api-Key` header, not request URLs. References
are cached in backend memory for 24 hours. A provider failure is shown as an error,
not substituted with invented nutrition. Runtime USDA/Groq keys are not available
in the development Cloud computer; live Groq identification has not been tested.
One public USDA request was verified using USDA's public demo key, and its response
is recorded as a backend test fixture.

### Database migration

Back up your database and review the script before applying it. Existing rows are
preserved: two nullable columns (`NutritionJson`, `ScanId`) and a filtered unique
index `(UserId, ScanId)` are added. The existing UserId index is retained.
`NutritionJson` stores the full selected food, USDA reference, per-100g amounts,
scaled amounts, units and match warning. Old/manual meals remain supported.

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project .\CalFit.Api
```

The checked-in `deployment-migrations.sql` is an idempotent SQL Server script for
review/manual deployment. The design-time factory reads local appsettings/user-secrets and environment variables.
Set `ConnectionStrings__CalFitDatabase` to your intended database before running
the update if it differs from local configuration. Its fallback is local SQL Server, database CalFitDB, integrated auth.
It does not require AI/JWT secrets to generate a migration. The migration was not
applied to the user's SQL Server here. Backend persistence tests use SQLite to
exercise EF serialization, user isolation and sequential idempotency.

Start the backend on its existing port, then tunnel it if needed:

```powershell
dotnet run --project .\CalFit.Api --urls http://127.0.0.1:5206
# A second terminal:
cloudflared tunnel --url http://127.0.0.1:5206
```

Use the resulting HTTPS base URL in the mobile app's API connection settings.
Cloudflare is for the backend, not the robot's local HTTP API.

### Mobile APK

Install the real-device ARM64 APK from the feature branch's successful
`CalFitBot integration` workflow, or build locally:

```powershell
Set-Location "C:\Users\azuree\source\repos\CalFit_Frontend"
git fetch origin
git switch feat/calfitbot-weight-nutrition
git pull --ff-only
dotnet build .\CalFit\CalFit.csproj -t:SignAndroidPackage -c Debug -f net10.0-android -r android-arm64 -p:CalFitBotSimulation=false -p:EmbedAssembliesIntoApk=true -p:AndroidPackageFormats=apk
```

Output: `CalFit/bin/Debug/net10.0-android/android-arm64/*-Signed.apk`.
Debug signing is for test installation, not Google Play publishing. To simulate
robot traffic, clean Debug output and build with `CalFitBotSimulation=true`; the
actual app still uses the real backend for login/AI/saving. No simulator controls
are rendered in a real-device or Release build.

## Receive, analyze and save

1. Join the robot to the phone hotspot `calfit`; use the firmware's configured
   credentials. Keep the phone and robot on the same local network.
2. Sign in and keep CalFit active. The shared receiver tries the last verified
   address, Android NSD `_calfitbot._tcp.local.`, then `calfitbot.local`. Scanner's
   Robot connection panel provides a manual local-IP fallback. An explicitly entered
   manual IP stays pinned until changed/cleared; automatic mode handles DHCP changes.
3. Tare/calibrate the HX711, put food on the platform and press CAPTURE on the robot.
   Original V4.1 publishes pending data after a fresh JPEG and valid weight; it does
   not have a separate SUBMIT step. Its CAPTURE control is on the touchscreen.
4. `/status` is polled every two seconds without overlapping requests. `/scan` gives
   scanId, captured grams and photoBytes. JPEG bytes and native decoding are checked,
   and image + metadata are committed together before POST `/ack`. Duplicate IDs
   reuse persisted receipts; repeat ACKs do not create meals.
5. The existing scanner opens automatically in the foreground. Captured grams stay
   paired with the photo. No AI request or meal save happens automatically.
6. Tap Analyze Food. Groq identifies the food; USDA provides reference values. All
   results are labeled estimated because a photo match and reference recipe are
   uncertain. Check preparation/raw-vs-cooked/edible portion; mixed dishes can differ
   substantially. Select another suggested USDA reference or search for a closer one.
7. With "Update this meal from the live scale" enabled (default), positive fresh
   `/weight` readings update the measured portion and rescale all nutrients locally,
   without another Groq request. Disable it to freeze the portion for this photo.
   Pre-capture cached live readings are cleared when a new receipt arrives. A zero,
   missing or invalid live reading retains the captured/last positive measurement
   with an explicit notice. No AI/manual weight is substituted. Valid food weight
   must be >0 and <=10000g to analyze/save.
8. Micronutrients retain their reported units; IU is never silently converted to
   micrograms and distinct nutrient IDs/forms remain distinct. Missing is shown as
   "—", not zero. Sodium of 0 mg, for example, is a reported zero.
9. Save. The backend refetches/caches the selected USDA reference and recomputes
   totals from measured grams; submitted nutrient totals are not trusted. ScanId
   prevents duplicate POSTs per user while the saved meal exists. A changed payload
   for an already-saved scan returns 409 rather than creating a second meal.
10. Dashboard refreshes after save. Daily nutrient totals show known-meal coverage;
    unknown entries are not counted as known zeros. Legacy manual meals contribute
    their recorded macros; their unrecorded micronutrients remain unavailable.
    Saved-meal details show the persisted nutrient snapshot and source match.

## Operational limits and physical checks

- Reception pauses/cancels while the app is inactive, resumes on return, and does
  not start an Android activity over the lock screen. Sign-out stops reception and
  owner data are isolated. HTTP-responsive robot standby is not disconnection;
  missing live weight in standby retains the captured measurement.
- One unsaved robot draft is held at a time. Finish/discard it before another
  pending scan is received, so the previous photo is not overwritten. Photo/scan
  receipt survives restart; in-progress AI form edits are not a persisted draft.
- Native Android NSD/multicast on a hotspot host, manual IP fallback, HX711 accuracy,
  UART JPEG transfer, actual Groq food identification and SQL Server deployment
  need physical/operator validation. No robot/phone tests were performed here.
- Existing firmware returns early while the motor is held, skipping HTTP servicing;
  release the motor before transfer or adjust firmware scheduling separately.
- Radio loss, firmware RAM loss on reboot, missing/negative weights, capture/ACK
  races, standby and app resume should be checked with real hardware. ACK 404 is
  not treated as successful reception. V4.1 accepts repeated ACK for its latest ID.
- USDA matching is a reference estimate, not a laboratory analysis or medical claim.
  Food IDs and sources are stored so uncertain matches can be audited.

## Verification

Backend: `dotnet run --project tests/CalFit.Nutrition.Tests` tests scaling, units,
null/zero, repeat updates, invalid weights, serving-basis rejection, API headers/cache,
Groq identification-only behavior, canonical saving, scan idempotency/account
isolation and legacy records. SQLite persistence is tested; SQL Server migration
script/model consistency is checked separately.

Mobile: `dotnet run --project tests/CalFitBot.Tests` checks protocol, storage-before-ACK,
retries, duplicates, null weight, standby, user ownership and foreground lifecycle.
The browser harness compiles the actual scanner/dashboard and exercises a 385g
capture, 200g live update, scaling without re-identification, null-vs-zero, saving
200g, duplicates and background/resume. It uses explicit backend doubles. GitHub
Actions builds signed test APKs and compiles Release with AOT disabled for the check.

Modified backend: FoodAiService/Controller, new UsdaFoodService and nutrition models,
Meal/CreateMealRequest/MealService, meals controller, DbContext/design factory,
DashboardService/Summary, migration/snapshot, package versions, tests and CI.
Modified mobile: existing receiver registration/lifecycle and models reused, scanner,
API client/models, NutritionDetails, dashboard, meal details, legacy camera adapter
comment, CSS, tests and CI. No duplicate scanner or firmware changes were introduced.
