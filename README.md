# Brew & Bullets

A portrait mobile territory-strategy roguelite built around three resources: **Money**, **Beer**, and **Ammunition**.

Update 1.1 transforms the original prototype into a tactical campaign: every district can be assaulted, influenced, or rallied; rival pressure responds to player heat; missions and levels provide short-term goals; and a new illustrated city map makes territory ownership immediately readable.

## Core loop

- Your headquarters and owned districts generate resources every second.
- Choose between three tactical approaches to capture each district.
- Manage heat and reputation: loud victories provoke raids while popular victories unlock safer rallies.
- Complete campaign missions, level up, react to events, and upgrade the Market, Brewery, and Armory.
- Defend against escalating rival counterattacks and retake fortified districts.
- Capture every district to complete the city campaign.

Progress is saved automatically on the device.

## Open and play

1. Open the repository folder in Unity `6000.4.9f1`.
2. Open `Assets/Scenes/Main.unity`.
3. Press Play. The interface is designed for portrait orientation and touch input.

## Android build

1. Install Unity's Android Build Support module (SDK, NDK, and OpenJDK included).
2. Choose **File > Build Settings > Android > Switch Platform**.
3. Add `Assets/Scenes/Main.unity` to Scenes in Build.
4. Configure the same upload keystore used by the published app under Android Publishing Settings.
5. Use **Brew & Bullets > Build Play Store Bundle** to produce `Builds/Android/BrewAndBullets-1.1.0.aab`.

Package identifier: `com.greenjokerxi.brewandbullets`.

Existing `brew_bullets_campaign_v1` saves are migrated automatically to the Update 1.1 format.
