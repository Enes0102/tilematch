using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Game.Level
{
    public sealed class LevelReport
    {
        public int TileCount;
        public int[] PerType;
        public int LayerCount;
        public bool MultiplesOfThree;
        public bool Solvable;
        public int PeakTray;
        public int InitialOpen;
        public int WidthUnits;
        public int HeightUnits;
        public bool FitsScreen;
        public bool HasTileSet;

        public bool Ok => MultiplesOfThree && Solvable && PeakTray <= LevelGenerator.TrayCapacity && FitsScreen && HasTileSet;

        public string ToText(string name)
        {
            var sb = new StringBuilder();
            sb.Append(name).Append(": ").Append(Ok ? "OK" : "HATA");
            sb.Append(" | tas ").Append(TileCount);
            sb.Append(" | tur ").Append(PerType.Count(c => c > 0));
            sb.Append(" | katman ").Append(LayerCount);
            sb.Append(" | acik ").Append(InitialOpen);
            sb.Append(" | tepsi en yuksek ").Append(PeakTray);
            sb.Append(" | kutu ").Append(WidthUnits).Append("x").Append(HeightUnits);
            sb.Append(" | 3un kati ").Append(MultiplesOfThree);
            sb.Append(" | cozulebilir ").Append(Solvable);
            sb.Append(" | sigar ").Append(FitsScreen);
            sb.Append(" | tileset ").Append(HasTileSet);
            sb.Append(" | adetler [").Append(string.Join(",", PerType)).Append("]");
            return sb.ToString();
        }
    }

    public static class LevelValidator
    {
        public const int SolverNodeLimit = 500000;

        public static LevelReport Validate(LevelData level)
        {
            var report = Validate(level.Placements);
            report.HasTileSet = level.TileSet != null && report.PerType.Length <= level.TileSet.Count;
            return report;
        }

        public static LevelReport Validate(IReadOnlyList<TilePlacement> placements)
        {
            var maxType = 0;
            var maxLayer = 0;
            var minX = int.MaxValue;
            var minY = int.MaxValue;
            var maxX = int.MinValue;
            var maxY = int.MinValue;
            foreach (var p in placements)
            {
                maxType = System.Math.Max(maxType, p.typeIndex);
                maxLayer = System.Math.Max(maxLayer, p.layer);
                minX = System.Math.Min(minX, p.position.x);
                minY = System.Math.Min(minY, p.position.y);
                maxX = System.Math.Max(maxX, p.position.x);
                maxY = System.Math.Max(maxY, p.position.y);
            }

            var report = new LevelReport
            {
                TileCount = placements.Count,
                PerType = new int[maxType + 1],
                LayerCount = placements.Count == 0 ? 0 : maxLayer + 1,
                HasTileSet = true
            };

            foreach (var p in placements)
            {
                report.PerType[p.typeIndex]++;
            }

            report.MultiplesOfThree = placements.Count > 0 && report.PerType.All(c => c % 3 == 0);
            if (placements.Count > 0)
            {
                report.WidthUnits = maxX - minX + Board.BoardModel.TileUnits;
                report.HeightUnits = maxY - minY + Board.BoardModel.TileUnits;
                report.FitsScreen = report.WidthUnits <= LevelGenerator.MaxBoardWidthUnits && report.HeightUnits <= LevelGenerator.MaxBoardHeightUnits;
                report.InitialOpen = new Board.BoardModel(placements).CountOpen();
                report.Solvable = LevelSolver.TrySolve(placements, LevelGenerator.TrayCapacity, SolverNodeLimit, out _, out report.PeakTray);
            }

            return report;
        }
    }
}
