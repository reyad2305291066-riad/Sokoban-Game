using System;
using System.Collections.Generic;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Cardinal directions on the isometric grid.
    /// East (+X) = Top-Right (toward Exit Portal), West (-X) = Bottom-Left,
    /// North (+Y) = Top-Left, South (-Y) = Bottom-Right.
    /// </summary>
    public enum GridDir
    {
        East = 0,   // (+1,  0) -> Screen Top-Right
        West = 1,   // (-1,  0) -> Screen Bottom-Left
        North = 2,  // ( 0, +1) -> Screen Top-Left
        South = 3   // ( 0, -1) -> Screen Bottom-Right
    }

    public enum PushRule
    {
        OnlyEast,
        OnlyWest,
        OnlyNorth,
        OnlySouth,
        AxisEW,     // Bi-directional along East-West (+X / -X)
        AxisNS,     // Bi-directional along North-South (+Y / -Y)
        Omni        // Any of the 4 directions
    }

    public enum SwitchColor
    {
        Green = 0,  // Classic emerald pressure plate + standard wooden crate
        Red = 1,    // Crimson pressure plate + red-accented crate
        Blue = 2    // Cobalt pressure plate + blue-accented crate
    }

    public enum TileKind
    {
        Floor = 0,
        Wall = 1,
        Fragile = 2
    }

    public enum GameState
    {
        Title,
        Playing,
        Paused,
        LevelComplete,
        OutOfMoves,
        Victory
    }

    [Serializable]
    public struct CrateDef
    {
        public Vector2Int startPos;
        public PushRule rule;
        public SwitchColor color;

        public CrateDef(int x, int y, PushRule rule, SwitchColor color = SwitchColor.Green)
        {
            this.startPos = new Vector2Int(x, y);
            this.rule = rule;
            this.color = color;
        }
    }

    [Serializable]
    public struct TargetDef
    {
        public Vector2Int pos;
        public SwitchColor color;

        public TargetDef(int x, int y, SwitchColor color = SwitchColor.Green)
        {
            this.pos = new Vector2Int(x, y);
            this.color = color;
        }
    }

    [Serializable]
    public struct GateDef
    {
        public Vector2Int tileA;
        public Vector2Int tileB;
        public Vector2Int[] requiredTargets;

        public GateDef(int x1, int y1, int x2, int y2, params Vector2Int[] requiredTargets)
        {
            this.tileA = new Vector2Int(x1, y1);
            this.tileB = new Vector2Int(x2, y2);
            this.requiredTargets = requiredTargets;
        }
    }

    [Serializable]
    public struct CircuitPathDef
    {
        public Vector2Int sourceTarget;
        public SwitchColor color;
        public Vector2Int[] waypoints;

        public CircuitPathDef(Vector2Int sourceTarget, SwitchColor color, params Vector2Int[] waypoints)
        {
            this.sourceTarget = sourceTarget;
            this.color = color;
            this.waypoints = waypoints;
        }
    }

    [Serializable]
    public class LevelDef
    {
        public int index;
        public string displayCode;   // e.g. "LEVEL 01"
        public string title;
        public string hintText;
        public int width;
        public int height;
        public int moveLimit;
        public int parMoves;
        public Vector2Int playerStart;
        public GridDir startFacing;
        public Vector2Int portalPos;
        public List<Vector2Int> walls = new List<Vector2Int>();
        public List<Vector2Int> fragileTiles = new List<Vector2Int>();
        public List<TargetDef> targets = new List<TargetDef>();
        public List<CrateDef> crates = new List<CrateDef>();
        public List<GateDef> gates = new List<GateDef>();
        public List<CircuitPathDef> circuits = new List<CircuitPathDef>();
    }

    /// <summary>
    /// Snapshot for multi-step Undo (Z key).
    /// </summary>
    public struct MoveSnapshot
    {
        public Vector2Int playerPos;
        public GridDir playerFacing;
        public Vector2Int[] cratePositions;
        public List<Vector2Int> brokenFragiles;
        public int movesUsed;
    }

    public static class GridHelper
    {
        public const float TileSpacing = 1.04f;
        public const float TileTopY = 0.30f;

        public static Vector2Int ToDelta(GridDir dir)
        {
            switch (dir)
            {
                case GridDir.East: return new Vector2Int(1, 0);
                case GridDir.West: return new Vector2Int(-1, 0);
                case GridDir.North: return new Vector2Int(0, 1);
                case GridDir.South: return new Vector2Int(0, -1);
                default: return Vector2Int.zero;
            }
        }

        public static Vector3 ToWorldDir(GridDir dir)
        {
            switch (dir)
            {
                case GridDir.East: return Vector3.right;
                case GridDir.West: return Vector3.left;
                case GridDir.North: return Vector3.forward;
                case GridDir.South: return Vector3.back;
                default: return Vector3.forward;
            }
        }

        public static float ToYawDegrees(GridDir dir)
        {
            switch (dir)
            {
                case GridDir.North: return 0f;
                case GridDir.East: return 90f;
                case GridDir.South: return 180f;
                case GridDir.West: return 270f;
                default: return 0f;
            }
        }

        public static bool AllowsPush(PushRule rule, GridDir dir)
        {
            switch (rule)
            {
                case PushRule.OnlyEast: return dir == GridDir.East;
                case PushRule.OnlyWest: return dir == GridDir.West;
                case PushRule.OnlyNorth: return dir == GridDir.North;
                case PushRule.OnlySouth: return dir == GridDir.South;
                case PushRule.AxisEW: return dir == GridDir.East || dir == GridDir.West;
                case PushRule.AxisNS: return dir == GridDir.North || dir == GridDir.South;
                case PushRule.Omni: return true;
                default: return false;
            }
        }

        public static Vector3 GridToWorld(Vector2Int grid, int width, int height, float y = TileTopY)
        {
            float cx = (width - 1) * 0.5f;
            float cz = (height - 1) * 0.5f;
            return new Vector3((grid.x - cx) * TileSpacing, y, (grid.y - cz) * TileSpacing);
        }

        public static string EdgeKey(Vector2Int a, Vector2Int b)
        {
            if (a.x < b.x || (a.x == b.x && a.y < b.y))
                return $"{a.x},{a.y}-{b.x},{b.y}";
            return $"{b.x},{b.y}-{a.x},{a.y}";
        }
    }
}
