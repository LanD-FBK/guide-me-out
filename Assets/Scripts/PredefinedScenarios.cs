/// <summary>
/// Contains predefined spawn scenarios for each map type.
/// </summary>
public static class PredefinedScenarios
{
    public static SpawnScenario[] GetScenariosForMap(SimulationRules.MapType map)
    {
        switch (map)
        {
            case SimulationRules.MapType.easy_1:
                return GetEasy1Scenarios();
            case SimulationRules.MapType.medium_1:
                return GetMedium1Scenarios();
            case SimulationRules.MapType.hard_1:
                return GetHard1Scenarios();
            case SimulationRules.MapType.easy_2:
                return GetEasy2Scenarios();
            case SimulationRules.MapType.easy_3:
                return GetEasy3Scenarios();
            case SimulationRules.MapType.medium_2:
                return GetMedium2Scenarios();
            case SimulationRules.MapType.medium_3:
                return GetMedium3Scenarios();
            case SimulationRules.MapType.hard_2:
                return GetHard2Scenarios();
            case SimulationRules.MapType.hard_3:
                return GetHard3Scenarios();
            default:
                return new SpawnScenario[20];
        }
    }

    private static SpawnScenario[] GetEasy1Scenarios()
    {
        // Darkkey spawn positions.
        // 88 waypoints (1-88). Static threats (no patrols).
        // Safe exits: 2, 4, 16
        // Exit bottlenecks: Exit 2 via {1,24,38}, Exit 4 via {3,5,42}, Exit 16 via {15,17,82}
        // All scenarios: 3 civilians, 15 threats.
        // Civilians are always drawn from 3 distinct map zones for spread.
        // Difficulties merged (no scattered sub-category).
        return new SpawnScenario[]
        {
            // ── Easy (1-10) ──

            // Scenario 1 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "20", "55", "50" },
                threatWaypoints = new[] { "5", "6", "7", "8", "9", "10", "67", "68", "69", "76", "77", "78" }
            },
            // Scenario 2 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "31", "45" },
                threatWaypoints = new[] { "5", "6", "7", "8", "9", "10", "67", "68", "69", "70", "71", "72" }
            },
            // Scenario 3 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "72", "45", "55" },
                threatWaypoints = new[] { "10", "11", "12", "13", "14", "76", "77", "78", "79", "80", "83", "84" }
            },
            // Scenario 4 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "52", "26", "61" },
                threatWaypoints = new[] { "10", "11", "12", "13", "14", "76", "77", "78", "79", "80", "83", "84" }
            },
            // Scenario 5 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "56", "74" },
                threatWaypoints = new[] { "1", "3", "40", "42", "5", "6", "7", "8", "9", "67", "68", "69" }
            },
            // Scenario 6 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "79", "60", "44" },
                threatWaypoints = new[] { "1", "3", "18", "19", "20", "21", "22", "23", "24", "37", "38", "39" }
            },
            // Scenario 7 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "66", "46" },
                threatWaypoints = new[] { "10", "11", "12", "13", "14", "76", "77", "78", "79", "80", "83", "84" }
            },
            // Scenario 8 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "64", "54" },
                threatWaypoints = new[] { "1", "3", "17", "18", "19", "20", "21", "22", "23", "24", "38", "39" }
            },
            // Scenario 9 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "28", "60" },
                threatWaypoints = new[] { "5", "6", "7", "8", "9", "10", "67", "68", "69", "70", "71", "72" }
            },
            // Scenario 10 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "26", "41", "73" },
                threatWaypoints = new[] { "11", "12", "13", "14", "15", "76", "77", "78", "79", "80", "81", "83" }
            },

            // ── Medium (11-20) ──

            // Scenario 11 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "59", "49", "52" },
                threatWaypoints = new[] { "31", "56", "48", "34", "46", "39", "40", "3", "1", "42", "87", "67" }
            },
            // Scenario 12 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "59", "79", "50" },
                threatWaypoints = new[] { "58", "53", "74", "86", "66", "70", "72", "75", "9", "10", "76", "15" }
            },
            // Scenario 13 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "26", "53" },
                threatWaypoints = new[] { "27", "82", "29", "30", "48", "47", "46", "36", "22", "23", "55", "31" }
            },
            // Scenario 14 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "41", "43", "70" },
                threatWaypoints = new[] { "45", "39", "40", "3", "42", "87", "88", "5", "6", "67", "68", "69" }
            },
            // Scenario 15 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "54", "77", "83" },
                threatWaypoints = new[] { "81", "80", "79", "84", "85", "56", "31", "82", "15", "14", "55", "49" }
            },
            // Scenario 16 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "52", "61", "86" },
                threatWaypoints = new[] { "74", "73", "66", "65", "58", "53", "57", "56", "82", "31", "55", "49" }
            },
            // Scenario 17 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "66", "76", "72" },
                threatWaypoints = new[] { "69", "68", "67", "87", "88", "5", "6", "7", "71", "75", "9", "10" }
            },
            // Scenario 18 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "35", "63" },
                threatWaypoints = new[] { "41", "40", "39", "38", "1", "3", "42", "87", "88", "5", "46", "45" }
            },
            // Scenario 19 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "33", "49" },
                threatWaypoints = new[] { "30", "29", "28", "27", "26", "17", "18", "19", "31", "82", "56", "54" }
            },
            // Scenario 20 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "86", "9" },
                threatWaypoints = new[] { "57", "83", "81", "80", "84", "79", "78", "77", "76", "15", "14", "13" }
            },

            // ── Hard (21-30) ──

            // Scenario 21 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "51", "52" },
                threatWaypoints = new[] { "47", "48", "49", "54", "55", "63", "64", "59", "61", "62", "46", "34" }
            },
            // Scenario 22 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "48", "49" },
                threatWaypoints = new[] { "52", "50", "55", "32", "33", "30", "29", "28", "27", "26", "25", "36" }
            },
            // Scenario 23 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "75", "60", "70" },
                threatWaypoints = new[] { "5", "57", "74", "86", "66", "65", "63", "64", "83", "50", "52", "43" }
            },
            // Scenario 24 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "63", "64", "70" },
                threatWaypoints = new[] { "50", "51", "52", "53", "54", "47", "42", "87", "88", "5", "6", "67" }
            },
            // Scenario 25 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "25", "26", "56" },
                threatWaypoints = new[] { "27", "28", "29", "81", "31", "32", "55", "48", "47", "46", "36", "82" }
            },
            // Scenario 26 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "75", "83" },
                threatWaypoints = new[] { "81", "80", "79", "78", "43", "76", "86", "56", "31", "82", "15", "52" }
            },
            // Scenario 27 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "51", "67" },
                threatWaypoints = new[] { "37", "64", "85", "66", "73", "74", "59", "58", "54", "5", "44", "42" }
            },
            // Scenario 28 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "66", "74", "72" },
                threatWaypoints = new[] { "69", "68", "67", "87", "88", "7", "31", "76", "86", "65", "62", "61" }
            },
            // Scenario 29 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "61", "48", "49" },
                threatWaypoints = new[] { "81", "54", "53", "50", "51", "30", "43", "28", "27", "26", "6", "82" }
            },
            // Scenario 30 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "60", "58", "59" },
                threatWaypoints = new[] { "57", "56", "54", "55", "52", "63", "82", "31", "66", "84", "81", "85" }
            },

            // ── Medium (31-36) ──

            // Scenario 31 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "50", "53" },
                threatWaypoints = new[] { "24", "37", "19", "82", "29", "14", "81", "76", "9", "70", "67", "42" }
            },
            // Scenario 32 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "34", "48" },
                threatWaypoints = new[] { "1", "38", "45", "3", "87", "68", "72", "65", "11", "79", "85", "15" }
            },
            // Scenario 33 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "10", "65" },
                threatWaypoints = new[] { "37", "24", "59", "39", "40", "42", "79", "80", "14", "70", "71", "72" }
            },
            // Scenario 34 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "30", "72", "59" },
                threatWaypoints = new[] { "1", "38", "39", "5", "87", "88", "17", "18", "82", "12", "13", "79" }
            },
            // Scenario 35 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "54", "58" },
                threatWaypoints = new[] { "24", "37", "1", "40", "3", "69", "8", "42", "10", "29", "81", "82" }
            },
            // Scenario 36 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "51", "52" },
                threatWaypoints = new[] { "23", "36", "38", "41", "43", "87", "6", "72", "75", "31", "83", "56" }
            },

            // ── Hard (37-42) ──

            // Scenario 37 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "51", "34", "54" },
                threatWaypoints = new[] { "1", "24", "5", "42", "17", "82", "46", "36", "70", "73", "10", "85" }
            },
            // Scenario 38 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "51", "84" },
                threatWaypoints = new[] { "1", "38", "5", "42", "15", "82", "47", "9", "72", "66", "74", "36" }
            },
            // Scenario 39 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "49", "52", "57" },
                threatWaypoints = new[] { "1", "38", "5", "42", "67", "15", "82", "29", "47", "46", "73", "70" }
            },
            // Scenario 40 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "26", "44", "60" },
                threatWaypoints = new[] { "1", "3", "17", "15", "22", "38", "42", "69", "8", "76", "80", "56" }
            },
            // Scenario 41 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "64", "61" },
                threatWaypoints = new[] { "1", "24", "39", "42", "88", "69", "72", "10", "79", "15", "82", "18" }
            },
            // Scenario 42 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "53", "56" },
                threatWaypoints = new[] { "1", "38", "36", "20", "29", "82", "15", "84", "76", "9", "71", "87" }
            },

            // ── Medium (43-47) ──

            // Scenario 43 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "22", "51", "68" },
                threatWaypoints = new[] { "3", "5", "42", "82", "13", "14", "31", "86", "59", "79", "80", "81" }
            },
            // Scenario 44 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "28", "57", "71" },
                threatWaypoints = new[] { "1", "38", "3", "42", "7", "8", "19", "23", "29", "36", "45", "56" }
            },
            // Scenario 45 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "23", "46", "63" },
                threatWaypoints = new[] { "1", "3", "5", "17", "24", "31", "34", "38", "42", "47", "48", "49" }
            },
            // Scenario 46 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "32", "52", "73" },
                threatWaypoints = new[] { "5", "15", "27", "28", "29", "30", "31", "42", "47", "48", "55", "56" }
            },
            // Scenario 47 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "20", "37", "65" },
                threatWaypoints = new[] { "1", "5", "15", "17", "24", "38", "39", "40", "42", "46", "47", "48" }
            },

            // ── Hard (48-50) ──

            // Scenario 48 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "27", "44", "60" },
                threatWaypoints = new[] { "3", "5", "42", "15", "17", "82", "1", "38", "31", "43", "45", "46" }
            },
            // Scenario 49 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "53", "74" },
                threatWaypoints = new[] { "1", "24", "38", "3", "5", "42", "15", "82", "29", "30", "31", "47" }
            },
            // Scenario 50 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "26", "61", "70" },
                threatWaypoints = new[] { "1", "38", "3", "5", "42", "15", "17", "82", "43", "39", "23", "55" }
            },
        };
    }

    private static SpawnScenario[] GetMedium1Scenarios()
    {
        // Lowcliffs spawn positions.
        // ~79 waypoints (1-79). Static threats (no patrols).
        // Safe zone: 64 (center of map)
        // Gates to 64: 63 (NW), 65 (SW), 66 (E), 79 (N)
        // All scenarios: 3 civilians, 12 threats.
        return new SpawnScenario[]
        {
            // ── Easy (1-10) ──

            // Scenario 1 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "69", "34" },
                threatWaypoints = new[] { "10", "11", "12", "13", "14", "15", "16", "75", "76", "66", "46", "38" }
            },
            // Scenario 2 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "69", "42", "56" },
                threatWaypoints = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "29", "46", "53", "57" }
            },
            // Scenario 3 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "69", "33" },
                threatWaypoints = new[] { "7", "8", "9", "10", "11", "12", "13", "14", "39", "40", "42", "74" }
            },
            // Scenario 4 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "67", "42", "34" },
                threatWaypoints = new[] { "22", "23", "24", "25", "26", "27", "28", "29", "56", "54", "61", "47" }
            },
            // Scenario 5 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "59", "72", "47" },
                threatWaypoints = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "29", "30", "35", "36" }
            },
            // Scenario 6 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "49", "33", "62" },
                threatWaypoints = new[] { "9", "10", "11", "12", "13", "14", "42", "74", "78", "70", "68", "69" }
            },
            // Scenario 7 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "62", "40", "70" },
                threatWaypoints = new[] { "1", "2", "5", "6", "9", "10", "14", "15", "20", "21", "25", "26" }
            },
            // Scenario 8 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "78", "40", "53" },
                threatWaypoints = new[] { "23", "24", "25", "26", "27", "28", "29", "30", "1", "2", "45", "55" }
            },
            // Scenario 9 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "70", "47" },
                threatWaypoints = new[] { "17", "19", "20", "21", "22", "23", "24", "25", "26", "45", "77", "69" }
            },
            // Scenario 10 - Easy
            new SpawnScenario {
                civilianWaypoints = new[] { "22", "10", "69" },
                threatWaypoints = new[] { "49", "50", "51", "52", "53", "56", "47", "30", "54", "57", "29", "27" }
            },

            // ── Medium (11-30) ──

            // Scenario 11 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "69", "51" },
                threatWaypoints = new[] { "14", "15", "16", "17", "19", "20", "59", "54", "46", "77", "66", "70" }
            },
            // Scenario 12 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "30", "42", "77" },
                threatWaypoints = new[] { "47", "53", "56", "59", "67", "44", "45", "8", "15", "35", "62", "69" }
            },
            // Scenario 13 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "69", "22" },
                threatWaypoints = new[] { "43", "44", "45", "31", "33", "38", "46", "47", "55", "39", "79", "32" }
            },
            // Scenario 14 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "12", "48", "22" },
                threatWaypoints = new[] { "41", "67", "68", "66", "69", "70", "78", "39", "40", "34", "8", "61" }
            },
            // Scenario 15 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "17", "42", "8" },
                threatWaypoints = new[] { "60", "62", "57", "59", "40", "72", "76", "75", "52", "53", "54", "56" }
            },
            // Scenario 16 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "12", "49", "33" },
                threatWaypoints = new[] { "75", "76", "72", "70", "78", "44", "68", "67", "65", "59", "11", "10" }
            },
            // Scenario 17 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "1", "11", "20" },
                threatWaypoints = new[] { "47", "48", "53", "17", "59", "43", "44", "67", "69", "42", "51", "56" }
            },
            // Scenario 18 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "15", "3", "30" },
                threatWaypoints = new[] { "53", "55", "56", "58", "59", "43", "47", "49", "50", "61", "67", "69" }
            },
            // Scenario 19 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "31", "40", "70" },
                threatWaypoints = new[] { "43", "44", "46", "55", "65", "53", "56", "59", "67", "47", "48", "63" }
            },
            // Scenario 20 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "1", "10", "15" },
                threatWaypoints = new[] { "46", "63", "30", "31", "55", "79", "53", "54", "47", "48", "43", "44" }
            },
            // Scenario 21 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "3", "23", "16" },
                threatWaypoints = new[] { "43", "44", "45", "46", "47", "48", "53", "55", "56", "58", "59", "35" }
            },
            // Scenario 22 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "4", "12", "19" },
                threatWaypoints = new[] { "45", "46", "47", "48", "53", "54", "56", "59", "30", "40", "67", "68" }
            },
            // Scenario 23 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "6", "11", "16" },
                threatWaypoints = new[] { "43", "44", "45", "46", "47", "53", "30", "58", "59", "39", "74", "67" }
            },
            // Scenario 24 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "5", "72", "40" },
                threatWaypoints = new[] { "63", "65", "79", "43", "44", "45", "54", "55", "46", "47", "57", "68" }
            },
            // Scenario 25 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "27", "8", "70" },
                threatWaypoints = new[] { "65", "57", "46", "47", "43", "44", "45", "55", "67", "68", "53", "40" }
            },
            // Scenario 26 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "13", "29", "59" },
                threatWaypoints = new[] { "60", "66", "69", "43", "44", "45", "46", "41", "54", "67", "68", "40" }
            },
            // Scenario 27 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "2", "18", "72" },
                threatWaypoints = new[] { "76", "65", "31", "43", "44", "45", "46", "47", "54", "55", "42", "60" }
            },
            // Scenario 28 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "37", "35", "74" },
                threatWaypoints = new[] { "63", "65", "79", "43", "44", "62", "46", "47", "54", "55", "57", "69" }
            },
            // Scenario 29 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "6", "16", "50" },
                threatWaypoints = new[] { "65", "66", "40", "47", "43", "44", "5", "54", "55", "67", "68", "41" }
            },
            // Scenario 30 - Medium
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "36", "74" },
                threatWaypoints = new[] { "63", "55", "79", "43", "50", "45", "46", "47", "58", "67", "68", "70" }
            },

            // ── Hard (31-50) ──

            // Scenario 31 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "3", "9", "58" },
                threatWaypoints = new[] { "44", "46", "55", "79", "66", "54", "53", "59", "67", "38", "40", "74" }
            },
            // Scenario 32 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "1", "10", "25" },
                threatWaypoints = new[] { "30", "43", "51", "32", "55", "63", "39", "68", "47", "44", "74", "79" }
            },
            // Scenario 33 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "7", "28", "77" },
                threatWaypoints = new[] { "39", "40", "41", "42", "66", "67", "68", "74", "61", "79", "59", "46" }
            },
            // Scenario 34 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "14", "4", "33" },
                threatWaypoints = new[] { "55", "63", "65", "46", "68", "69", "43", "44", "47", "53", "59", "40" }
            },
            // Scenario 35 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "21", "8", "61" },
                threatWaypoints = new[] { "55", "63", "66", "44", "41", "79", "40", "53", "54", "67", "75", "69" }
            },
            // Scenario 36 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "2", "8", "13" },
                threatWaypoints = new[] { "43", "44", "46", "47", "53", "70", "56", "58", "59", "61", "39", "10" }
            },
            // Scenario 37 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "1", "34", "14" },
                threatWaypoints = new[] { "43", "46", "47", "48", "74", "42", "56", "59", "41", "68", "66", "67" }
            },
            // Scenario 38 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "3", "17", "72" },
                threatWaypoints = new[] { "63", "65", "69", "79", "43", "44", "45", "46", "47", "54", "55", "68" }
            },
            // Scenario 39 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "1", "13", "36" },
                threatWaypoints = new[] { "63", "65", "12", "79", "43", "44", "45", "46", "54", "31", "67", "68" }
            },
            // Scenario 40 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "52", "75", "29" },
                threatWaypoints = new[] { "8", "65", "66", "27", "43", "44", "46", "47", "54", "60", "57", "68" }
            },
            // Scenario 41 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "4", "73", "36" },
                threatWaypoints = new[] { "63", "65", "66", "79", "43", "44", "41", "47", "54", "55", "67", "40" }
            },
            // Scenario 42 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "10", "22", "38" },
                threatWaypoints = new[] { "63", "48", "66", "79", "43", "44", "45", "46", "59", "55", "68", "41" }
            },
            // Scenario 43 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "2", "16", "30" },
                threatWaypoints = new[] { "63", "65", "13", "79", "43", "44", "45", "47", "54", "55", "57", "67" }
            },
            // Scenario 44 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "6", "31", "42" },
                threatWaypoints = new[] { "63", "65", "66", "79", "43", "44", "39", "47", "54", "55", "68", "41" }
            },
            // Scenario 45 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "8", "50", "5" },
                threatWaypoints = new[] { "63", "41", "66", "79", "51", "53", "45", "46", "54", "55", "57", "67" }
            },
            // Scenario 46 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "73", "39" },
                threatWaypoints = new[] { "63", "65", "12", "79", "40", "37", "45", "47", "54", "55", "67", "68" }
            },
            // Scenario 47 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "9", "28", "32" },
                threatWaypoints = new[] { "63", "65", "66", "79", "41", "44", "49", "47", "54", "55", "57", "68" }
            },
            // Scenario 48 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "50", "37" },
                threatWaypoints = new[] { "63", "65", "55", "43", "47", "56", "59", "9", "24", "40", "72", "78" }
            },
            // Scenario 49 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "8", "26", "36" },
                threatWaypoints = new[] { "63", "66", "79", "45", "46", "53", "56", "9", "22", "40", "61", "72" }
            },
            // Scenario 50 - Hard
            new SpawnScenario {
                civilianWaypoints = new[] { "4", "19", "33" },
                threatWaypoints = new[] { "45", "66", "79", "43", "47", "55", "50", "7", "22", "38", "70", "76" }
            },
        };
    }

    private static SpawnScenario[] GetHard1Scenarios()
    {
        // Downfall: 50 scenarios, 3 civilians, 12 threats. Static threats (no patrols).
        // Safe exits: 7 (SE) and 8 (E), both on east bank.
        // 3 river crossings (west→east):
        //   South:  ...→32→6→7             (feeders: 29, 33)
        //   Middle: ...→41→35→8  (upper)   (feeders: 33, 40)
        //           ...→39→36→9→8 (lower)  (feeders: 38, 40) — same physical gap
        //   North:  ...→37→10→9→8          (feeders: 38, 42)
        // To block middle: must block BOTH 39 and 41 (and their shared feeder 40).
        // S01-S10: Easy. S11-S30: Medium (1 crossing blocked, 2 open). S31-S50: Hard (2 crossings blocked, 1 open).
        return new SpawnScenario[]
        {
            // ── Easy (1-10) ──

            // Scenario 1
            new SpawnScenario {
                civilianWaypoints = new[] { "60", "44", "30" },
                threatWaypoints = new[] { "1", "2", "3", "14", "15", "16", "17", "18", "19", "20", "21", "67" }
            },
            // Scenario 2
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "74", "61" },
                threatWaypoints = new[] { "1", "2", "3", "4", "20", "21", "67", "76", "33", "69", "70", "78" }
            },
            // Scenario 3
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "30", "69" },
                threatWaypoints = new[] { "2", "3", "4", "11", "12", "13", "14", "15", "16", "42", "43", "44" }
            },
            // Scenario 4
            new SpawnScenario {
                civilianWaypoints = new[] { "30", "67", "74" },
                threatWaypoints = new[] { "14", "15", "16", "17", "18", "19", "20", "21", "44", "45", "46", "68" }
            },
            // Scenario 5
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "74", "48" },
                threatWaypoints = new[] { "1", "2", "3", "17", "18", "19", "20", "21", "22", "23", "24", "25" }
            },
            // Scenario 6
            new SpawnScenario {
                civilianWaypoints = new[] { "42", "67", "62" },
                threatWaypoints = new[] { "1", "2", "3", "4", "20", "21", "65", "76", "33", "69", "70", "27" }
            },
            // Scenario 7
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "30", "76" },
                threatWaypoints = new[] { "1", "2", "3", "11", "12", "13", "14", "15", "16", "22", "23", "24" }
            },
            // Scenario 8
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "30", "66" },
                threatWaypoints = new[] { "1", "2", "3", "4", "11", "12", "13", "14", "15", "16", "17", "20" }
            },
            // Scenario 9
            new SpawnScenario {
                civilianWaypoints = new[] { "37", "48", "30" },
                threatWaypoints = new[] { "17", "18", "19", "20", "21", "22", "23", "24", "25", "52", "53", "54" }
            },
            // Scenario 10
            new SpawnScenario {
                civilianWaypoints = new[] { "30", "59", "67" },
                threatWaypoints = new[] { "11", "12", "13", "14", "15", "16", "42", "43", "44", "45", "46", "48" }
            },

            // ── Medium (11-20) ──

            // Scenario 11
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "69", "66" },
                threatWaypoints = new[] { "5", "29", "32", "71", "72", "73", "27", "50", "51", "65", "67", "25" }
            },
            // Scenario 12
            new SpawnScenario {
                civilianWaypoints = new[] { "45", "58", "68" },
                threatWaypoints = new[] { "37", "42", "11", "43", "65", "78", "16", "17", "18", "19", "20", "21" }
            },
            // Scenario 13
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "74", "57" },
                threatWaypoints = new[] { "41", "59", "60", "64", "76", "67", "26", "29", "4", "5", "28", "1" }
            },
            // Scenario 14
            new SpawnScenario {
                civilianWaypoints = new[] { "59", "46", "67" },
                threatWaypoints = new[] { "5", "29", "32", "72", "73", "74", "75", "30", "31", "27", "26", "1" }
            },
            // Scenario 15
            new SpawnScenario {
                civilianWaypoints = new[] { "23", "54", "44" },
                threatWaypoints = new[] { "58", "59", "60", "69", "70", "47", "48", "62", "64", "66", "76", "77" }
            },
            // Scenario 16
            new SpawnScenario {
                civilianWaypoints = new[] { "12", "68", "48" },
                threatWaypoints = new[] { "5", "29", "30", "33", "31", "67", "76", "75", "74", "73", "72", "71" }
            },
            // Scenario 17
            new SpawnScenario {
                civilianWaypoints = new[] { "4", "72", "59" },
                threatWaypoints = new[] { "37", "38", "42", "60", "62", "64", "65", "47", "48", "43", "78", "66" }
            },
            // Scenario 18
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "44", "72" },
                threatWaypoints = new[] { "40", "41", "33", "38", "64", "65", "67", "76", "77", "60", "62", "30" }
            },
            // Scenario 19
            new SpawnScenario {
                civilianWaypoints = new[] { "11", "46", "58" },
                threatWaypoints = new[] { "33", "14", "15", "30", "65", "67", "76", "75", "29", "5", "69", "60" }
            },
            // Scenario 20
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "67", "50" },
                threatWaypoints = new[] { "5", "29", "33", "41", "14", "15", "30", "31", "73", "72", "71", "55" }
            },

            // ── Hard (21-30) ──

            // Scenario 21
            new SpawnScenario {
                civilianWaypoints = new[] { "17", "50", "57" },
                threatWaypoints = new[] { "32", "33", "14", "15", "41", "5", "29", "30", "67", "76", "75", "64" }
            },
            // Scenario 22
            new SpawnScenario {
                civilianWaypoints = new[] { "1", "58", "55" },
                threatWaypoints = new[] { "32", "37", "38", "39", "42", "5", "29", "65", "67", "76", "75", "74" }
            },
            // Scenario 23
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "59", "60" },
                threatWaypoints = new[] { "37", "38", "39", "40", "41", "42", "65", "64", "67", "76", "11", "12" }
            },
            // Scenario 24
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "47", "74" },
                threatWaypoints = new[] { "32", "33", "63", "41", "43", "5", "29", "30", "14", "15", "76", "75" }
            },
            // Scenario 25
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "74", "58" },
                threatWaypoints = new[] { "32", "33", "14", "15", "41", "5", "29", "67", "76", "64", "65", "69" }
            },
            // Scenario 26
            new SpawnScenario {
                civilianWaypoints = new[] { "1", "69", "19" },
                threatWaypoints = new[] { "32", "37", "38", "39", "42", "5", "29", "65", "64", "67", "76", "75" }
            },
            // Scenario 27
            new SpawnScenario {
                civilianWaypoints = new[] { "60", "74", "50" },
                threatWaypoints = new[] { "37", "38", "39", "40", "41", "42", "65", "64", "67", "76", "75", "69" }
            },
            // Scenario 28
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "71", "57" },
                threatWaypoints = new[] { "32", "33", "14", "41", "15", "5", "29", "30", "65", "67", "76", "75" }
            },
            // Scenario 29
            new SpawnScenario {
                civilianWaypoints = new[] { "23", "69", "57" },
                threatWaypoints = new[] { "32", "37", "38", "39", "42", "5", "29", "65", "64", "67", "76", "75" }
            },
            // Scenario 30
            new SpawnScenario {
                civilianWaypoints = new[] { "52", "16", "70" },
                threatWaypoints = new[] { "32", "33", "66", "40", "41", "5", "29", "30", "67", "76", "75", "64" }
            },

            // ── Medium-new (31-40): 1 crossing blocked, 2 open ──

            // Scenario 31 - Medium: Block south (32)
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "68", "25" },
                threatWaypoints = new[] { "32", "29", "22", "2", "11", "14", "15", "62", "64", "65", "75", "76" }
            },
            // Scenario 32 - Medium: Block middle (39+41)
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "73", "28" },
                threatWaypoints = new[] { "41", "39", "40", "33", "38", "1", "2", "15", "19", "20", "65", "75" }
            },
            // Scenario 33 - Medium: Block north (37)
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "21", "62" },
                threatWaypoints = new[] { "37", "42", "38", "14", "15", "16", "17", "70", "71", "72", "73", "74" }
            },
            // Scenario 34 - Medium: Block south (32), different civs
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "61", "27" },
                threatWaypoints = new[] { "32", "29", "78", "1", "2", "3", "19", "20", "64", "65", "67", "75" }
            },
            // Scenario 35 - Medium: Block middle (39+41), different civs
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "74", "71" },
                threatWaypoints = new[] { "41", "39", "40", "33", "38", "5", "11", "12", "16", "17", "67", "77" }
            },
            // Scenario 36 - Medium: Block north (37), different civs
            new SpawnScenario {
                civilianWaypoints = new[] { "71", "22", "66" },
                threatWaypoints = new[] { "37", "42", "38", "2", "14", "15", "16", "17", "63", "65", "75", "68" }
            },
            // Scenario 37 - Medium: Block south (32), civs far west
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "73", "51" },
                threatWaypoints = new[] { "32", "29", "34", "11", "12", "13", "60", "61", "62", "68", "69", "75" }
            },
            // Scenario 38 - Medium: Block middle (39+41), civs south
            new SpawnScenario {
                civilianWaypoints = new[] { "71", "26", "48" },
                threatWaypoints = new[] { "41", "39", "40", "33", "38", "4", "5", "20", "21", "55", "56", "63" }
            },
            // Scenario 39 - Medium: Block north (37), civs inner
            new SpawnScenario {
                civilianWaypoints = new[] { "22", "68", "30" },
                threatWaypoints = new[] { "37", "42", "38", "2", "3", "16", "17", "64", "66", "73", "75", "77" }
            },
            // Scenario 40 - Medium: Block south (32), civs scattered
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "49", "72" },
                threatWaypoints = new[] { "30", "26", "40", "1", "2", "14", "15", "60", "63", "68", "76", "77" }
            },

            // ── Hard-new (41-50): 2 crossings blocked, 1 open ──

            // Scenario 41 - Hard: Block south(32) + middle(39+41), open north(37)
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "67", "25" },
                threatWaypoints = new[] { "32", "29", "33", "41", "39", "40", "14", "15", "17", "64", "70", "76" }
            },
            // Scenario 42 - Hard: Block south(32) + north(37), open middle(39+41)
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "74", "61" },
                threatWaypoints = new[] { "32", "29", "59", "37", "42", "38", "1", "2", "16", "64", "66", "75" }
            },
            // Scenario 43 - Hard: Block middle(39+41) + north(37), open south(32)
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "56", "22" },
                threatWaypoints = new[] { "28", "39", "40", "32", "42", "38", "3", "11", "16", "65", "72", "76" }
            },
            // Scenario 44 - Hard: Block south(32) + middle(39+41), civs far west
            new SpawnScenario {
                civilianWaypoints = new[] { "60", "15", "73" },
                threatWaypoints = new[] { "32", "29", "33", "41", "39", "40", "5", "14", "64", "65", "68", "76" }
            },
            // Scenario 45 - Hard: Block south(32) + north(37), civs scattered
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "72", "26" },
                threatWaypoints = new[] { "32", "29", "36", "37", "42", "38", "2", "15", "17", "61", "65", "75" }
            },
            // Scenario 46 - Hard: Block middle(39+41) + north(37), civs south
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "57", "71" },
                threatWaypoints = new[] { "41", "39", "40", "37", "42", "38", "4", "13", "16", "63", "68", "70" }
            },
            // Scenario 47 - Hard: Block south(32) + middle(39+41), civs inner north
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "74", "19" },
                threatWaypoints = new[] { "32", "29", "33", "41", "39", "40", "1", "14", "64", "66", "72", "75" }
            },
            // Scenario 48 - Hard: Block south(32) + north(37), civs west, open middle
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "73", "26" },
                threatWaypoints = new[] { "32", "29", "41", "37", "42", "1", "11", "14", "15", "17", "64", "75" }
            },
            // Scenario 49 - Hard: Block middle(39+41) + north(37), civs far northwest, open south
            new SpawnScenario {
                civilianWaypoints = new[] { "14", "51", "53" },
                threatWaypoints = new[] { "41", "39", "40", "37", "42", "38", "1", "2", "16", "64", "65", "68" }
            },
            // Scenario 50 - Hard: Block south(32) + middle(39+41), civs scattered south+west
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "25", "61" },
                threatWaypoints = new[] { "32", "29", "33", "41", "39", "40", "2", "14", "19", "64", "70", "77" }
            },
        };
    }

    private static SpawnScenario[] GetEasy2Scenarios()
    {
        return new SpawnScenario[]
        {
            // Scenario 1 - Difficulty: EASY  (score: 0.20)
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "45", "14" },
                threatWaypoints   = new[] { "2", "46", "58", "61", "43", "8", "29", "26", "60", "25", "47", "33" }
            },
            // Scenario 2 - Difficulty: EASY  (score: 0.27)
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "43", "26" },
                threatWaypoints   = new[] { "3", "39", "42", "12", "2", "25", "21", "31", "13", "28", "30", "19" }
            },
            // Scenario 3 - Difficulty: EASY  (score: 0.18)
            new SpawnScenario {
                civilianWaypoints = new[] { "49", "50", "42" },
                threatWaypoints   = new[] { "28", "36", "5", "26", "45", "55", "29", "58", "59", "21", "11", "32" }
            },
            // Scenario 4 - Difficulty: EASY  (score: 0.27)
            new SpawnScenario {
                civilianWaypoints = new[] { "49", "43", "56" },
                threatWaypoints   = new[] { "59", "53", "14", "45", "8", "42", "2", "35", "6", "41", "36", "39" }
            },
            // Scenario 5 - Difficulty: EASY  (score: 0.31)
            new SpawnScenario {
                civilianWaypoints = new[] { "37", "46", "28" },
                threatWaypoints   = new[] { "24", "12", "49", "29", "15", "6", "62", "50", "27", "2", "40", "20" }
            },
            // Scenario 6 - Difficulty: EASY  (score: 0.29)
            new SpawnScenario {
                civilianWaypoints = new[] { "4", "57", "31" },
                threatWaypoints   = new[] { "55", "53", "12", "38", "23", "37", "14", "33", "21", "52", "49", "32" }
            },
            // Scenario 7 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "6", "38" },
                threatWaypoints   = new[] { "49", "24", "4", "9", "16", "12", "40", "8", "13", "59", "54", "58" }
            },
            // Scenario 8 - Difficulty: EASY  (score: 0.22)
            new SpawnScenario {
                civilianWaypoints = new[] { "62", "55", "41" },
                threatWaypoints   = new[] { "34", "49", "38", "7", "54", "14", "26", "15", "31", "47", "51", "8" }
            },
            // Scenario 9 - Difficulty: EASY  (score: 0.25)
            new SpawnScenario {
                civilianWaypoints = new[] { "56", "39", "13" },
                threatWaypoints   = new[] { "21", "30", "53", "58", "55", "19", "43", "63", "20", "5", "2", "32" }
            },
            // Scenario 10 - Difficulty: EASY  (score: 0.22)
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "48", "14" },
                threatWaypoints   = new[] { "34", "31", "60", "24", "4", "41", "58", "52", "50", "6", "47", "29" }
            },
            // Scenario 11 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "41", "43", "29" },
                threatWaypoints   = new[] { "5", "11", "55", "47", "63", "6", "51", "16", "25", "30", "18", "15" }
            },
            // Scenario 12 - Difficulty: EASY  (score: 0.29)
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "28", "42" },
                threatWaypoints   = new[] { "38", "24", "20", "27", "30", "26", "12", "60", "11", "61", "55", "29" }
            },
            // Scenario 13 - Difficulty: EASY  (score: 0.27)
            new SpawnScenario {
                civilianWaypoints = new[] { "13", "43", "26" },
                threatWaypoints   = new[] { "46", "29", "25", "54", "33", "19", "61", "60", "4", "37", "31", "21" }
            },
            // Scenario 14 - Difficulty: EASY  (score: 0.26)
            new SpawnScenario {
                civilianWaypoints = new[] { "6", "46", "43" },
                threatWaypoints   = new[] { "22", "16", "29", "19", "24", "26", "27", "25", "18", "41", "30", "58" }
            },
            // Scenario 15 - Difficulty: EASY  (score: 0.25)
            new SpawnScenario {
                civilianWaypoints = new[] { "62", "50", "35" },
                threatWaypoints   = new[] { "6", "14", "30", "22", "53", "38", "52", "33", "40", "57", "46", "61" }
            },
            // Scenario 16 - Difficulty: MEDIUM  (score: 0.55)
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "30", "42" },
                threatWaypoints   = new[] { "14", "31", "45", "35", "25", "8", "61", "50", "38", "23", "24", "34" }
            },
            // Scenario 17 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "49", "26", "41" },
                threatWaypoints   = new[] { "35", "59", "31", "40", "22", "51", "33", "52", "63", "18", "48", "8" }
            },
            // Scenario 18 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "7", "45" },
                threatWaypoints   = new[] { "58", "25", "33", "27", "43", "62", "20", "3", "2", "11", "9", "5" }
            },
            // Scenario 19 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "31", "36", "57" },
                threatWaypoints   = new[] { "18", "42", "28", "27", "30", "63", "33", "51", "12", "58", "9", "21" }
            },
            // Scenario 20 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "37", "42" },
                threatWaypoints   = new[] { "54", "6", "53", "44", "51", "5", "18", "60", "24", "33", "28", "59" }
            },
            // Scenario 21 - Difficulty: MEDIUM  (score: 0.48)
            new SpawnScenario {
                civilianWaypoints = new[] { "63", "39", "50" },
                threatWaypoints   = new[] { "33", "21", "40", "24", "62", "5", "32", "18", "14", "3", "52", "8" }
            },
            // Scenario 22 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "31", "47", "6" },
                threatWaypoints   = new[] { "42", "25", "51", "61", "9", "40", "58", "55", "22", "19", "26", "29" }
            },
            // Scenario 23 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "7", "37" },
                threatWaypoints   = new[] { "39", "3", "23", "31", "40", "54", "27", "49", "46", "57", "56", "41" }
            },
            // Scenario 24 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "27", "30" },
                threatWaypoints   = new[] { "9", "40", "35", "36", "62", "25", "18", "56", "59", "52", "46", "50" }
            },
            // Scenario 25 - Difficulty: MEDIUM  (score: 0.45)
            new SpawnScenario {
                civilianWaypoints = new[] { "14", "63", "5" },
                threatWaypoints   = new[] { "3", "18", "53", "15", "20", "46", "57", "13", "7", "22", "9", "60" }
            },
            // Scenario 26 - Difficulty: MEDIUM  (score: 0.45)
            new SpawnScenario {
                civilianWaypoints = new[] { "63", "29", "6" },
                threatWaypoints   = new[] { "32", "45", "26", "34", "24", "27", "31", "48", "55", "19", "9", "37" }
            },
            // Scenario 27 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "63", "45", "39" },
                threatWaypoints   = new[] { "25", "38", "62", "27", "9", "19", "35", "28", "49", "56", "2", "42" }
            },
            // Scenario 28 - Difficulty: MEDIUM  (score: 0.43)
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "44", "7" },
                threatWaypoints   = new[] { "47", "61", "12", "6", "59", "46", "22", "5", "33", "27", "9", "38" }
            },
            // Scenario 29 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "5", "42", "39" },
                threatWaypoints   = new[] { "23", "13", "61", "9", "38", "24", "44", "30", "53", "26", "56", "50" }
            },
            // Scenario 30 - Difficulty: MEDIUM  (score: 0.49)
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "28", "45" },
                threatWaypoints   = new[] { "20", "15", "38", "8", "19", "18", "33", "23", "27", "21", "49", "51" }
            },
            // Scenario 31 - Difficulty: MEDIUM  (score: 0.48)
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "35", "56" },
                threatWaypoints   = new[] { "16", "30", "52", "60", "42", "43", "39", "36", "4", "33", "55", "9" }
            },
            // Scenario 32 - Difficulty: MEDIUM  (score: 0.53)
            new SpawnScenario {
                civilianWaypoints = new[] { "28", "34", "43" },
                threatWaypoints   = new[] { "6", "32", "33", "9", "13", "3", "52", "42", "4", "38", "46", "62" }
            },
            // Scenario 33 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "59", "42" },
                threatWaypoints   = new[] { "15", "45", "21", "40", "33", "41", "7", "24", "60", "58", "9", "34" }
            },
            // Scenario 34 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "6", "30", "46" },
                threatWaypoints   = new[] { "33", "5", "32", "7", "63", "9", "58", "40", "62", "56", "23", "52" }
            },
            // Scenario 35 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "29", "58", "44" },
                threatWaypoints   = new[] { "35", "48", "55", "60", "8", "15", "52", "45", "3", "12", "7", "6" }
            },
            // Scenario 36 - Difficulty: MEDIUM  (score: 0.36)
            new SpawnScenario {
                civilianWaypoints = new[] { "7", "26", "36" },
                threatWaypoints   = new[] { "14", "16", "13", "19", "23", "53", "62", "43", "2", "48", "61", "25" }
            },
            // Scenario 37 - Difficulty: MEDIUM  (score: 0.47)
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "47", "55" },
                threatWaypoints   = new[] { "40", "12", "14", "9", "25", "61", "35", "53", "62", "24", "3", "19" }
            },
            // Scenario 38 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "27", "56", "54" },
                threatWaypoints   = new[] { "15", "16", "2", "35", "45", "49", "37", "28", "7", "50", "52", "38" }
            },
            // Scenario 39 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "5", "37", "43" },
                threatWaypoints   = new[] { "14", "33", "15", "54", "60", "52", "16", "3", "47", "49", "40", "13" }
            },
            // Scenario 40 - Difficulty: MEDIUM  (score: 0.36)
            new SpawnScenario {
                civilianWaypoints = new[] { "62", "41", "48" },
                threatWaypoints   = new[] { "45", "22", "43", "2", "63", "11", "20", "18", "21", "53", "9", "49" }
            },
            // Scenario 41 - Difficulty: HARD  (score: 0.87)
            new SpawnScenario {
                civilianWaypoints = new[] { "6", "35", "29" },
                threatWaypoints   = new[] { "61", "2", "54", "32", "49", "9", "5", "53", "23", "62", "47", "11" }
            },
            // Scenario 42 - Difficulty: HARD  (score: 0.66)
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "45", "28" },
                threatWaypoints   = new[] { "16", "56", "2", "48", "51", "63", "60", "31", "34", "62", "25", "23" }
            },
            // Scenario 43 - Difficulty: HARD  (score: 0.75)
            new SpawnScenario {
                civilianWaypoints = new[] { "13", "56", "54" },
                threatWaypoints   = new[] { "20", "15", "53", "58", "50", "59", "19", "60", "36", "52", "2", "11" }
            },
            // Scenario 44 - Difficulty: HARD  (score: 0.70)
            new SpawnScenario {
                civilianWaypoints = new[] { "5", "63", "38" },
                threatWaypoints   = new[] { "54", "49", "28", "61", "2", "27", "6", "62", "12", "26", "7", "23" }
            },
            // Scenario 45 - Difficulty: HARD  (score: 0.68)
            new SpawnScenario {
                civilianWaypoints = new[] { "26", "36", "4" },
                threatWaypoints   = new[] { "31", "33", "50", "2", "24", "7", "3", "46", "11", "20", "8", "38" }
            },
            // Scenario 46 - Difficulty: HARD  (score: 0.81)
            new SpawnScenario {
                civilianWaypoints = new[] { "27", "39", "31" },
                threatWaypoints   = new[] { "8", "61", "3", "2", "55", "23", "60", "62", "24", "32", "30", "58" }
            },
            // Scenario 47 - Difficulty: HARD  (score: 0.65)
            new SpawnScenario {
                civilianWaypoints = new[] { "28", "35", "63" },
                threatWaypoints   = new[] { "31", "33", "23", "62", "5", "2", "8", "26", "16", "19", "18", "38" }
            },
            // Scenario 48 - Difficulty: HARD  (score: 0.77)
            new SpawnScenario {
                civilianWaypoints = new[] { "45", "4", "47" },
                threatWaypoints   = new[] { "42", "58", "23", "36", "54", "32", "63", "53", "2", "12", "34", "8" }
            },
            // Scenario 49 - Difficulty: HARD  (score: 0.65)
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "42", "4" },
                threatWaypoints   = new[] { "6", "9", "34", "49", "33", "25", "30", "3", "24", "56", "61", "23" }
            },
            // Scenario 50 - Difficulty: HARD  (score: 0.68)
            new SpawnScenario {
                civilianWaypoints = new[] { "31", "41", "5" },
                threatWaypoints   = new[] { "55", "38", "19", "9", "57", "53", "42", "62", "2", "43", "33", "56" }
            },
        };
    }

    private static SpawnScenario[] GetEasy3Scenarios()
    {
        return new SpawnScenario[]
        {
            // Scenario 1 - Difficulty: EASY  (score: 0.34)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "50", "42" },
                threatWaypoints   = new[] { "16", "81", "79", "32", "8", "29", "89", "66", "80", "21", "56", "59" }
            },
            // Scenario 2 - Difficulty: EASY  (score: 0.29)
            new SpawnScenario {
                civilianWaypoints = new[] { "81", "84", "14" },
                threatWaypoints   = new[] { "9", "24", "55", "43", "58", "74", "20", "75", "64", "47", "72", "42" }
            },
            // Scenario 3 - Difficulty: EASY  (score: 0.29)
            new SpawnScenario {
                civilianWaypoints = new[] { "84", "49", "87" },
                threatWaypoints   = new[] { "15", "81", "48", "22", "14", "85", "77", "68", "40", "79", "31", "2" }
            },
            // Scenario 4 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "14", "75" },
                threatWaypoints   = new[] { "38", "48", "82", "27", "88", "83", "31", "72", "2", "26", "43", "65" }
            },
            // Scenario 5 - Difficulty: EASY  (score: 0.18)
            new SpawnScenario {
                civilianWaypoints = new[] { "56", "36", "21" },
                threatWaypoints   = new[] { "68", "4", "88", "5", "54", "65", "32", "12", "35", "61", "29", "47" }
            },
            // Scenario 6 - Difficulty: EASY  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "36", "55", "13" },
                threatWaypoints   = new[] { "25", "42", "85", "40", "73", "45", "61", "67", "41", "78", "17", "52" }
            },
            // Scenario 7 - Difficulty: EASY  (score: 0.22)
            new SpawnScenario {
                civilianWaypoints = new[] { "51", "74", "43" },
                threatWaypoints   = new[] { "22", "36", "54", "55", "78", "69", "21", "10", "67", "46", "14", "44" }
            },
            // Scenario 8 - Difficulty: EASY  (score: 0.26)
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "84", "39" },
                threatWaypoints   = new[] { "14", "72", "5", "49", "58", "61", "63", "51", "80", "11", "54", "89" }
            },
            // Scenario 9 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "81", "66", "62" },
                threatWaypoints   = new[] { "12", "73", "85", "8", "69", "75", "65", "22", "54", "10", "36", "27" }
            },
            // Scenario 10 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "46", "53" },
                threatWaypoints   = new[] { "24", "66", "72", "45", "41", "73", "48", "58", "9", "70", "20", "61" }
            },
            // Scenario 11 - Difficulty: EASY  (score: 0.23)
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "35", "56" },
                threatWaypoints   = new[] { "79", "11", "21", "76", "58", "22", "50", "65", "59", "20", "86", "73" }
            },
            // Scenario 12 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "22", "68", "40" },
                threatWaypoints   = new[] { "10", "43", "45", "81", "48", "55", "53", "84", "28", "33", "8", "36" }
            },
            // Scenario 13 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "40", "80", "23" },
                threatWaypoints   = new[] { "62", "76", "15", "24", "55", "43", "47", "74", "12", "17", "21", "87" }
            },
            // Scenario 14 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "74", "40", "86" },
                threatWaypoints   = new[] { "88", "33", "78", "58", "24", "23", "26", "56", "81", "3", "77", "36" }
            },
            // Scenario 15 - Difficulty: EASY  (score: 0.25)
            new SpawnScenario {
                civilianWaypoints = new[] { "79", "49", "66" },
                threatWaypoints   = new[] { "39", "82", "25", "3", "59", "62", "28", "36", "4", "12", "77", "33" }
            },
            // Scenario 16 - Difficulty: MEDIUM  (score: 0.50)
            new SpawnScenario {
                civilianWaypoints = new[] { "12", "22", "68" },
                threatWaypoints   = new[] { "64", "61", "11", "52", "63", "49", "73", "50", "67", "80", "30", "16" }
            },
            // Scenario 17 - Difficulty: MEDIUM  (score: 0.49)
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "80", "55" },
                threatWaypoints   = new[] { "87", "61", "28", "41", "66", "44", "79", "26", "14", "21", "3", "42" }
            },
            // Scenario 18 - Difficulty: MEDIUM  (score: 0.36)
            new SpawnScenario {
                civilianWaypoints = new[] { "82", "42", "13" },
                threatWaypoints   = new[] { "69", "12", "43", "28", "55", "30", "26", "57", "24", "78", "56", "7" }
            },
            // Scenario 19 - Difficulty: MEDIUM  (score: 0.41)
            new SpawnScenario {
                civilianWaypoints = new[] { "42", "62", "33" },
                threatWaypoints   = new[] { "7", "34", "69", "28", "36", "27", "3", "68", "47", "58", "35", "66" }
            },
            // Scenario 20 - Difficulty: MEDIUM  (score: 0.36)
            new SpawnScenario {
                civilianWaypoints = new[] { "49", "23", "82" },
                threatWaypoints   = new[] { "74", "26", "25", "60", "70", "36", "28", "40", "10", "78", "20", "57" }
            },
            // Scenario 21 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "13", "11" },
                threatWaypoints   = new[] { "84", "25", "50", "10", "37", "71", "64", "8", "81", "46", "55", "44" }
            },
            // Scenario 22 - Difficulty: MEDIUM  (score: 0.39)
            new SpawnScenario {
                civilianWaypoints = new[] { "76", "24", "87" },
                threatWaypoints   = new[] { "11", "26", "64", "57", "89", "75", "70", "38", "85", "86", "28", "55" }
            },
            // Scenario 23 - Difficulty: MEDIUM  (score: 0.39)
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "21", "63" },
                threatWaypoints   = new[] { "11", "43", "28", "84", "55", "68", "19", "79", "71", "51", "35", "26" }
            },
            // Scenario 24 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "23", "38" },
                threatWaypoints   = new[] { "26", "43", "56", "55", "7", "87", "30", "58", "47", "3", "20", "14" }
            },
            // Scenario 25 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "81", "42", "23" },
                threatWaypoints   = new[] { "28", "8", "16", "72", "62", "26", "57", "48", "10", "85", "59", "21" }
            },
            // Scenario 26 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "36", "83" },
                threatWaypoints   = new[] { "72", "19", "24", "58", "30", "47", "38", "76", "14", "89", "68", "82" }
            },
            // Scenario 27 - Difficulty: MEDIUM  (score: 0.39)
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "13", "12" },
                threatWaypoints   = new[] { "4", "17", "65", "2", "81", "37", "89", "88", "76", "8", "29", "19" }
            },
            // Scenario 28 - Difficulty: MEDIUM  (score: 0.45)
            new SpawnScenario {
                civilianWaypoints = new[] { "13", "41", "79" },
                threatWaypoints   = new[] { "65", "12", "35", "87", "44", "9", "67", "72", "17", "75", "5", "3" }
            },
            // Scenario 29 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "36", "84", "34" },
                threatWaypoints   = new[] { "80", "24", "30", "72", "79", "61", "10", "50", "28", "86", "33", "20" }
            },
            // Scenario 30 - Difficulty: MEDIUM  (score: 0.39)
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "31", "83" },
                threatWaypoints   = new[] { "70", "56", "29", "66", "3", "58", "2", "85", "34", "4", "32", "54" }
            },
            // Scenario 31 - Difficulty: MEDIUM  (score: 0.50)
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "15", "84" },
                threatWaypoints   = new[] { "70", "72", "71", "12", "61", "67", "17", "28", "74", "62", "53", "24" }
            },
            // Scenario 32 - Difficulty: MEDIUM  (score: 0.46)
            new SpawnScenario {
                civilianWaypoints = new[] { "65", "11", "77" },
                threatWaypoints   = new[] { "14", "60", "78", "49", "64", "8", "41", "9", "82", "17", "51", "46" }
            },
            // Scenario 33 - Difficulty: MEDIUM  (score: 0.51)
            new SpawnScenario {
                civilianWaypoints = new[] { "63", "50", "81" },
                threatWaypoints   = new[] { "17", "51", "52", "42", "13", "58", "83", "39", "31", "28", "30", "59" }
            },
            // Scenario 34 - Difficulty: MEDIUM  (score: 0.45)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "14", "77" },
                threatWaypoints   = new[] { "88", "81", "44", "27", "59", "65", "15", "12", "73", "48", "85", "37" }
            },
            // Scenario 35 - Difficulty: MEDIUM  (score: 0.45)
            new SpawnScenario {
                civilianWaypoints = new[] { "11", "75", "22" },
                threatWaypoints   = new[] { "72", "19", "50", "45", "46", "20", "51", "12", "9", "57", "71", "14" }
            },
            // Scenario 36 - Difficulty: MEDIUM  (score: 0.41)
            new SpawnScenario {
                civilianWaypoints = new[] { "88", "69", "86" },
                threatWaypoints   = new[] { "35", "15", "47", "7", "37", "8", "42", "44", "48", "53", "39", "41" }
            },
            // Scenario 37 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "51", "65", "21" },
                threatWaypoints   = new[] { "56", "67", "13", "12", "14", "31", "61", "36", "16", "48", "58", "27" }
            },
            // Scenario 38 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "23", "88", "85" },
                threatWaypoints   = new[] { "37", "33", "38", "75", "56", "25", "64", "39", "79", "34", "55", "20" }
            },
            // Scenario 39 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "45", "21", "56" },
                threatWaypoints   = new[] { "58", "67", "41", "65", "17", "87", "30", "3", "19", "48", "34", "77" }
            },
            // Scenario 40 - Difficulty: MEDIUM  (score: 0.36)
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "36", "53" },
                threatWaypoints   = new[] { "37", "75", "73", "9", "55", "21", "12", "15", "89", "71", "51", "61" }
            },
            // Scenario 41 - Difficulty: HARD  (score: 0.67)
            new SpawnScenario {
                civilianWaypoints = new[] { "87", "66", "62" },
                threatWaypoints   = new[] { "17", "9", "72", "70", "22", "57", "58", "61", "56", "14", "40", "32" }
            },
            // Scenario 42 - Difficulty: HARD  (score: 0.67)
            new SpawnScenario {
                civilianWaypoints = new[] { "89", "63", "75" },
                threatWaypoints   = new[] { "7", "9", "3", "56", "5", "85", "24", "17", "37", "72", "58", "49" }
            },
            // Scenario 43 - Difficulty: HARD  (score: 0.72)
            new SpawnScenario {
                civilianWaypoints = new[] { "81", "21", "56" },
                threatWaypoints   = new[] { "26", "57", "58", "76", "47", "28", "24", "89", "31", "37", "20", "82" }
            },
            // Scenario 44 - Difficulty: HARD  (score: 0.65)
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "15", "23" },
                threatWaypoints   = new[] { "9", "17", "31", "35", "58", "14", "3", "19", "66", "28", "68", "27" }
            },
            // Scenario 45 - Difficulty: HARD  (score: 0.65)
            new SpawnScenario {
                civilianWaypoints = new[] { "14", "83", "63" },
                threatWaypoints   = new[] { "43", "61", "58", "88", "27", "66", "50", "12", "75", "15", "25", "46" }
            },
            // Scenario 46 - Difficulty: HARD  (score: 0.90)
            new SpawnScenario {
                civilianWaypoints = new[] { "13", "14", "10" },
                threatWaypoints   = new[] { "67", "62", "9", "79", "88", "86", "83", "16", "46", "24", "58", "41" }
            },
            // Scenario 47 - Difficulty: HARD  (score: 0.65)
            new SpawnScenario {
                civilianWaypoints = new[] { "82", "15", "87" },
                threatWaypoints   = new[] { "81", "58", "23", "84", "9", "75", "55", "80", "20", "54", "88", "17" }
            },
            // Scenario 48 - Difficulty: HARD  (score: 0.71)
            new SpawnScenario {
                civilianWaypoints = new[] { "87", "66", "63" },
                threatWaypoints   = new[] { "7", "21", "17", "33", "3", "46", "32", "58", "83", "28", "8", "13" }
            },
            // Scenario 49 - Difficulty: HARD  (score: 0.74)
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "87", "15" },
                threatWaypoints   = new[] { "61", "58", "67", "23", "33", "88", "55", "16", "65", "13", "78", "10" }
            },
            // Scenario 50 - Difficulty: HARD  (score: 0.76)
            new SpawnScenario {
                civilianWaypoints = new[] { "13", "14", "62" },
                threatWaypoints   = new[] { "36", "12", "89", "59", "81", "61", "23", "55", "30", "64", "72", "17" }
            },
        };
    }

    private static SpawnScenario[] GetHard2Scenarios()
    {
        return new SpawnScenario[]
        {
            // Scenario 1 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "60", "61" },
                threatWaypoints   = new[] { "64", "39", "18", "10", "53", "20", "71", "21", "27", "11", "28", "41" }
            },
            // Scenario 2 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "27", "61", "47" },
                threatWaypoints   = new[] { "35", "64", "62", "31", "26", "72", "57", "50", "24", "4", "18", "25" }
            },
            // Scenario 3 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "45", "21" },
                threatWaypoints   = new[] { "54", "52", "38", "10", "42", "18", "37", "28", "57", "50", "63", "40" }
            },
            // Scenario 4 - Difficulty: EASY  (score: 0.25)
            new SpawnScenario {
                civilianWaypoints = new[] { "62", "24", "60" },
                threatWaypoints   = new[] { "73", "57", "36", "44", "18", "51", "19", "30", "54", "22", "53", "26" }
            },
            // Scenario 5 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "23", "67", "60" },
                threatWaypoints   = new[] { "41", "50", "28", "73", "13", "32", "18", "22", "20", "37", "44", "30" }
            },
            // Scenario 6 - Difficulty: EASY  (score: 0.27)
            new SpawnScenario {
                civilianWaypoints = new[] { "59", "63", "21" },
                threatWaypoints   = new[] { "20", "32", "71", "66", "52", "11", "23", "67", "57", "46", "14", "55" }
            },
            // Scenario 7 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "21", "63", "67" },
                threatWaypoints   = new[] { "70", "25", "62", "53", "30", "26", "8", "59", "60", "57", "29", "11" }
            },
            // Scenario 8 - Difficulty: EASY  (score: 0.31)
            new SpawnScenario {
                civilianWaypoints = new[] { "71", "65", "18" },
                threatWaypoints   = new[] { "67", "35", "20", "54", "37", "7", "62", "48", "63", "26", "53", "11" }
            },
            // Scenario 9 - Difficulty: EASY  (score: 0.34)
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "62", "70" },
                threatWaypoints   = new[] { "65", "44", "59", "21", "31", "56", "39", "71", "51", "8", "57", "48" }
            },
            // Scenario 10 - Difficulty: EASY  (score: 0.31)
            new SpawnScenario {
                civilianWaypoints = new[] { "63", "20", "54" },
                threatWaypoints   = new[] { "69", "68", "40", "12", "36", "50", "67", "34", "47", "8", "62", "59" }
            },
            // Scenario 11 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "60", "20", "22" },
                threatWaypoints   = new[] { "27", "21", "45", "39", "6", "72", "63", "38", "50", "43", "25", "10" }
            },
            // Scenario 12 - Difficulty: EASY  (score: 0.31)
            new SpawnScenario {
                civilianWaypoints = new[] { "62", "59", "24" },
                threatWaypoints   = new[] { "19", "42", "9", "50", "54", "56", "3", "28", "8", "23", "73", "38" }
            },
            // Scenario 13 - Difficulty: EASY  (score: 0.29)
            new SpawnScenario {
                civilianWaypoints = new[] { "61", "68", "48" },
                threatWaypoints   = new[] { "12", "34", "31", "49", "35", "4", "9", "32", "16", "22", "52", "40" }
            },
            // Scenario 14 - Difficulty: EASY  (score: 0.31)
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "61", "19" },
                threatWaypoints   = new[] { "4", "60", "45", "11", "6", "70", "46", "56", "23", "68", "38", "16" }
            },
            // Scenario 15 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "52", "22", "59" },
                threatWaypoints   = new[] { "26", "69", "3", "72", "40", "55", "18", "7", "21", "47", "12", "54" }
            },
            // Scenario 16 - Difficulty: MEDIUM  (score: 0.57)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "73", "49" },
                threatWaypoints   = new[] { "33", "54", "62", "56", "4", "6", "58", "34", "30", "70", "43", "5" }
            },
            // Scenario 17 - Difficulty: MEDIUM  (score: 0.60)
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "45", "32" },
                threatWaypoints   = new[] { "62", "70", "15", "58", "55", "51", "63", "72", "12", "4", "21", "49" }
            },
            // Scenario 18 - Difficulty: MEDIUM  (score: 0.46)
            new SpawnScenario {
                civilianWaypoints = new[] { "41", "48", "70" },
                threatWaypoints   = new[] { "56", "44", "9", "62", "34", "46", "23", "69", "66", "51", "26", "3" }
            },
            // Scenario 19 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "54", "60" },
                threatWaypoints   = new[] { "38", "73", "18", "42", "10", "56", "12", "19", "46", "72", "69", "6" }
            },
            // Scenario 20 - Difficulty: MEDIUM  (score: 0.63)
            new SpawnScenario {
                civilianWaypoints = new[] { "53", "56", "33" },
                threatWaypoints   = new[] { "35", "9", "18", "17", "15", "48", "19", "39", "4", "65", "3", "31" }
            },
            // Scenario 21 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "58", "56" },
                threatWaypoints   = new[] { "45", "24", "19", "46", "21", "53", "51", "31", "30", "65", "17", "10" }
            },
            // Scenario 22 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "25", "71", "73" },
                threatWaypoints   = new[] { "27", "13", "65", "15", "16", "46", "10", "19", "54", "39", "41", "66" }
            },
            // Scenario 23 - Difficulty: MEDIUM  (score: 0.43)
            new SpawnScenario {
                civilianWaypoints = new[] { "53", "56", "45" },
                threatWaypoints   = new[] { "20", "8", "6", "44", "31", "59", "26", "12", "50", "22", "70", "51" }
            },
            // Scenario 24 - Difficulty: MEDIUM  (score: 0.48)
            new SpawnScenario {
                civilianWaypoints = new[] { "41", "23", "53" },
                threatWaypoints   = new[] { "43", "25", "32", "69", "71", "27", "5", "18", "70", "65", "4", "46" }
            },
            // Scenario 25 - Difficulty: MEDIUM  (score: 0.63)
            new SpawnScenario {
                civilianWaypoints = new[] { "45", "59", "63" },
                threatWaypoints   = new[] { "18", "49", "3", "72", "23", "41", "4", "57", "34", "15", "69", "64" }
            },
            // Scenario 26 - Difficulty: MEDIUM  (score: 0.57)
            new SpawnScenario {
                civilianWaypoints = new[] { "36", "39", "49" },
                threatWaypoints   = new[] { "47", "16", "73", "7", "29", "63", "51", "45", "24", "35", "8", "72" }
            },
            // Scenario 27 - Difficulty: MEDIUM  (score: 0.63)
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "53", "33" },
                threatWaypoints   = new[] { "49", "17", "32", "73", "68", "18", "20", "13", "70", "54", "36", "6" }
            },
            // Scenario 28 - Difficulty: MEDIUM  (score: 0.42)
            new SpawnScenario {
                civilianWaypoints = new[] { "66", "67", "72" },
                threatWaypoints   = new[] { "24", "9", "30", "7", "28", "57", "40", "13", "23", "33", "48", "73" }
            },
            // Scenario 29 - Difficulty: MEDIUM  (score: 0.54)
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "65", "68" },
                threatWaypoints   = new[] { "59", "26", "25", "35", "9", "6", "49", "11", "53", "8", "67", "38" }
            },
            // Scenario 30 - Difficulty: MEDIUM  (score: 0.59)
            new SpawnScenario {
                civilianWaypoints = new[] { "68", "65", "52" },
                threatWaypoints   = new[] { "60", "55", "45", "9", "12", "13", "31", "69", "51", "53", "44", "4" }
            },
            // Scenario 31 - Difficulty: MEDIUM  (score: 0.47)
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "48", "57" },
                threatWaypoints   = new[] { "64", "9", "18", "27", "10", "56", "14", "41", "11", "30", "71", "37" }
            },
            // Scenario 32 - Difficulty: MEDIUM  (score: 0.57)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "43", "69" },
                threatWaypoints   = new[] { "47", "60", "4", "11", "17", "46", "55", "57", "45", "22", "21", "33" }
            },
            // Scenario 33 - Difficulty: MEDIUM  (score: 0.63)
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "56", "31" },
                threatWaypoints   = new[] { "44", "33", "63", "53", "4", "50", "6", "61", "17", "37", "24", "32" }
            },
            // Scenario 34 - Difficulty: MEDIUM  (score: 0.47)
            new SpawnScenario {
                civilianWaypoints = new[] { "49", "69", "22" },
                threatWaypoints   = new[] { "7", "23", "42", "68", "37", "63", "71", "35", "27", "9", "13", "46" }
            },
            // Scenario 35 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "71", "32" },
                threatWaypoints   = new[] { "50", "42", "67", "70", "10", "9", "15", "48", "36", "30", "65", "23" }
            },
            // Scenario 36 - Difficulty: MEDIUM  (score: 0.52)
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "72", "31" },
                threatWaypoints   = new[] { "5", "11", "14", "53", "17", "42", "41", "25", "46", "61", "10", "71" }
            },
            // Scenario 37 - Difficulty: MEDIUM  (score: 0.42)
            new SpawnScenario {
                civilianWaypoints = new[] { "20", "29", "67" },
                threatWaypoints   = new[] { "58", "53", "13", "4", "26", "39", "45", "19", "70", "56", "11", "57" }
            },
            // Scenario 38 - Difficulty: MEDIUM  (score: 0.53)
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "50", "31" },
                threatWaypoints   = new[] { "39", "53", "61", "29", "9", "13", "63", "3", "24", "47", "25", "48" }
            },
            // Scenario 39 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "61", "42" },
                threatWaypoints   = new[] { "4", "34", "49", "39", "10", "47", "59", "20", "17", "5", "29", "32" }
            },
            // Scenario 40 - Difficulty: MEDIUM  (score: 0.47)
            new SpawnScenario {
                civilianWaypoints = new[] { "72", "56", "70" },
                threatWaypoints   = new[] { "11", "5", "62", "57", "35", "6", "52", "61", "40", "68", "36", "38" }
            },
            // Scenario 41 - Difficulty: HARD  (score: 0.69)
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "48", "58" },
                threatWaypoints   = new[] { "44", "50", "30", "18", "63", "66", "61", "10", "49", "29", "37", "7" }
            },
            // Scenario 42 - Difficulty: HARD  (score: 0.75)
            new SpawnScenario {
                civilianWaypoints = new[] { "71", "67", "68" },
                threatWaypoints   = new[] { "53", "23", "36", "47", "7", "64", "9", "65", "15", "33", "58", "60" }
            },
            // Scenario 43 - Difficulty: HARD  (score: 0.68)
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "63", "36" },
                threatWaypoints   = new[] { "61", "19", "9", "35", "56", "17", "55", "4", "43", "39", "37", "57" }
            },
            // Scenario 44 - Difficulty: HARD  (score: 0.70)
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "34", "21" },
                threatWaypoints   = new[] { "5", "69", "51", "56", "46", "9", "71", "57", "10", "13", "65", "73" }
            },
            // Scenario 45 - Difficulty: HARD  (score: 0.69)
            new SpawnScenario {
                civilianWaypoints = new[] { "32", "70", "43" },
                threatWaypoints   = new[] { "67", "57", "19", "69", "72", "68", "71", "58", "29", "4", "23", "13" }
            },
            // Scenario 46 - Difficulty: HARD  (score: 0.66)
            new SpawnScenario {
                civilianWaypoints = new[] { "52", "60", "19" },
                threatWaypoints   = new[] { "62", "26", "73", "10", "66", "57", "5", "61", "34", "24", "14", "55" }
            },
            // Scenario 47 - Difficulty: HARD  (score: 0.68)
            new SpawnScenario {
                civilianWaypoints = new[] { "72", "54", "40" },
                threatWaypoints   = new[] { "10", "4", "69", "28", "22", "24", "66", "5", "50", "61", "36", "11" }
            },
            // Scenario 48 - Difficulty: HARD  (score: 1.00)
            new SpawnScenario {
                civilianWaypoints = new[] { "36", "20", "48" },
                threatWaypoints   = new[] { "19", "59", "61", "21", "38", "68", "9", "46", "7", "24", "10", "72" }
            },
            // Scenario 49 - Difficulty: HARD  (score: 0.68)
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "48", "64" },
                threatWaypoints   = new[] { "29", "42", "53", "39", "25", "16", "61", "8", "28", "7", "18", "22" }
            },
            // Scenario 50 - Difficulty: HARD  (score: 0.80)
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "48", "51" },
                threatWaypoints   = new[] { "60", "17", "66", "64", "45", "35", "11", "58", "56", "37", "42", "20" }
            },
        };
    }

    private static SpawnScenario[] GetHard3Scenarios()
    {
        return new SpawnScenario[]
        {
            // Scenario 1 - Difficulty: EASY  (score: 0.23)
            new SpawnScenario {
                civilianWaypoints = new[] { "60", "79", "17" },
                threatWaypoints   = new[] { "56", "41", "36", "34", "19", "61", "14", "81", "53", "13", "25", "76" }
            },
            // Scenario 2 - Difficulty: EASY  (score: 0.28)
            new SpawnScenario {
                civilianWaypoints = new[] { "25", "15", "16" },
                threatWaypoints   = new[] { "62", "2", "30", "49", "80", "45", "46", "4", "18", "21", "35", "40" }
            },
            // Scenario 3 - Difficulty: EASY  (score: 0.25)
            new SpawnScenario {
                civilianWaypoints = new[] { "70", "79", "78" },
                threatWaypoints   = new[] { "80", "47", "46", "32", "82", "30", "18", "76", "61", "60", "54", "83" }
            },
            // Scenario 4 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "25", "14", "69" },
                threatWaypoints   = new[] { "33", "8", "52", "15", "82", "74", "81", "64", "21", "57", "37", "23" }
            },
            // Scenario 5 - Difficulty: EASY  (score: 0.28)
            new SpawnScenario {
                civilianWaypoints = new[] { "64", "23", "59" },
                threatWaypoints   = new[] { "84", "47", "43", "42", "40", "32", "31", "14", "56", "5", "44", "26" }
            },
            // Scenario 6 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "15", "46", "16" },
                threatWaypoints   = new[] { "7", "39", "76", "71", "44", "62", "67", "33", "26", "66", "25", "56" }
            },
            // Scenario 7 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "35", "64" },
                threatWaypoints   = new[] { "47", "31", "37", "69", "12", "4", "44", "71", "75", "13", "56", "5" }
            },
            // Scenario 8 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "45", "67", "78" },
                threatWaypoints   = new[] { "55", "77", "25", "38", "70", "69", "81", "52", "21", "34", "58", "74" }
            },
            // Scenario 9 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "51", "78", "58" },
                threatWaypoints   = new[] { "67", "46", "15", "10", "17", "83", "28", "45", "52", "23", "40", "74" }
            },
            // Scenario 10 - Difficulty: EASY  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "65", "54", "26" },
                threatWaypoints   = new[] { "48", "68", "41", "40", "66", "84", "17", "63", "78", "37", "24", "61" }
            },
            // Scenario 11 - Difficulty: EASY  (score: 0.28)
            new SpawnScenario {
                civilianWaypoints = new[] { "61", "16", "78" },
                threatWaypoints   = new[] { "6", "67", "59", "18", "29", "15", "40", "53", "75", "41", "83", "49" }
            },
            // Scenario 12 - Difficulty: EASY  (score: 0.30)
            new SpawnScenario {
                civilianWaypoints = new[] { "26", "23", "65" },
                threatWaypoints   = new[] { "63", "73", "29", "7", "5", "77", "81", "20", "80", "33", "66", "84" }
            },
            // Scenario 13 - Difficulty: EASY  (score: 0.30)
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "18", "78" },
                threatWaypoints   = new[] { "20", "14", "54", "48", "27", "42", "51", "28", "63", "47", "11", "60" }
            },
            // Scenario 14 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "69", "27", "15" },
                threatWaypoints   = new[] { "6", "18", "28", "70", "24", "41", "42", "29", "59", "80", "50", "40" }
            },
            // Scenario 15 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "14", "59", "62" },
                threatWaypoints   = new[] { "22", "28", "27", "44", "13", "24", "50", "23", "8", "81", "60", "71" }
            },
            // Scenario 16 - Difficulty: MEDIUM  (score: 0.45)
            new SpawnScenario {
                civilianWaypoints = new[] { "18", "20", "32" },
                threatWaypoints   = new[] { "68", "33", "9", "7", "43", "67", "6", "10", "49", "69", "11", "26" }
            },
            // Scenario 17 - Difficulty: MEDIUM  (score: 0.43)
            new SpawnScenario {
                civilianWaypoints = new[] { "28", "22", "26" },
                threatWaypoints   = new[] { "35", "84", "7", "31", "24", "69", "20", "74", "65", "53", "27", "64" }
            },
            // Scenario 18 - Difficulty: MEDIUM  (score: 0.58)
            new SpawnScenario {
                civilianWaypoints = new[] { "32", "27", "52" },
                threatWaypoints   = new[] { "61", "62", "17", "34", "11", "82", "76", "78", "10", "12", "67", "29" }
            },
            // Scenario 19 - Difficulty: MEDIUM  (score: 0.54)
            new SpawnScenario {
                civilianWaypoints = new[] { "60", "41", "30" },
                threatWaypoints   = new[] { "66", "31", "28", "49", "8", "22", "11", "62", "37", "57", "68", "82" }
            },
            // Scenario 20 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "64", "14", "53" },
                threatWaypoints   = new[] { "75", "31", "47", "7", "78", "26", "35", "68", "83", "46", "39", "79" }
            },
            // Scenario 21 - Difficulty: MEDIUM  (score: 0.48)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "30", "43" },
                threatWaypoints   = new[] { "2", "65", "70", "16", "25", "66", "3", "74", "60", "27", "57", "42" }
            },
            // Scenario 22 - Difficulty: MEDIUM  (score: 0.39)
            new SpawnScenario {
                civilianWaypoints = new[] { "25", "39", "16" },
                threatWaypoints   = new[] { "51", "46", "82", "28", "55", "47", "7", "48", "32", "41", "50", "21" }
            },
            // Scenario 23 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "40", "66", "12" },
                threatWaypoints   = new[] { "22", "32", "36", "55", "54", "7", "3", "56", "44", "70", "41", "74" }
            },
            // Scenario 24 - Difficulty: MEDIUM  (score: 0.53)
            new SpawnScenario {
                civilianWaypoints = new[] { "60", "62", "50" },
                threatWaypoints   = new[] { "41", "59", "42", "76", "16", "65", "36", "71", "29", "6", "47", "11" }
            },
            // Scenario 25 - Difficulty: MEDIUM  (score: 0.54)
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "34", "70" },
                threatWaypoints   = new[] { "24", "60", "11", "77", "69", "50", "72", "51", "65", "37", "25", "32" }
            },
            // Scenario 26 - Difficulty: MEDIUM  (score: 0.64)
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "35", "44" },
                threatWaypoints   = new[] { "14", "32", "49", "26", "65", "68", "34", "56", "77", "76", "83", "63" }
            },
            // Scenario 27 - Difficulty: MEDIUM  (score: 0.52)
            new SpawnScenario {
                civilianWaypoints = new[] { "41", "40", "56" },
                threatWaypoints   = new[] { "75", "59", "55", "50", "30", "18", "32", "6", "73", "31", "39", "53" }
            },
            // Scenario 28 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "14", "71" },
                threatWaypoints   = new[] { "24", "20", "38", "58", "70", "76", "8", "81", "39", "57", "43", "30" }
            },
            // Scenario 29 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "37", "14" },
                threatWaypoints   = new[] { "61", "2", "79", "74", "72", "75", "3", "67", "19", "38", "16", "45" }
            },
            // Scenario 30 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "37", "18" },
                threatWaypoints   = new[] { "50", "6", "40", "65", "69", "44", "15", "8", "34", "70", "22", "81" }
            },
            // Scenario 31 - Difficulty: MEDIUM  (score: 0.62)
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "33", "71" },
                threatWaypoints   = new[] { "49", "10", "56", "37", "21", "38", "64", "53", "65", "17", "22", "27" }
            },
            // Scenario 32 - Difficulty: MEDIUM  (score: 0.42)
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "13", "42" },
                threatWaypoints   = new[] { "57", "21", "49", "16", "70", "6", "48", "68", "28", "73", "2", "35" }
            },
            // Scenario 33 - Difficulty: MEDIUM  (score: 0.37)
            new SpawnScenario {
                civilianWaypoints = new[] { "64", "43", "22" },
                threatWaypoints   = new[] { "16", "36", "19", "71", "25", "47", "70", "82", "72", "46", "68", "78" }
            },
            // Scenario 34 - Difficulty: MEDIUM  (score: 0.53)
            new SpawnScenario {
                civilianWaypoints = new[] { "61", "50", "70" },
                threatWaypoints   = new[] { "6", "27", "49", "43", "3", "66", "72", "30", "45", "13", "39", "36" }
            },
            // Scenario 35 - Difficulty: MEDIUM  (score: 0.49)
            new SpawnScenario {
                civilianWaypoints = new[] { "21", "64", "35" },
                threatWaypoints   = new[] { "3", "24", "67", "10", "81", "42", "82", "48", "55", "17", "65", "49" }
            },
            // Scenario 36 - Difficulty: MEDIUM  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "12", "22", "71" },
                threatWaypoints   = new[] { "29", "72", "63", "50", "41", "15", "73", "45", "14", "40", "47", "70" }
            },
            // Scenario 37 - Difficulty: MEDIUM  (score: 0.54)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "40", "56" },
                threatWaypoints   = new[] { "8", "9", "53", "71", "73", "79", "33", "10", "46", "3", "69", "51" }
            },
            // Scenario 38 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "62", "16" },
                threatWaypoints   = new[] { "29", "46", "71", "41", "68", "21", "9", "73", "45", "5", "33", "60" }
            },
            // Scenario 39 - Difficulty: MEDIUM  (score: 0.48)
            new SpawnScenario {
                civilianWaypoints = new[] { "53", "18", "34" },
                threatWaypoints   = new[] { "24", "77", "5", "76", "30", "28", "73", "36", "3", "70", "9", "44" }
            },
            // Scenario 40 - Difficulty: MEDIUM  (score: 0.53)
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "15", "33" },
                threatWaypoints   = new[] { "79", "13", "59", "53", "10", "52", "45", "5", "16", "77", "54", "28" }
            },
            // Scenario 41 - Difficulty: MEDIUM  (score: 0.41)
            new SpawnScenario {
                civilianWaypoints = new[] { "59", "36", "61" },
                threatWaypoints   = new[] { "49", "7", "23", "84", "3", "60", "6", "12", "17", "74", "73", "31" }
            },
            // Scenario 42 - Difficulty: HARD  (score: 0.67)
            new SpawnScenario {
                civilianWaypoints = new[] { "69", "39", "48" },
                threatWaypoints   = new[] { "8", "29", "56", "72", "35", "61", "41", "45", "3", "17", "4", "55" }
            },
            // Scenario 43 - Difficulty: HARD  (score: 0.70)
            new SpawnScenario {
                civilianWaypoints = new[] { "18", "54", "32" },
                threatWaypoints   = new[] { "24", "25", "16", "74", "9", "83", "47", "57", "8", "52", "20", "43" }
            },
            // Scenario 44 - Difficulty: HARD  (score: 0.65)
            new SpawnScenario {
                civilianWaypoints = new[] { "20", "23", "29" },
                threatWaypoints   = new[] { "9", "82", "35", "51", "10", "59", "80", "60", "71", "8", "67", "15" }
            },
            // Scenario 45 - Difficulty: HARD  (score: 0.69)
            new SpawnScenario {
                civilianWaypoints = new[] { "54", "35", "28" },
                threatWaypoints   = new[] { "49", "64", "62", "45", "31", "17", "42", "56", "12", "78", "69", "26" }
            },
            // Scenario 46 - Difficulty: HARD  (score: 0.67)
            new SpawnScenario {
                civilianWaypoints = new[] { "26", "14", "69" },
                threatWaypoints   = new[] { "73", "34", "76", "8", "61", "17", "68", "12", "84", "7", "16", "19" }
            },
            // Scenario 47 - Difficulty: HARD  (score: 0.66)
            new SpawnScenario {
                civilianWaypoints = new[] { "21", "29", "33" },
                threatWaypoints   = new[] { "32", "19", "76", "8", "58", "9", "46", "65", "26", "11", "22", "13" }
            },
            // Scenario 48 - Difficulty: HARD  (score: 0.90)
            new SpawnScenario {
                civilianWaypoints = new[] { "38", "78", "25" },
                threatWaypoints   = new[] { "79", "14", "13", "4", "72", "15", "32", "84", "68", "58", "11", "81" }
            },
            // Scenario 49 - Difficulty: HARD  (score: 0.93)
            new SpawnScenario {
                civilianWaypoints = new[] { "12", "68", "39" },
                threatWaypoints   = new[] { "26", "14", "65", "11", "58", "83", "44", "57", "40", "3", "82", "77" }
            },
            // Scenario 50 - Difficulty: HARD  (score: 0.67)
            new SpawnScenario {
                civilianWaypoints = new[] { "29", "23", "22" },
                threatWaypoints   = new[] { "66", "52", "39", "78", "11", "77", "4", "40", "8", "84", "25", "70" }
            },
        };
    }

    private static SpawnScenario[] GetMedium2Scenarios()
    {
        return new SpawnScenario[]
        {
            // Scenario 1 - Difficulty: EASY  (score: 0.28)
            new SpawnScenario {
                civilianWaypoints = new[] { "66", "27", "36" },
                threatWaypoints   = new[] { "71", "4", "11", "48", "41", "43", "77", "34", "17", "44", "15", "63" }
            },
            // Scenario 2 - Difficulty: EASY  (score: 0.27)
            new SpawnScenario {
                civilianWaypoints = new[] { "8", "60", "49" },
                threatWaypoints   = new[] { "82", "69", "79", "45", "83", "46", "52", "11", "38", "87", "9", "71" }
            },
            // Scenario 3 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "80", "31", "58" },
                threatWaypoints   = new[] { "44", "25", "62", "47", "46", "17", "86", "28", "85", "65", "71", "49" }
            },
            // Scenario 4 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "73", "86" },
                threatWaypoints   = new[] { "15", "67", "75", "28", "14", "87", "50", "20", "19", "17", "81", "6" }
            },
            // Scenario 5 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "9", "16", "47" },
                threatWaypoints   = new[] { "43", "35", "38", "80", "13", "20", "67", "77", "15", "55", "46", "83" }
            },
            // Scenario 6 - Difficulty: EASY  (score: 0.26)
            new SpawnScenario {
                civilianWaypoints = new[] { "32", "55", "72" },
                threatWaypoints   = new[] { "80", "61", "37", "38", "46", "49", "45", "58", "48", "9", "81", "33" }
            },
            // Scenario 7 - Difficulty: EASY  (score: 0.22)
            new SpawnScenario {
                civilianWaypoints = new[] { "64", "67", "83" },
                threatWaypoints   = new[] { "22", "36", "44", "62", "60", "59", "58", "57", "52", "41", "48", "31" }
            },
            // Scenario 8 - Difficulty: EASY  (score: 0.30)
            new SpawnScenario {
                civilianWaypoints = new[] { "82", "42", "47" },
                threatWaypoints   = new[] { "49", "18", "71", "75", "80", "19", "62", "55", "83", "78", "16", "34" }
            },
            // Scenario 9 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "84", "78", "57" },
                threatWaypoints   = new[] { "54", "48", "56", "82", "46", "21", "66", "15", "85", "58", "42", "31" }
            },
            // Scenario 10 - Difficulty: EASY  (score: 0.30)
            new SpawnScenario {
                civilianWaypoints = new[] { "77", "9", "17" },
                threatWaypoints   = new[] { "26", "87", "22", "81", "21", "64", "33", "75", "68", "48", "16", "79" }
            },
            // Scenario 11 - Difficulty: EASY  (score: 0.30)
            new SpawnScenario {
                civilianWaypoints = new[] { "37", "85", "15" },
                threatWaypoints   = new[] { "10", "25", "18", "12", "63", "38", "35", "13", "7", "78", "8", "79" }
            },
            // Scenario 12 - Difficulty: EASY  (score: 0.28)
            new SpawnScenario {
                civilianWaypoints = new[] { "55", "79", "39" },
                threatWaypoints   = new[] { "73", "44", "57", "52", "22", "66", "72", "13", "34", "20", "27", "21" }
            },
            // Scenario 13 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "84", "30", "20" },
                threatWaypoints   = new[] { "5", "22", "87", "64", "17", "53", "40", "12", "6", "29", "50", "85" }
            },
            // Scenario 14 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "10", "54", "58" },
                threatWaypoints   = new[] { "14", "11", "82", "46", "2", "65", "37", "72", "63", "19", "73", "36" }
            },
            // Scenario 15 - Difficulty: EASY  (score: 0.26)
            new SpawnScenario {
                civilianWaypoints = new[] { "83", "10", "58" },
                threatWaypoints   = new[] { "19", "15", "82", "68", "80", "23", "41", "12", "4", "72", "81", "28" }
            },
            // Scenario 16 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "31", "15" },
                threatWaypoints   = new[] { "34", "51", "63", "33", "71", "85", "41", "36", "9", "45", "7", "12" }
            },
            // Scenario 17 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "28", "34", "32" },
                threatWaypoints   = new[] { "15", "77", "7", "11", "46", "79", "72", "2", "65", "31", "51", "60" }
            },
            // Scenario 18 - Difficulty: MEDIUM  (score: 0.36)
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "24", "31" },
                threatWaypoints   = new[] { "18", "61", "44", "25", "78", "36", "86", "43", "30", "62", "38", "84" }
            },
            // Scenario 19 - Difficulty: MEDIUM  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "86", "52" },
                threatWaypoints   = new[] { "2", "83", "20", "48", "56", "75", "43", "8", "42", "87", "44", "54" }
            },
            // Scenario 20 - Difficulty: MEDIUM  (score: 0.48)
            new SpawnScenario {
                civilianWaypoints = new[] { "8", "79", "60" },
                threatWaypoints   = new[] { "7", "63", "62", "11", "49", "40", "3", "68", "87", "84", "47", "18" }
            },
            // Scenario 21 - Difficulty: MEDIUM  (score: 0.62)
            new SpawnScenario {
                civilianWaypoints = new[] { "81", "54", "48" },
                threatWaypoints   = new[] { "66", "2", "11", "26", "58", "87", "73", "49", "7", "85", "23", "65" }
            },
            // Scenario 22 - Difficulty: MEDIUM  (score: 0.46)
            new SpawnScenario {
                civilianWaypoints = new[] { "26", "63", "48" },
                threatWaypoints   = new[] { "34", "5", "25", "6", "52", "2", "55", "61", "86", "8", "76", "16" }
            },
            // Scenario 23 - Difficulty: MEDIUM  (score: 0.46)
            new SpawnScenario {
                civilianWaypoints = new[] { "54", "35", "50" },
                threatWaypoints   = new[] { "45", "14", "69", "47", "53", "5", "71", "87", "78", "81", "70", "55" }
            },
            // Scenario 24 - Difficulty: MEDIUM  (score: 0.43)
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "39", "35" },
                threatWaypoints   = new[] { "85", "22", "81", "17", "59", "40", "29", "83", "15", "49", "69", "50" }
            },
            // Scenario 25 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "79", "23", "33" },
                threatWaypoints   = new[] { "41", "34", "28", "54", "38", "84", "81", "61", "19", "32", "45", "37" }
            },
            // Scenario 26 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "85", "27" },
                threatWaypoints   = new[] { "89", "3", "43", "87", "40", "44", "69", "58", "84", "31", "48", "71" }
            },
            // Scenario 27 - Difficulty: MEDIUM  (score: 0.42)
            new SpawnScenario {
                civilianWaypoints = new[] { "58", "33", "15" },
                threatWaypoints   = new[] { "87", "84", "21", "57", "2", "53", "78", "30", "74", "12", "48", "69" }
            },
            // Scenario 28 - Difficulty: MEDIUM  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "86", "77", "9" },
                threatWaypoints   = new[] { "19", "52", "2", "43", "3", "45", "51", "50", "6", "38", "15", "79" }
            },
            // Scenario 29 - Difficulty: MEDIUM  (score: 0.54)
            new SpawnScenario {
                civilianWaypoints = new[] { "17", "21", "45" },
                threatWaypoints   = new[] { "15", "5", "79", "61", "35", "60", "68", "9", "10", "67", "7", "22" }
            },
            // Scenario 30 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "22", "73", "81" },
                threatWaypoints   = new[] { "57", "60", "5", "41", "88", "17", "3", "48", "12", "4", "72", "89" }
            },
            // Scenario 31 - Difficulty: MEDIUM  (score: 0.58)
            new SpawnScenario {
                civilianWaypoints = new[] { "25", "11", "15" },
                threatWaypoints   = new[] { "86", "35", "34", "3", "80", "7", "81", "79", "13", "36", "4", "88" }
            },
            // Scenario 32 - Difficulty: MEDIUM  (score: 0.55)
            new SpawnScenario {
                civilianWaypoints = new[] { "14", "64", "46" },
                threatWaypoints   = new[] { "85", "82", "62", "48", "22", "19", "88", "73", "34", "6", "75", "7" }
            },
            // Scenario 33 - Difficulty: MEDIUM  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "28", "35", "71" },
                threatWaypoints   = new[] { "26", "21", "50", "74", "79", "75", "85", "78", "19", "81", "89", "87" }
            },
            // Scenario 34 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "31", "15", "38" },
                threatWaypoints   = new[] { "19", "87", "34", "29", "68", "8", "62", "86", "88", "61", "79", "63" }
            },
            // Scenario 35 - Difficulty: MEDIUM  (score: 0.36)
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "40", "18" },
                threatWaypoints   = new[] { "45", "82", "28", "67", "64", "88", "76", "85", "61", "6", "29", "69" }
            },
            // Scenario 36 - Difficulty: MEDIUM  (score: 0.49)
            new SpawnScenario {
                civilianWaypoints = new[] { "76", "41", "11" },
                threatWaypoints   = new[] { "74", "66", "77", "79", "37", "52", "7", "49", "5", "31", "26", "78" }
            },
            // Scenario 37 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "15", "31", "30" },
                threatWaypoints   = new[] { "81", "39", "56", "79", "36", "22", "69", "82", "52", "51", "12", "48" }
            },
            // Scenario 38 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "33", "84" },
                threatWaypoints   = new[] { "85", "17", "77", "5", "4", "89", "6", "70", "53", "25", "37", "75" }
            },
            // Scenario 39 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "13", "14", "42" },
                threatWaypoints   = new[] { "68", "89", "32", "27", "35", "51", "24", "23", "7", "28", "12", "88" }
            },
            // Scenario 40 - Difficulty: MEDIUM  (score: 0.39)
            new SpawnScenario {
                civilianWaypoints = new[] { "30", "57", "86" },
                threatWaypoints   = new[] { "14", "56", "59", "88", "89", "33", "44", "65", "67", "4", "49", "16" }
            },
            // Scenario 41 - Difficulty: HARD  (score: 0.68)
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "83", "50" },
                threatWaypoints   = new[] { "29", "8", "84", "75", "87", "53", "5", "54", "12", "48", "40", "35" }
            },
            // Scenario 42 - Difficulty: HARD  (score: 0.77)
            new SpawnScenario {
                civilianWaypoints = new[] { "50", "41", "78" },
                threatWaypoints   = new[] { "43", "5", "53", "7", "54", "16", "83", "81", "79", "19", "60", "34" }
            },
            // Scenario 43 - Difficulty: HARD  (score: 0.73)
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "73", "89" },
                threatWaypoints   = new[] { "66", "2", "30", "71", "77", "9", "57", "35", "69", "50", "5", "11" }
            },
            // Scenario 44 - Difficulty: HARD  (score: 0.67)
            new SpawnScenario {
                civilianWaypoints = new[] { "36", "21", "10" },
                threatWaypoints   = new[] { "64", "33", "78", "25", "4", "81", "22", "5", "60", "3", "44", "56" }
            },
            // Scenario 45 - Difficulty: HARD  (score: 0.69)
            new SpawnScenario {
                civilianWaypoints = new[] { "53", "62", "82" },
                threatWaypoints   = new[] { "20", "2", "6", "12", "70", "44", "88", "84", "60", "68", "29", "3" }
            },
            // Scenario 46 - Difficulty: HARD  (score: 0.70)
            new SpawnScenario {
                civilianWaypoints = new[] { "8", "85", "42" },
                threatWaypoints   = new[] { "55", "37", "24", "78", "60", "73", "7", "5", "34", "69", "41", "83" }
            },
            // Scenario 47 - Difficulty: HARD  (score: 0.70)
            new SpawnScenario {
                civilianWaypoints = new[] { "9", "81", "10" },
                threatWaypoints   = new[] { "87", "44", "64", "85", "65", "24", "73", "63", "2", "16", "59", "7" }
            },
            // Scenario 48 - Difficulty: HARD  (score: 0.66)
            new SpawnScenario {
                civilianWaypoints = new[] { "9", "84", "72" },
                threatWaypoints   = new[] { "74", "15", "63", "58", "8", "88", "83", "64", "42", "40", "82", "59" }
            },
            // Scenario 49 - Difficulty: HARD  (score: 0.65)
            new SpawnScenario {
                civilianWaypoints = new[] { "73", "33", "44" },
                threatWaypoints   = new[] { "60", "30", "28", "36", "46", "76", "88", "8", "7", "2", "87", "11" }
            },
            // Scenario 50 - Difficulty: HARD  (score: 0.90)
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "50", "52" },
                threatWaypoints   = new[] { "17", "86", "53", "63", "44", "5", "77", "6", "74", "88", "60", "19" }
            },
        };
    }

    private static SpawnScenario[] GetMedium3Scenarios()
    {
        return new SpawnScenario[]
        {
            // Scenario 1 - Difficulty: EASY  (score: 0.29)
            new SpawnScenario {
                civilianWaypoints = new[] { "69", "46", "51" },
                threatWaypoints   = new[] { "63", "27", "70", "35", "60", "6", "43", "31", "56", "65", "54", "74" }
            },
            // Scenario 2 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "44", "37" },
                threatWaypoints   = new[] { "78", "7", "64", "82", "18", "72", "33", "43", "28", "77", "69", "5" }
            },
            // Scenario 3 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "49", "56" },
                threatWaypoints   = new[] { "32", "78", "80", "23", "40", "51", "18", "65", "24", "42", "16", "44" }
            },
            // Scenario 4 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "68", "28", "34" },
                threatWaypoints   = new[] { "67", "21", "35", "20", "18", "72", "81", "78", "3", "61", "63", "10" }
            },
            // Scenario 5 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "54", "22", "40" },
                threatWaypoints   = new[] { "42", "10", "17", "2", "8", "41", "80", "68", "70", "55", "36", "61" }
            },
            // Scenario 6 - Difficulty: EASY  (score: 0.31)
            new SpawnScenario {
                civilianWaypoints = new[] { "79", "39", "69" },
                threatWaypoints   = new[] { "7", "33", "20", "81", "37", "9", "19", "58", "4", "50", "31", "14" }
            },
            // Scenario 7 - Difficulty: EASY  (score: 0.18)
            new SpawnScenario {
                civilianWaypoints = new[] { "12", "79", "62" },
                threatWaypoints   = new[] { "31", "50", "57", "2", "51", "17", "74", "19", "54", "21", "26", "5" }
            },
            // Scenario 8 - Difficulty: EASY  (score: 0.27)
            new SpawnScenario {
                civilianWaypoints = new[] { "71", "55", "69" },
                threatWaypoints   = new[] { "74", "41", "35", "6", "43", "53", "56", "18", "36", "42", "82", "22" }
            },
            // Scenario 9 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "80", "57", "47" },
                threatWaypoints   = new[] { "38", "62", "43", "33", "31", "82", "71", "75", "11", "64", "65", "45" }
            },
            // Scenario 10 - Difficulty: EASY  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "74", "46" },
                threatWaypoints   = new[] { "24", "82", "7", "79", "67", "30", "35", "12", "76", "37", "39", "18" }
            },
            // Scenario 11 - Difficulty: EASY  (score: 0.32)
            new SpawnScenario {
                civilianWaypoints = new[] { "52", "38", "33" },
                threatWaypoints   = new[] { "6", "47", "30", "44", "41", "7", "50", "15", "51", "25", "26", "72" }
            },
            // Scenario 12 - Difficulty: EASY  (score: 0.26)
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "80", "20" },
                threatWaypoints   = new[] { "57", "49", "9", "14", "76", "42", "43", "63", "37", "81", "60", "28" }
            },
            // Scenario 13 - Difficulty: EASY  (score: 0.24)
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "49", "12" },
                threatWaypoints   = new[] { "41", "13", "64", "7", "47", "19", "39", "26", "34", "35", "56", "32" }
            },
            // Scenario 14 - Difficulty: EASY  (score: 0.26)
            new SpawnScenario {
                civilianWaypoints = new[] { "48", "37", "39" },
                threatWaypoints   = new[] { "38", "67", "79", "23", "11", "17", "56", "78", "6", "55", "70", "30" }
            },
            // Scenario 15 - Difficulty: EASY  (score: 0.33)
            new SpawnScenario {
                civilianWaypoints = new[] { "52", "75", "21" },
                threatWaypoints   = new[] { "25", "54", "27", "82", "31", "38", "29", "12", "2", "70", "77", "37" }
            },
            // Scenario 16 - Difficulty: MEDIUM  (score: 0.41)
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "36", "17" },
                threatWaypoints   = new[] { "82", "46", "79", "9", "33", "2", "19", "69", "54", "5", "58", "20" }
            },
            // Scenario 17 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "53", "81", "34" },
                threatWaypoints   = new[] { "2", "9", "41", "31", "69", "80", "77", "7", "70", "37", "65", "13" }
            },
            // Scenario 18 - Difficulty: MEDIUM  (score: 0.46)
            new SpawnScenario {
                civilianWaypoints = new[] { "63", "29", "34" },
                threatWaypoints   = new[] { "28", "79", "6", "37", "18", "9", "45", "65", "23", "21", "20", "25" }
            },
            // Scenario 19 - Difficulty: MEDIUM  (score: 0.41)
            new SpawnScenario {
                civilianWaypoints = new[] { "23", "7", "18" },
                threatWaypoints   = new[] { "44", "4", "41", "66", "43", "12", "27", "61", "5", "39", "45", "3" }
            },
            // Scenario 20 - Difficulty: MEDIUM  (score: 0.43)
            new SpawnScenario {
                civilianWaypoints = new[] { "35", "38", "24" },
                threatWaypoints   = new[] { "66", "31", "76", "4", "71", "44", "62", "65", "37", "79", "75", "70" }
            },
            // Scenario 21 - Difficulty: MEDIUM  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "45", "63", "71" },
                threatWaypoints   = new[] { "60", "39", "48", "5", "6", "4", "81", "7", "8", "10", "38", "72" }
            },
            // Scenario 22 - Difficulty: MEDIUM  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "34", "71", "64" },
                threatWaypoints   = new[] { "6", "77", "65", "42", "48", "22", "44", "33", "35", "69", "5", "39" }
            },
            // Scenario 23 - Difficulty: MEDIUM  (score: 0.59)
            new SpawnScenario {
                civilianWaypoints = new[] { "21", "66", "49" },
                threatWaypoints   = new[] { "20", "13", "44", "11", "65", "47", "27", "15", "19", "57", "41", "37" }
            },
            // Scenario 24 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "30", "51", "46" },
                threatWaypoints   = new[] { "26", "31", "50", "60", "48", "64", "82", "44", "8", "39", "22", "24" }
            },
            // Scenario 25 - Difficulty: MEDIUM  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "56", "43" },
                threatWaypoints   = new[] { "10", "22", "30", "82", "49", "3", "66", "26", "58", "51", "25", "2" }
            },
            // Scenario 26 - Difficulty: MEDIUM  (score: 0.53)
            new SpawnScenario {
                civilianWaypoints = new[] { "45", "54", "79" },
                threatWaypoints   = new[] { "40", "17", "59", "53", "50", "44", "8", "21", "82", "5", "75", "27" }
            },
            // Scenario 27 - Difficulty: MEDIUM  (score: 0.41)
            new SpawnScenario {
                civilianWaypoints = new[] { "24", "7", "28" },
                threatWaypoints   = new[] { "5", "4", "36", "37", "51", "71", "77", "38", "74", "40", "78", "80" }
            },
            // Scenario 28 - Difficulty: MEDIUM  (score: 0.51)
            new SpawnScenario {
                civilianWaypoints = new[] { "54", "40", "48" },
                threatWaypoints   = new[] { "26", "16", "3", "66", "14", "82", "44", "34", "5", "73", "12", "6" }
            },
            // Scenario 29 - Difficulty: MEDIUM  (score: 0.50)
            new SpawnScenario {
                civilianWaypoints = new[] { "37", "20", "48" },
                threatWaypoints   = new[] { "33", "73", "72", "69", "80", "39", "5", "2", "9", "56", "17", "16" }
            },
            // Scenario 30 - Difficulty: MEDIUM  (score: 0.40)
            new SpawnScenario {
                civilianWaypoints = new[] { "44", "72", "41" },
                threatWaypoints   = new[] { "11", "80", "46", "52", "20", "39", "31", "6", "58", "59", "14", "24" }
            },
            // Scenario 31 - Difficulty: MEDIUM  (score: 0.46)
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "37", "43" },
                threatWaypoints   = new[] { "3", "2", "41", "58", "20", "25", "10", "79", "44", "4", "19", "22" }
            },
            // Scenario 32 - Difficulty: MEDIUM  (score: 0.49)
            new SpawnScenario {
                civilianWaypoints = new[] { "33", "62", "58" },
                threatWaypoints   = new[] { "61", "59", "28", "57", "40", "46", "78", "41", "20", "54", "10", "15" }
            },
            // Scenario 33 - Difficulty: MEDIUM  (score: 0.41)
            new SpawnScenario {
                civilianWaypoints = new[] { "76", "7", "72" },
                threatWaypoints   = new[] { "54", "51", "2", "79", "44", "33", "64", "5", "3", "68", "47", "10" }
            },
            // Scenario 34 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "31", "62", "65" },
                threatWaypoints   = new[] { "24", "10", "73", "80", "78", "18", "30", "68", "26", "3", "46", "7" }
            },
            // Scenario 35 - Difficulty: MEDIUM  (score: 0.46)
            new SpawnScenario {
                civilianWaypoints = new[] { "32", "29", "62" },
                threatWaypoints   = new[] { "16", "57", "52", "28", "55", "61", "7", "5", "71", "69", "73", "9" }
            },
            // Scenario 36 - Difficulty: MEDIUM  (score: 0.44)
            new SpawnScenario {
                civilianWaypoints = new[] { "59", "73", "26" },
                threatWaypoints   = new[] { "6", "79", "65", "29", "76", "40", "82", "61", "12", "60", "8", "33" }
            },
            // Scenario 37 - Difficulty: MEDIUM  (score: 0.35)
            new SpawnScenario {
                civilianWaypoints = new[] { "39", "54", "31" },
                threatWaypoints   = new[] { "23", "65", "74", "52", "36", "4", "38", "40", "61", "49", "10", "67" }
            },
            // Scenario 38 - Difficulty: MEDIUM  (score: 0.38)
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "52", "27" },
                threatWaypoints   = new[] { "17", "32", "71", "78", "56", "63", "73", "66", "64", "51", "10", "8" }
            },
            // Scenario 39 - Difficulty: MEDIUM  (score: 0.43)
            new SpawnScenario {
                civilianWaypoints = new[] { "43", "62", "49" },
                threatWaypoints   = new[] { "22", "51", "61", "3", "7", "27", "57", "14", "68", "25", "69", "33" }
            },
            // Scenario 40 - Difficulty: MEDIUM  (score: 0.43)
            new SpawnScenario {
                civilianWaypoints = new[] { "25", "36", "62" },
                threatWaypoints   = new[] { "66", "42", "11", "40", "80", "54", "8", "16", "70", "67", "13", "61" }
            },
            // Scenario 41 - Difficulty: HARD  (score: 0.82)
            new SpawnScenario {
                civilianWaypoints = new[] { "57", "27", "78" },
                threatWaypoints   = new[] { "47", "62", "51", "82", "80", "42", "16", "43", "75", "20", "19", "81" }
            },
            // Scenario 42 - Difficulty: HARD  (score: 0.66)
            new SpawnScenario {
                civilianWaypoints = new[] { "40", "41", "80" },
                threatWaypoints   = new[] { "61", "10", "44", "62", "46", "58", "30", "29", "2", "60", "74", "38" }
            },
            // Scenario 43 - Difficulty: HARD  (score: 0.65)
            new SpawnScenario {
                civilianWaypoints = new[] { "80", "17", "41" },
                threatWaypoints   = new[] { "44", "16", "11", "49", "78", "30", "4", "5", "37", "61", "20", "52" }
            },
            // Scenario 44 - Difficulty: HARD  (score: 1.00)
            new SpawnScenario {
                civilianWaypoints = new[] { "59", "24", "48" },
                threatWaypoints   = new[] { "14", "75", "73", "16", "66", "11", "82", "49", "32", "44", "9", "5" }
            },
            // Scenario 45 - Difficulty: HARD  (score: 0.68)
            new SpawnScenario {
                civilianWaypoints = new[] { "46", "64", "21" },
                threatWaypoints   = new[] { "29", "3", "51", "69", "79", "48", "31", "2", "30", "11", "80", "82" }
            },
            // Scenario 46 - Difficulty: HARD  (score: 0.71)
            new SpawnScenario {
                civilianWaypoints = new[] { "54", "17", "30" },
                threatWaypoints   = new[] { "75", "19", "7", "64", "16", "11", "25", "59", "63", "74", "82", "43" }
            },
            // Scenario 47 - Difficulty: HARD  (score: 0.92)
            new SpawnScenario {
                civilianWaypoints = new[] { "37", "78", "58" },
                threatWaypoints   = new[] { "52", "79", "63", "76", "47", "73", "82", "17", "5", "33", "67", "57" }
            },
            // Scenario 48 - Difficulty: HARD  (score: 0.69)
            new SpawnScenario {
                civilianWaypoints = new[] { "81", "71", "58" },
                threatWaypoints   = new[] { "14", "18", "19", "41", "53", "57", "82", "11", "47", "63", "9", "5" }
            },
            // Scenario 49 - Difficulty: HARD  (score: 0.74)
            new SpawnScenario {
                civilianWaypoints = new[] { "47", "23", "20" },
                threatWaypoints   = new[] { "80", "63", "3", "16", "17", "61", "68", "46", "2", "58", "34", "12" }
            },
            // Scenario 50 - Difficulty: HARD  (score: 0.82)
            new SpawnScenario {
                civilianWaypoints = new[] { "80", "73", "58" },
                threatWaypoints   = new[] { "39", "5", "67", "78", "32", "4", "30", "63", "55", "16", "64", "46" }
            },
        };
    }
}
