using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Dữ liệu 1 vũng/hồ nước liên thông chia theo từng lớp đồng tâm từ rìa vào tâm (DryRings):
    /// - DryRings[0]: toàn bộ các ô viền ngoài cùng (tiếp giáp bờ đất).
    /// - DryRings[1]: lớp bên trong tiếp theo ... DryRings[Count-1]: vùng lõi sâu nhất.
    /// Chỉ khi múc đủ toàn bộ dung lượng của 1 lớp viền thì CẢ lớp viền đó mới cạn đồng loạt cùng lúc.
    /// </summary>
    public class LakeBody
    {
        private readonly List<List<Vector2Int>> _dryRings;
        private readonly int[] _ringCumulativeUnits;

        public string LakeId { get; }
        public IReadOnlyList<List<Vector2Int>> DryRings => _dryRings;
        public int TileCount { get; }
        public int UnitsPerTile { get; }
        public int MaxUnits { get; }
        public int CurrentUnits { get; private set; }
        public int DrainedUnits => MaxUnits - CurrentUnits;

        /// <summary>
        /// Số lớp viền ngoài đã cạn hoàn toàn (0 .. DryRings.Count).
        /// </summary>
        public int DryRingCount
        {
            get
            {
                if (CurrentUnits <= 0) return _dryRings.Count;

                int drained = DrainedUnits;
                int count = 0;
                for (int i = 0; i < _ringCumulativeUnits.Length; i++)
                {
                    if (drained >= _ringCumulativeUnits[i])
                        count = i + 1;
                    else
                        break;
                }
                return count;
            }
        }

        public LakeBody(string lakeId, List<List<Vector2Int>> dryRings, int unitsPerTile)
        {
            LakeId = lakeId;
            _dryRings = dryRings;
            UnitsPerTile = Mathf.Max(1, unitsPerTile);

            _ringCumulativeUnits = new int[_dryRings.Count];
            int totalTiles = 0;
            for (int i = 0; i < _dryRings.Count; i++)
            {
                totalTiles += _dryRings[i].Count;
                _ringCumulativeUnits[i] = totalTiles * UnitsPerTile;
            }

            TileCount = totalTiles;
            MaxUnits = totalTiles * UnitsPerTile;
            CurrentUnits = MaxUnits;
        }

        /// <summary>
        /// Số đơn vị nước còn lại cần múc thêm để làm cạn đồng loạt lớp viền ngoài tiếp theo.
        /// </summary>
        public int GetUnitsLeftInCurrentOuterRing()
        {
            int dryRings = DryRingCount;
            if (dryRings >= _ringCumulativeUnits.Length) return 0;
            return Mathf.Max(0, _ringCumulativeUnits[dryRings] - DrainedUnits);
        }

        public bool SetUnits(int newUnits, out int prevDryRingCount, out int newDryRingCount)
        {
            prevDryRingCount = DryRingCount;
            CurrentUnits = Mathf.Clamp(newUnits, 0, MaxUnits);
            newDryRingCount = DryRingCount;
            return prevDryRingCount != newDryRingCount;
        }
    }

    /// <summary>
    /// Pure C# Model quản lý toàn bộ hồ nước ngọt trên bản đồ theo thuật toán:
    /// 1) Connected Component BFS (4 hướng) gom các ô nước nối liền thành từng hồ độc lập.
    /// 2) Multi-Source BFS Distance Transform tách từng hồ thành các vòng đồng tâm từ rìa vào tâm.
    /// </summary>
    public class LakeWaterModel
    {
        private static readonly Vector2Int[] CardinalDirs =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        private readonly Dictionary<string, LakeBody> _lakesById = new Dictionary<string, LakeBody>();
        private readonly Dictionary<Vector2Int, LakeBody> _cellToLake = new Dictionary<Vector2Int, LakeBody>();
        private readonly List<LakeBody> _allLakes = new List<LakeBody>();

        public int UnitsPerTile { get; private set; }
        public IReadOnlyList<LakeBody> AllLakes => _allLakes;

        public void BuildFromWaterCells(IEnumerable<Vector2Int> allWaterCells, int unitsPerTile)
        {
            _lakesById.Clear();
            _cellToLake.Clear();
            _allLakes.Clear();
            UnitsPerTile = Mathf.Max(1, unitsPerTile);

            HashSet<Vector2Int> unvisited = new HashSet<Vector2Int>(allWaterCells);
            Queue<Vector2Int> queue = new Queue<Vector2Int>();

            while (unvisited.Count > 0)
            {
                Vector2Int seed = default;
                foreach (Vector2Int c in unvisited)
                {
                    seed = c;
                    break;
                }

                // 1. Gom toàn bộ ô nước liên thông 4 hướng thành 1 hồ độc lập
                HashSet<Vector2Int> componentSet = new HashSet<Vector2Int>();
                queue.Clear();
                queue.Enqueue(seed);
                unvisited.Remove(seed);
                componentSet.Add(seed);

                Vector2Int minCell = seed;

                while (queue.Count > 0)
                {
                    Vector2Int cur = queue.Dequeue();
                    if (cur.x < minCell.x || (cur.x == minCell.x && cur.y < minCell.y))
                        minCell = cur;

                    for (int i = 0; i < CardinalDirs.Length; i++)
                    {
                        Vector2Int nxt = cur + CardinalDirs[i];
                        if (unvisited.Remove(nxt))
                        {
                            componentSet.Add(nxt);
                            queue.Enqueue(nxt);
                        }
                    }
                }

                // 2. Tách hồ thành các lớp viền đồng tâm (Ring 0 = ngoài cùng -> Ring M-1 = tâm sâu nhất)
                List<List<Vector2Int>> rings = ComputeConcentricRings(componentSet);
                string lakeId = $"{minCell.x}_{minCell.y}";

                LakeBody lake = new LakeBody(lakeId, rings, UnitsPerTile);
                _allLakes.Add(lake);
                _lakesById[lakeId] = lake;

                for (int r = 0; r < rings.Count; r++)
                {
                    List<Vector2Int> ring = rings[r];
                    for (int i = 0; i < ring.Count; i++)
                        _cellToLake[ring[i]] = lake;
                }
            }
        }

        public bool TryGetLakeAtCell(Vector2Int cell, out LakeBody lake)
        {
            return _cellToLake.TryGetValue(cell, out lake);
        }

        public bool TryGetLakeById(string lakeId, out LakeBody lake)
        {
            if (string.IsNullOrEmpty(lakeId))
            {
                lake = null;
                return false;
            }
            return _lakesById.TryGetValue(lakeId, out lake);
        }

        /// <summary>
        /// Múc nước tại 1 ô thuộc hồ: chỉ khi đủ ngưỡng dung lượng của cả lớp viền ngoài
        /// thì newlyDriedCells mới trả về đồng loạt toàn bộ các ô thuộc lớp viền đó.
        /// </summary>
        public bool TryScoopAtCell(
            Vector2Int cell,
            int requestedUnits,
            List<Vector2Int> newlyDriedCells,
            out LakeBody affectedLake)
        {
            newlyDriedCells?.Clear();

            if (!_cellToLake.TryGetValue(cell, out affectedLake) || affectedLake == null)
                return false;

            if (affectedLake.CurrentUnits <= 0)
                return false;

            int drain = Mathf.Max(1, requestedUnits);
            int nextUnits = Mathf.Max(0, affectedLake.CurrentUnits - drain);

            if (affectedLake.SetUnits(nextUnits, out int prevDryRings, out int newDryRings) && newlyDriedCells != null)
            {
                for (int r = prevDryRings; r < newDryRings; r++)
                    newlyDriedCells.AddRange(affectedLake.DryRings[r]);
            }

            return true;
        }

        /// <summary>
        /// Làm đầy lại 100% mọi hồ sau cơn mưa và trả về toàn bộ các ô thuộc những lớp viền đã cạn cần phục hồi.
        /// </summary>
        public void RefillAllLakes(List<Vector2Int> refilledCells)
        {
            refilledCells?.Clear();

            for (int i = 0; i < _allLakes.Count; i++)
            {
                LakeBody lake = _allLakes[i];
                if (lake.CurrentUnits >= lake.MaxUnits) continue;

                if (lake.SetUnits(lake.MaxUnits, out int prevDryRings, out int newDryRings) && refilledCells != null)
                {
                    for (int r = newDryRings; r < prevDryRings; r++)
                        refilledCells.AddRange(lake.DryRings[r]);
                }
            }
        }

        /// <summary>
        /// Multi-Source BFS Distance Transform từ bờ đất vào trong:
        /// - shoreDepth = 1 -> Ring 0 (tất cả ô rìa tiếp giáp bờ, < 4 ô nước kề).
        /// - shoreDepth = 2 -> Ring 1 (lớp sát bên trong Ring 0) ...
        /// </summary>
        private static List<List<Vector2Int>> ComputeConcentricRings(HashSet<Vector2Int> cells)
        {
            Dictionary<Vector2Int, int> shoreDepth = new Dictionary<Vector2Int, int>(cells.Count);
            Queue<Vector2Int> bfs = new Queue<Vector2Int>();

            // Tìm toàn bộ ô viền ngoài cùng (Ring 0: shoreDepth = 1)
            foreach (Vector2Int c in cells)
            {
                int n4 = 0;
                for (int i = 0; i < CardinalDirs.Length; i++)
                {
                    if (cells.Contains(c + CardinalDirs[i])) n4++;
                }

                if (n4 < 4)
                {
                    shoreDepth[c] = 1;
                    bfs.Enqueue(c);
                }
            }

            // Loang Multi-Source BFS vào sâu trong lõi hồ
            int maxDepth = 1;
            while (bfs.Count > 0)
            {
                Vector2Int cur = bfs.Dequeue();
                int nextDepth = shoreDepth[cur] + 1;

                for (int i = 0; i < CardinalDirs.Length; i++)
                {
                    Vector2Int nxt = cur + CardinalDirs[i];
                    if (cells.Contains(nxt) && !shoreDepth.ContainsKey(nxt))
                    {
                        shoreDepth[nxt] = nextDepth;
                        if (nextDepth > maxDepth) maxDepth = nextDepth;
                        bfs.Enqueue(nxt);
                    }
                }
            }

            List<List<Vector2Int>> rings = new List<List<Vector2Int>>(maxDepth);
            for (int r = 0; r < maxDepth; r++)
                rings.Add(new List<Vector2Int>());

            foreach (var kvp in shoreDepth)
                rings[kvp.Value - 1].Add(kvp.Key);

            return rings;
        }
    }
}