namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Un <c>parametri.json</c> valido per i test (T-002), coi valori scelti dai test e non quelli del
/// gioco: i test che parlano dei dati veri leggono <c>gioco/dati/parametri.json</c>.
/// </summary>
public static class TestParameters
{
    public const string FileName = "parametri.json";

    public static string Valid => With();

    /// <summary>La sezione <c>progression</c> dei test (T-014): raggio 10 (SNZ-348: soglie ed esperienza non ci sono più).</summary>
    public const string Progression = """
        "progression": { "shareRadius": 10.0 }
        """;

    public static string With(int dayLengthRealMinutes = 20, int resetGameMinutes = 600, int maxHealth = 100, string progression = Progression, int damage = 5, int morningHour = 7) => $$"""
        {
          "time": { "dayLengthRealMinutes": {{dayLengthRealMinutes}}, "morningHour": {{morningHour}} },
          "dungeon": { "resetGameMinutes": {{resetGameMinutes}}, "returnProtectionSeconds": 4.0, "floor": { "rooms": 8, "mainPathMin": 4, "mainPathMax": 6, "deviationsMin": 1, "deviationsMax": 3, "secretZones": 1, "fightStreak": 2, "enemyChance": 0.6, "lootChance": 0.3, "breakableChance": 0.5, "themeBlend": [20, 40, 60, 80] }, "rest": { "healthSharePerSecond": 0.1, "cooldownRate": 2.0, "confirmSeconds": 3.0 }, "altarWaitSeconds": 45.0 },
          "player": { "maxHealth": {{maxHealth}}, "damage": {{damage}} },
          "combat": { "remoteReachTolerance": 0.75, "sheatheAfterSeconds": 6.0, "drawSeconds": 0.25, "drawGripShare": 0.4, "drawClearShare": 0.6, "hitStopSeconds": 0.04, "heavyHitStopSeconds": 0.06, "hitCameraDegrees": 1.0, "aimingPace": 0.5, "chargeSeconds": 1.0, "leastCharge": 0.25, "heldAttackSeconds": 0.7, "heldAttackWindowSeconds": 0.2, "spentSlowdown": 3.0, "strikeTurnRange": 3.0, "strikeTurnArcDegrees": 140.0, "strikeTurnDegreesPerSecond": 720.0, "strikeTurnHoldSeconds": 0.7, "abilitySlots": 4, "drinkSeconds": 1.0, "drinkPace": 0.5, "potionHealSeconds": 4.0, "potionHealTickSeconds": 0.5 },
          {{progression}},
          "inventory": { "width": 4, "height": 3, "giveDistance": 2.5, "pickUpDistance": 1.5, "grades": { "weaponDamage": [0, 1, 2, 4], "armorDamageReduction": [0, 1, 2, 3], "potionPower": [1.0, 1.2, 1.4, 1.6], "potionDuration": [1.0, 1.25, 1.5, 2.0] } },
          "interaction": { "reach": 2.0, "workReach": 4.0 },
          "relay": { "address": "203.0.113.9", "clientPort": 37450, "controlPort": 37451, "directAttemptSeconds": 2.0, "openTimeoutSeconds": 5.0, "pollSeconds": 1.0, "gatherSeconds": 10.0 },
          "face": { "blinkMinSeconds": 2.0, "blinkMaxSeconds": 4.0, "blinkSeconds": 0.2, "browSeconds": 0.1, "talkMouthSeconds": 0.1, "talkMouths": ["neutral", "ajar", "open"], "hurtSeconds": 0.5, "visibleDistance": 20.0, "maxSeconds": 30.0, "requestSeconds": 0.2, "actionLeastSeconds": 0.3, "highFallMeters": 2.0, "lowHealthShare": 0.25 },
          "enemies": { "walkShare": 0.5, "arriveDistance": 0.5, "alertSeconds": 1.0, "searchSeconds": 4.0, "windupSeconds": 0.5, "corpseSeconds": 2.0, "lootSpread": 1.0, "attackReach": 0.9, "corpseDays": 3, "fadeSeconds": 0.6, "awareness": { "alertFill": 0.5, "investigateFill": 0.9, "showDistance": 20.0 } },
          "noise": { "step": 4.0, "run": 10.0, "dash": 9.0, "landing": 8.0, "blow": 14.0, "impact": 9.0, "crouchShare": 0.25, "wallShare": 0.5 },
          "death": { "respawnSeconds": 5.0, "corpseDays": 2, "bedClearance": 0.4, "voidDepth": 25.0 },
          "knockout": { "seconds": 20.0, "rescueSeconds": 2.0, "rescueReach": 1.5, "rescueHealthShare": 0.25, "crawlShare": 0.3, "enemies": "ignore" },
          "toasts": { "maxLines": 4, "seconds": 4.0, "fadeSeconds": 0.5, "staggerSeconds": 0.2 },
          "crafting": { "gradeExperience": [10, 15, 20, 30], "quickCraftExperience": 10, "gradeMinScores": [0, 50, 75, 92],
            "smeltSavings": [ { "minScore": 75, "share": 0.15 }, { "minScore": 95, "share": 0.30 } ],
            "handwork": { "stepSeconds": 1.0, "noticeSeconds": 1.5, "resultSeconds": 2.0, "goodScore": 60,
              "smelt": { "bellowsSeconds": 8.0, "heatPerPress": 0.12, "heatLossPerSecond": 0.18, "band": [0.55, 0.8], "pourSeconds": 3.0, "pourPerSecond": 0.40, "pourGood": [0.85, 1.0], "pourPerfect": [0.92, 1.0], "bandShare": 0.7, "weight": 1 },
              "hammer": { "ringSeconds": 1.0, "pauseSeconds": 0.5, "perfect": 0.08, "good": 0.18, "weight": 2 },
              "quench": { "coolSeconds": 4.0, "strawSeconds": 2.5, "perfectSeconds": 0.4, "goodSeconds": 0.5, "holdSeconds": 1.5, "timingShare": 0.7, "weight": 1 },
              "sequence": { "promptSeconds": 1.0, "pauseSeconds": 0.3, "perfectShare": 0.5, "weight": 1 },
              "grind": { "beatSeconds": 0.8, "perfect": 0.08, "good": 0.18, "pourSeconds": 1.0, "stages": 3, "weight": 1 },
              "brew": { "stageSeconds": 14.0, "heatPerPress": 0.10, "heatLossPerSecond": 0.12, "bands": { "low": [0.30, 0.50], "medium": [0.50, 0.70], "high": [0.70, 0.90] }, "stirTurnsPerSecond": [0.8, 1.4], "stirSmoothSeconds": 0.65, "heatShare": 0.5, "colors": ["#5a8a3a", "#a0702e", "#c8402e"], "weight": 2 },
              "distill": { "headSeconds": [2.0, 4.0], "heartSeconds": 5.0, "cutPerfect": 0.4, "cutGood": 1.0, "cutTimeout": 3.0, "fillPerSecond": 0.40, "fillGood": [0.85, 1.0], "fillPerfect": [0.92, 1.0], "cutShare": 0.35, "weight": 1 } },
            "grindSavings": [ {"minScore": 75, "share": 0.15}, {"minScore": 95, "share": 0.30} ],
            "extraBottleChance": [0.0, 0.0, 0.5, 1.0] },
          "status": { "temperedSeconds": 6.0, "temperedSlow": 0.4, "temperedSlowSeconds": 3.0, "chillSlowPerStack": 0.2, "chillMaxStacks": 3, "chillSeconds": 4.0, "bossFreezeSeconds": 1.0, "bossTemperedSeconds": 15.0, "bossTauntShare": 0.5 },
          "guild": { "boardNotices": 4, "boardBounties": 1, "boardContracts": 1, "activePerPlayer": 3, "coinsPerDifficultyLevel": 0.25, "deliverPriceShare": 1.5, "coinItem": "coin" },
          "classPoints": { "perFloor": 1, "killsPerPoint": 10, "boss": 5, "exitBonus": 2, "deathShare": 0.5 },
          "aggiornamenti": { "maxManifestBytes": 524288, "maxFiles": 100, "maxFileBytes": 1000000, "maxTotalBytes": 3000000000, "freeSpaceFactor": 3 }
        }

        """;
}
