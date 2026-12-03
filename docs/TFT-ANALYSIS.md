# Groq analysis → CalFitBot TFT

Current flow: robot CAPTURE → validated image and HX711 grams stored in app → ACK → user presses Analyze Food → Groq estimates macros for the measured portion → app shows review and posts the analyzed snapshot to the robot TFT. Capturing, receiving weight updates and saving do not send display updates. Press Analyze Food again to refresh the TFT. USDA is not called by new analyses. Older USDA meals and endpoints remain compatible.

## Install

1. Update **both** repositories on `feat/calfitbot-weight-nutrition`. Restart the backend after building it. Configure `Groq:ApiKey` and a vision-capable `Groq:Model` in backend user secrets/environment variables, never in the APK. No USDA key is required for this flow.
2. Keep the existing `AddUsdaNutritionAndScanIdentity` database migration applied; no additional schema migration is needed by this change.
3. Open `firmware/CalFitBotV41/CalFitBotV41.ino` in Arduino IDE. Set `WIFI_PASSWORD` locally. The distributed sketch deliberately contains a placeholder. Original pins, tare, calibration, camera and scan protocol are retained. Select your ESP32-S3 board with correct flash/PSRAM settings (compile check uses 16MB flash, OPI PSRAM). Install the libraries listed in the workflow. Flash the S3; ESP32-CAM firmware is unchanged.
4. Install the new **real-device** ARM64 APK, open CalFit, sign in and connect to the same hotspot as the robot. Existing Android NSD/mDNS discovery and manual IP fallback remain.
5. Tare/calibrate, place food, press CAPTURE on the robot, and wait for the image and measured grams. The TFT does not show nutrition yet. Press Analyze Food in the app. Food name, grams, kcal, protein, carbs and fat should appear on TFT. Test changing weight and saving: neither refreshes TFT. Analyze again to refresh.

## Optional firmware extension

`POST /nutrition`, `application/x-www-form-urlencoded` fields: `scanId`, `foodName` (printable ASCII, ≤64 characters), `weightGrams` (>0, ≤10000), `calories`, `proteinGrams`, `carbsGrams`, `fatGrams`. Empty nutrient fields mean unavailable and render `--`, not zero. Numbers use invariant decimal notation. Response `200 {"ok":true}`; invalid fields `400`; wrong/latest-unacknowledged scan or newer pending capture `409`. No changes to `/status`, `/weight`, `/scan`, `/photo`, `/ack`.

The screen stays active on the current page; automatic standby and the sleeping animation are removed. Analyzed results remain a snapshot until the next analysis or local navigation. Stale results cannot replace a newer capture. Older firmware returns 404 and the app explains that a firmware update is needed; the app's analysis/save still works. TFT uses its built-in ASCII font; the app preserves the full food name.

## Backend integrity

Groq provides estimated macros for measured grams. Derived per-100g estimates allow proportional recalculation when grams change; no additional model request is made for a live weight change. Unknown nutrients remain null in the snapshot. Server-authenticated, user-bound analysis tokens let meal saving validate the original estimates instead of trusting client totals. Tokens expire after one hour for new saves; re-analyze if expired. Persist ASP.NET Data Protection keys when hosting in containers/multiple instances, and share the same key ring/application identity across instances. Existing authentication, SQL storage and journal synchronization remain.

Automated HTTP/session/UI tests and compilation checks cannot verify touch calibration, hotspot isolation, HX711 calibration, real Groq account/model availability or TFT layout on physical hardware. Perform the steps above on the robot and phone.
