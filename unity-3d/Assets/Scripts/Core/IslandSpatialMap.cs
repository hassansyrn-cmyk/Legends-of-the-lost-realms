using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostRealms {
 // Single-pass O(1) cached spatial deck lookup eliminating redundant raycast churn during chapter layout.
 public static class IslandSpatialMap {
  public const float CellSize = 0.25f;

  struct CellSample {
   public bool Hit;
   public float LocalY;
  }

  sealed class IslandDeckGrid {
   public readonly Dictionary<long, CellSample> Cells = new Dictionary<long, CellSample>(512);
  }

  static readonly Dictionary<Transform, IslandDeckGrid> islands = new Dictionary<Transform, IslandDeckGrid>();
  public static int CacheHits { get; private set; }
  public static int CacheMisses { get; private set; }
  public static int SampleCount => CacheHits + CacheMisses;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  public static void Clear() {
   islands.Clear();
   CacheHits = 0;
   CacheMisses = 0;
  }

  static long KeyFor(int gx, int gz) => (((long)gx) << 32) | (uint)gz;

  public static bool TryGetDeckY(Transform island, float localX, float localZ, Func<float, float, (bool hit, float y)> sampler, out float localY) {
   if (!island || sampler == null) { localY = 0f; return false; }
   if (!islands.TryGetValue(island, out var grid)) {
    grid = new IslandDeckGrid();
    islands[island] = grid;
   }
   int gx = Mathf.RoundToInt(localX / CellSize);
   int gz = Mathf.RoundToInt(localZ / CellSize);
   long key = KeyFor(gx, gz);
   if (grid.Cells.TryGetValue(key, out var cached)) {
    CacheHits++;
    localY = cached.LocalY;
    return cached.Hit;
   }
   CacheMisses++;
   var (hit, y) = sampler(gx * CellSize, gz * CellSize);
   grid.Cells[key] = new CellSample { Hit = hit, LocalY = y };
   localY = y;
   return hit;
  }
 }
}
