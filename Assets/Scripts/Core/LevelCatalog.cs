using System.Collections.Generic;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Five handcrafted, mathematically BFS-verified isometric Sokoban levels.
    /// Level 01 closely echoes the reference illustration; Levels 02-05 introduce
    /// multi-switches, bi-directional crates, fragile collapsing tiles, and color-coded circuits.
    /// </summary>
    public static class LevelCatalog
    {
        private static List<LevelDef> _cached;

        public static List<LevelDef> GetLevels()
        {
            if (_cached != null) return _cached;
            _cached = new List<LevelDef>
            {
                BuildLevel01(),
                BuildLevel02(),
                BuildLevel03(),
                BuildLevel04(),
                BuildLevel05()
            };
            return _cached;
        }

        private static Vector2Int P(int x, int y) => new Vector2Int(x, y);

        /// <summary>
        /// LEVEL 01 — First Circuit (7x7)
        /// Faithful visual & mechanical match to the reference picture.
        /// Optimal: 7 moves | Limit: 12 moves.
        /// </summary>
        private static LevelDef BuildLevel01()
        {
            var lv = new LevelDef
            {
                index = 0,
                displayCode = "LEVEL 01",
                title = "First Circuit",
                hintText = "Push the box onto the target tile!",
                width = 7,
                height = 7,
                moveLimit = 12,
                parMoves = 7,
                playerStart = P(3, 3),
                startFacing = GridDir.South,
                portalPos = P(6, 3)
            };

            lv.walls.AddRange(new[]
            {
                P(2, 5), P(3, 5), P(4, 5),
                P(1, 3), P(1, 4),
                P(1, 1),
                P(5, 2), P(5, 1), P(4, 1), P(5, 4),
                P(6, 4), P(6, 2)
            });

            lv.targets.Add(new TargetDef(3, 0, SwitchColor.Green));

            lv.crates.AddRange(new[]
            {
                new CrateDef(3, 1, PushRule.OnlySouth, SwitchColor.Green), // Push onto (3,0) target!
                new CrateDef(4, 3, PushRule.OnlyNorth, SwitchColor.Green), // Clear exit corridor!
                new CrateDef(2, 2, PushRule.OnlyWest,  SwitchColor.Green),
                new CrateDef(1, 2, PushRule.OnlyWest,  SwitchColor.Green),
                new CrateDef(0, 4, PushRule.OnlySouth, SwitchColor.Green),
                new CrateDef(2, 6, PushRule.OnlyEast,  SwitchColor.Green),
                new CrateDef(4, 6, PushRule.OnlyEast,  SwitchColor.Green),
                new CrateDef(6, 1, PushRule.OnlyNorth, SwitchColor.Green)
            });

            lv.gates.Add(new GateDef(4, 3, 5, 3, P(3, 0))); // Exit lane barrier
            lv.gates.Add(new GateDef(2, 4, 2, 5, P(3, 0))); // Courtyard side barrier
            lv.gates.Add(new GateDef(2, 1, 2, 0, P(3, 0))); // Lower side barrier

            lv.circuits.Add(new CircuitPathDef(P(3, 0), SwitchColor.Green,
                P(3, 0), P(3, 1), P(3, 2), P(3, 3), P(4, 3), P(5, 3), P(6, 3)));
            lv.circuits.Add(new CircuitPathDef(P(3, 0), SwitchColor.Green,
                P(3, 3), P(2, 3), P(2, 4)));
            lv.circuits.Add(new CircuitPathDef(P(3, 0), SwitchColor.Green,
                P(3, 1), P(2, 1)));

            return lv;
        }

        /// <summary>
        /// LEVEL 02 — Double Lock (7x7)
        /// Two green switches + staged inner gate & portal gate + bi-directional arrows.
        /// Optimal: 13 moves | Limit: 20 moves.
        /// </summary>
        private static LevelDef BuildLevel02()
        {
            var lv = new LevelDef
            {
                index = 1,
                displayCode = "LEVEL 02",
                title = "Double Lock",
                hintText = "Activate BOTH green switches to unlock the exit portal!",
                width = 7,
                height = 7,
                moveLimit = 20,
                parMoves = 13,
                playerStart = P(1, 3),
                startFacing = GridDir.East,
                portalPos = P(6, 3)
            };

            lv.walls.AddRange(new[]
            {
                P(0, 6), P(1, 6), P(5, 6), P(6, 6),
                P(0, 0), P(1, 0), P(5, 0), P(6, 0),
                P(3, 6), P(3, 5), P(3, 4),
                P(3, 2), P(3, 1), P(3, 0),
                P(6, 4), P(6, 2), P(5, 4), P(5, 2)
            });

            lv.targets.Add(new TargetDef(2, 0, SwitchColor.Green));
            lv.targets.Add(new TargetDef(4, 6, SwitchColor.Green));

            lv.crates.AddRange(new[]
            {
                new CrateDef(2, 2, PushRule.OnlySouth, SwitchColor.Green),
                new CrateDef(4, 4, PushRule.OnlyNorth, SwitchColor.Green),
                new CrateDef(2, 4, PushRule.AxisEW,    SwitchColor.Green),
                new CrateDef(4, 2, PushRule.AxisEW,    SwitchColor.Green)
            });

            lv.gates.Add(new GateDef(3, 3, 4, 3, P(2, 0)));
            lv.gates.Add(new GateDef(5, 3, 6, 3, P(2, 0), P(4, 6)));

            lv.circuits.Add(new CircuitPathDef(P(2, 0), SwitchColor.Green,
                P(2, 0), P(2, 1), P(2, 2), P(2, 3), P(3, 3), P(4, 3)));
            lv.circuits.Add(new CircuitPathDef(P(4, 6), SwitchColor.Green,
                P(4, 6), P(4, 5), P(4, 4), P(4, 3), P(5, 3), P(6, 3)));

            return lv;
        }

        /// <summary>
        /// LEVEL 03 — Cracking Stone (7x7)
        /// Introduces Fragile Floor tiles that crumble as soon as the robot steps off them.
        /// Optimal: 15 moves | Limit: 22 moves.
        /// </summary>
        private static LevelDef BuildLevel03()
        {
            var lv = new LevelDef
            {
                index = 2,
                displayCode = "LEVEL 03",
                title = "Cracking Stone",
                hintText = "Careful! Cracked stone tiles collapse once you step off them!",
                width = 7,
                height = 7,
                moveLimit = 22,
                parMoves = 15,
                playerStart = P(1, 3),
                startFacing = GridDir.East,
                portalPos = P(6, 3)
            };

            lv.walls.AddRange(new[]
            {
                P(0, 6), P(0, 5), P(6, 6), P(6, 5),
                P(0, 0), P(0, 1), P(6, 0), P(6, 1),
                P(5, 4), P(5, 2), P(6, 4), P(6, 2),
                P(3, 3)
            });

            lv.fragileTiles.AddRange(new[]
            {
                P(1, 4), P(2, 5), P(3, 5),
                P(1, 2), P(2, 1), P(3, 1),
                P(4, 3)
            });

            lv.targets.Add(new TargetDef(4, 5, SwitchColor.Green));
            lv.targets.Add(new TargetDef(4, 1, SwitchColor.Green));

            lv.crates.AddRange(new[]
            {
                new CrateDef(3, 5, PushRule.OnlyEast, SwitchColor.Green),
                new CrateDef(3, 1, PushRule.OnlyEast, SwitchColor.Green)
            });

            lv.gates.Add(new GateDef(5, 3, 6, 3, P(4, 5), P(4, 1)));

            lv.circuits.Add(new CircuitPathDef(P(4, 5), SwitchColor.Green,
                P(4, 5), P(4, 4), P(4, 3), P(5, 3), P(6, 3)));
            lv.circuits.Add(new CircuitPathDef(P(4, 1), SwitchColor.Green,
                P(4, 1), P(4, 2), P(4, 3), P(5, 3), P(6, 3)));

            return lv;
        }

        /// <summary>
        /// LEVEL 04 — Chromatic Circuit (7x7)
        /// Color-coded Red & Blue crates must be cross-routed to matching Red & Blue targets!
        /// Optimal: 27 moves | Limit: 36 moves.
        /// </summary>
        private static LevelDef BuildLevel04()
        {
            var lv = new LevelDef
            {
                index = 3,
                displayCode = "LEVEL 04",
                title = "Chromatic Circuit",
                hintText = "Match the RED box to the RED tile & BLUE box to the BLUE tile!",
                width = 7,
                height = 7,
                moveLimit = 36,
                parMoves = 27,
                playerStart = P(1, 3),
                startFacing = GridDir.East,
                portalPos = P(6, 3)
            };

            lv.walls.AddRange(new[]
            {
                P(0, 6), P(6, 6), P(0, 0), P(6, 0),
                P(5, 4), P(5, 2), P(6, 4), P(6, 2),
                P(0, 5), P(0, 1)
            });

            lv.targets.Add(new TargetDef(4, 5, SwitchColor.Red));
            lv.targets.Add(new TargetDef(4, 1, SwitchColor.Blue));

            lv.crates.AddRange(new[]
            {
                new CrateDef(3, 2, PushRule.Omni,   SwitchColor.Red),
                new CrateDef(3, 4, PushRule.Omni,   SwitchColor.Blue),
                new CrateDef(4, 3, PushRule.AxisNS, SwitchColor.Green)
            });

            lv.gates.Add(new GateDef(5, 3, 6, 3, P(4, 5), P(4, 1)));

            lv.circuits.Add(new CircuitPathDef(P(4, 5), SwitchColor.Red,
                P(4, 5), P(4, 4), P(4, 3), P(5, 3), P(6, 3)));
            lv.circuits.Add(new CircuitPathDef(P(4, 1), SwitchColor.Blue,
                P(4, 1), P(4, 2), P(4, 3), P(5, 3), P(6, 3)));

            return lv;
        }

        /// <summary>
        /// LEVEL 05 — Sky Citadel (8x8)
        /// Grand finale combining directional & bi-directional crates, Red/Blue/Green color targets,
        /// fragile floor tiles, and dual staged gates!
        /// Optimal: 20 moves | Limit: 30 moves.
        /// </summary>
        private static LevelDef BuildLevel05()
        {
            var lv = new LevelDef
            {
                index = 4,
                displayCode = "LEVEL 05",
                title = "Sky Citadel",
                hintText = "Finale! Combine colored switches, arrows & fragile stones!",
                width = 8,
                height = 8,
                moveLimit = 30,
                parMoves = 20,
                playerStart = P(1, 4),
                startFacing = GridDir.East,
                portalPos = P(7, 4)
            };

            lv.walls.AddRange(new[]
            {
                P(0, 7), P(0, 6), P(7, 7), P(7, 6),
                P(0, 0), P(0, 1), P(7, 0), P(7, 1),
                P(4, 7), P(4, 6), P(4, 5),
                P(4, 3), P(4, 2), P(4, 1), P(4, 0),
                P(6, 5), P(6, 3), P(7, 5), P(7, 3)
            });

            lv.fragileTiles.AddRange(new[]
            {
                P(2, 5), P(2, 3), P(5, 3), P(6, 6)
            });

            lv.targets.Add(new TargetDef(3, 7, SwitchColor.Red));
            lv.targets.Add(new TargetDef(3, 0, SwitchColor.Blue));
            lv.targets.Add(new TargetDef(5, 7, SwitchColor.Green));

            lv.crates.AddRange(new[]
            {
                new CrateDef(3, 5, PushRule.OnlyNorth, SwitchColor.Red),
                new CrateDef(3, 2, PushRule.OnlySouth, SwitchColor.Blue),
                new CrateDef(5, 5, PushRule.OnlyNorth, SwitchColor.Green),
                new CrateDef(2, 4, PushRule.AxisNS,    SwitchColor.Green)
            });

            lv.gates.Add(new GateDef(4, 4, 5, 4, P(3, 7), P(3, 0)));
            lv.gates.Add(new GateDef(6, 4, 7, 4, P(3, 7), P(3, 0), P(5, 7)));

            lv.circuits.Add(new CircuitPathDef(P(3, 7), SwitchColor.Red,
                P(3, 7), P(3, 6), P(3, 5), P(3, 4), P(4, 4), P(5, 4)));
            lv.circuits.Add(new CircuitPathDef(P(3, 0), SwitchColor.Blue,
                P(3, 0), P(3, 1), P(3, 2), P(3, 3), P(3, 4), P(4, 4), P(5, 4)));
            lv.circuits.Add(new CircuitPathDef(P(5, 7), SwitchColor.Green,
                P(5, 7), P(5, 6), P(5, 5), P(5, 4), P(6, 4), P(7, 4)));

            return lv;
        }
    }
}
