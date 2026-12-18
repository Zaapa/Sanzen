namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Un <c>parametri.json</c> valido per i test (T-002), coi valori scelti dai test e non quelli del
/// gioco: i test che parlano dei dati veri leggono <c>gioco/dati/parametri.json</c>.
/// </summary>
public static class TestParameters
{
    public const string FileName = "parametri.json";

    public static string Valid => With();

    /// <summary>La sezione <c>progression</c> dei test (T-014): raggio 10, 30 per nemico, soglie 100, 250, 450.</summary>
    public const string Progression = """
        "progression": { "shareRadius": 10.0, "experiencePerKill": 30, "levelThresholds": [100, 250, 450], "maxHealthPerLevel": 12, "damagePerLevel": 3 }
        """;

    public static string With(int dayLengthRealMinutes = 20, int resetGameMinutes = 600, int maxHealth = 100, string progression = Progression, int damage = 5, int morningHour = 7) => $$"""
        {
          "time": { "dayLengthRealMinutes": {{dayLengthRealMinutes}}, "morningHour": {{morningHour}} },
          "dungeon": { "resetGameMinutes": {{resetGameMinutes}}, "returnProtectionSeconds": 4.0, "floor": { "rooms": 8, "mainPathMin": 4, "mainPathMax": 6, "deviationsMin": 1, "deviationsMax": 3, "secretZones": 1, "fightStreak": 2, "enemyChance": 0.6, "lootChance": 0.3, "breakableChance": 0.5, "themeBlend": [20, 40, 60, 80] } },
          "player": { "maxHealth": {{maxHealth}}, "damage": {{damage}} },
          "combat": { "remoteReachTolerance": 0.75, "sheatheAfterSeconds": 6.0, "drawSeconds": 0.25, "drawGripShare": 0.4, "drawClearShare": 0.6, "hitStopSeconds": 0.04, "heavyHitStopSeconds": 0.06, "hitCameraDegrees": 1.0, "aimingPace": 0.5, "chargeSeconds": 1.0, "leastCharge": 0.25, "heldAttackSeconds": 0.7, "heldAttackWindowSeconds": 0.2, "spentSlowdown": 3.0, "lockOnRange": 7.0, "lockOnKeepRange": 10.0, "lockOnArcDegrees": 120.0 },
          {{progression}},
          "inventory": { "width": 4, "height": 3, "giveDistance": 2.5, "pickUpDistance": 1.5 },
          "interaction": { "reach": 2.0, "workReach": 4.0 },
          "relay": { "address": "203.0.113.9", "clientPort": 37450, "controlPort": 37451, "directAttemptSeconds": 2.0, "openTimeoutSeconds": 5.0, "pollSeconds": 1.0 },
          "face": { "blinkMinSeconds": 2.0, "blinkMaxSeconds": 4.0, "blinkSeconds": 0.2, "browSeconds": 0.1, "talkMouthSeconds": 0.1, "talkMouths": ["neutral", "ajar", "open"], "hurtSeconds": 0.5, "visibleDistance": 20.0, "maxSeconds": 30.0, "requestSeconds": 0.2, "actionLeastSeconds": 0.3, "highFallMeters": 2.0, "lowHealthShare": 0.25 },
          "enemies": { "walkShare": 0.5, "arriveDistance": 0.5, "alertSeconds": 1.0, "searchSeconds": 4.0, "windupSeconds": 0.5, "corpseSeconds": 2.0, "lootSpread": 1.0, "attackReach": 0.9, "corpseDays": 3, "fadeSeconds": 0.6, "awareness": { "alertFill": 0.5, "investigateFill": 0.9, "showDistance": 20.0 } },
          "noise": { "step": 4.0, "run": 10.0, "dash": 9.0, "landing": 8.0, "blow": 14.0, "impact": 9.0, "crouchShare": 0.25, "wallShare": 0.5 },
          "death": { "respawnSeconds": 5.0, "corpseDays": 2, "bedClearance": 0.4, "voidDepth": 25.0 },
          "knockout": { "seconds": 20.0, "rescueSeconds": 2.0, "rescueReach": 1.5, "rescueHealthShare": 0.25, "crawlShare": 0.3, "enemies": "ignore" },
          "toasts": { "maxLines": 4, "seconds": 4.0, "fadeSeconds": 0.5, "staggerSeconds": 0.2 },
          "status": { "temperedSeconds": 6.0, "temperedSlow": 0.4, "temperedSlowSeconds": 3.0, "chillSlowPerStack": 0.2, "chillMaxStacks": 3, "chillSeconds": 4.0, "bossFreezeSeconds": 1.0, "bossTemperedSeconds": 15.0, "bossTauntShare": 0.5 }
        }

        """;
}
