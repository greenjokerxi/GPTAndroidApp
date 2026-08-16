# Brew & Bullets

A small mobile-first Unity strategy prototype built around three resources: **Money**, **Beer**, and **Ammunition**.

## Core loop

- Your headquarters and owned districts generate resources every second.
- Spend ammunition and beer to capture neutral or enemy districts.
- Spend money to upgrade the Market, Brewery, and Armory.
- Defend your territory from periodic raids. A raid consumes ammunition; an undefended district is lost.
- Capture every district to win the current campaign and continue building your economy.

Progress is saved automatically on the device.

## Open and play

1. Open the repository folder in Unity `2022.3.62f1` or a compatible Unity 2022 LTS editor.
2. Open `Assets/Scenes/Main.unity`.
3. Press Play. The interface is designed for portrait orientation and touch input.

## Android build

1. Install Unity's Android Build Support module (SDK, NDK, and OpenJDK included).
2. Choose **File > Build Settings > Android > Switch Platform**.
3. Add `Assets/Scenes/Main.unity` to Scenes in Build.
4. Build or use **Build And Run** on a connected Android device.

Package identifier: `com.greenjokerxi.brewandbullets`.
