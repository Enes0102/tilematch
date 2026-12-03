using System.Collections.Generic;
using Game.Board;

namespace Game.Level
{
    public static class LevelSolver
    {
        public static bool TrySolve(IReadOnlyList<TilePlacement> placements, int trayCapacity, int nodeLimit, out List<int> order, out int peakTray)
        {
            var search = new Search(placements, trayCapacity, nodeLimit);
            var ok = search.Run();
            order = search.Order;
            peakTray = search.Peak;
            return ok;
        }

        private sealed class Search
        {
            private readonly int n;
            private readonly int capacity;
            private readonly int nodeLimit;
            private readonly int[] types;
            private readonly int[][] blockers;
            private readonly int[][] iceNeighbors;
            private readonly bool[] removed;
            private readonly int[] trayCount;
            private readonly HashSet<ulong> failed = new HashSet<ulong>();
            private readonly List<int> path = new List<int>();
            private int nodes;
            private int trayTotal;

            public Search(IReadOnlyList<TilePlacement> placements, int capacity, int nodeLimit)
            {
                n = placements.Count;
                this.capacity = capacity;
                this.nodeLimit = nodeLimit;
                types = new int[n];
                var maxType = 0;
                for (var i = 0; i < n; i++)
                {
                    types[i] = placements[i].typeIndex;
                    if (types[i] > maxType)
                    {
                        maxType = types[i];
                    }
                }

                trayCount = new int[maxType + 1];
                removed = new bool[n];
                blockers = new int[n][];
                iceNeighbors = new int[n][];
                for (var i = 0; i < n; i++)
                {
                    if (placements[i].kind == TileKind.Ice)
                    {
                        var near = new List<int>();
                        for (var j = 0; j < n; j++)
                        {
                            if (j != i && BoardModel.AreIceNeighbors(placements[i].position, placements[i].layer, placements[j].position, placements[j].layer))
                            {
                                near.Add(j);
                            }
                        }

                        iceNeighbors[i] = near.ToArray();
                    }

                    var list = new List<int>();
                    for (var j = 0; j < n; j++)
                    {
                        if (placements[j].layer > placements[i].layer && BoardModel.OverlapRatio(placements[i].position, placements[j].position) > BoardModel.DefaultOverlapThreshold)
                        {
                            list.Add(j);
                        }
                    }

                    blockers[i] = list.ToArray();
                }
            }

            public List<int> Order { get; private set; }
            public int Peak { get; private set; }

            public bool Run()
            {
                var ok = Dfs(0);
                Order = ok ? new List<int>(path) : null;
                if (ok)
                {
                    var counts = new int[trayCount.Length];
                    var total = 0;
                    foreach (var id in path)
                    {
                        var t = types[id];
                        counts[t]++;
                        total++;
                        if (counts[t] == 3)
                        {
                            counts[t] = 0;
                            total -= 3;
                        }

                        if (total > Peak)
                        {
                            Peak = total;
                        }
                    }
                }

                return ok;
            }

            private bool IsOpen(int i)
            {
                if (removed[i])
                {
                    return false;
                }

                var b = blockers[i];
                for (var k = 0; k < b.Length; k++)
                {
                    if (!removed[b[k]])
                    {
                        return false;
                    }
                }

                // Ice is open once any neighbour is gone (a tile with no neighbours is never frozen).
                var ice = iceNeighbors[i];
                if (ice != null && ice.Length > 0)
                {
                    for (var k = 0; k < ice.Length; k++)
                    {
                        if (removed[ice[k]])
                        {
                            return true;
                        }
                    }

                    return false;
                }

                return true;
            }

            private ulong Key()
            {
                var h = 14695981039346656037UL;
                for (var i = 0; i < n; i++)
                {
                    h ^= removed[i] ? 1UL : 0UL;
                    h *= 1099511628211UL;
                }

                return h;
            }

            private bool Dfs(int done)
            {
                if (done == n)
                {
                    return true;
                }

                if (++nodes > nodeLimit)
                {
                    return false;
                }

                var key = Key();
                if (failed.Contains(key))
                {
                    return false;
                }

                for (var priority = 2; priority >= 0; priority--)
                {
                    for (var i = 0; i < n; i++)
                    {
                        if (!IsOpen(i) || trayCount[types[i]] != priority)
                        {
                            continue;
                        }

                        var t = types[i];
                        var completes = trayCount[t] == 2;
                        var newTotal = completes ? trayTotal - 2 : trayTotal + 1;
                        if (newTotal > capacity)
                        {
                            continue;
                        }

                        removed[i] = true;
                        var savedTotal = trayTotal;
                        trayTotal = newTotal;
                        trayCount[t] = completes ? 0 : trayCount[t] + 1;
                        path.Add(i);
                        if (Dfs(done + 1))
                        {
                            return true;
                        }

                        path.RemoveAt(path.Count - 1);
                        trayCount[t] = completes ? 2 : trayCount[t] - 1;
                        trayTotal = savedTotal;
                        removed[i] = false;
                        if (nodes > nodeLimit)
                        {
                            return false;
                        }
                    }
                }

                failed.Add(key);
                return false;
            }
        }
    }
}
