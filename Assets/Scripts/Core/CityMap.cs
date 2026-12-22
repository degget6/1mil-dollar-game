using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Night
{
    // Top-down grid of the city. The whole game (movement, crowds, camera, balance simulation) uses it instead of physics.
    public class CityMap
    {
        public const byte Blocked = 1, Tall = 2, Raised = 4; // cannot walk / also blocks the camera / kerb height
        public const float Cell = 0.5f, KerbHeight = 0.12f;
        public int W, H;
        public Vector2 Origin;                 // world XZ of the corner of cell 0,0
        public byte[] Flags;
        public Vector2 Spawn;                  // hero start
        public List<Vector2> Places = new List<Vector2>(); // reachable delivery spots spread over the map
        public struct Shop { public Vector2 Pos; public float Yaw; public Vector2 Keeper; } // where the customer stands, which way she faces, where the shopkeeper stands
        public List<Shop> Shops = new List<Shop>(); // all of them sell the whole circle; empty in files made before the shops
        public List<(int cell, byte flags)> Bare = new List<(int, byte)>(); // cells that differ when the shop houses are gone; empty in files made before version 4
        // The city without shops: the ground under the houses is a street again.
        public void DropShops() { foreach (var (c, f) in Bare) Flags[c] = f; Bare.Clear(); Shops.Clear(); }
        public Shop Door; public Vector2 DoorPos => Door.Pos == default ? Spawn : Door.Pos; // to the next level: Pos = where the hero stands to enter, she faces it along Yaw; Yaw and Pos are 0 in files made before the door

        public CityMap(int w, int h, Vector2 origin) { W = w; H = h; Origin = origin; Flags = new byte[w * h]; }

        public byte At(float x, float z)
        {
            int i = Mathf.FloorToInt((x - Origin.x) / Cell), j = Mathf.FloorToInt((z - Origin.y) / Cell);
            return i < 0 || j < 0 || i >= W || j >= H ? (byte)(Blocked | Tall) : Flags[j * W + i];
        }

        public float Height(float x, float z)
        {
            const float r = 0.25f;
            int n = ((At(x - r, z) & Raised) + (At(x + r, z) & Raised) + (At(x, z - r) & Raised) + (At(x, z + r) & Raised)) / Raised;
            return n * 0.25f * KerbHeight;
        }

        // Push a circle out of blocked cells (or only tall ones, for a hero in the air). Returns true if it touched something.
        public bool Resolve(ref Vector2 p, float r, byte flag = Blocked)
        {
            bool hit = false;
            for (int pass = 0; pass < 2; pass++)
            {
                int i0 = Mathf.FloorToInt((p.x - r - Origin.x) / Cell), i1 = Mathf.FloorToInt((p.x + r - Origin.x) / Cell);
                int j0 = Mathf.FloorToInt((p.y - r - Origin.y) / Cell), j1 = Mathf.FloorToInt((p.y + r - Origin.y) / Cell);
                float best = 0; Vector2 push = default;
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        if (i >= 0 && j >= 0 && i < W && j < H && (Flags[j * W + i] & flag) == 0) continue;
                        float x0 = Origin.x + i * Cell, z0 = Origin.y + j * Cell;
                        float cx = Mathf.Clamp(p.x, x0, x0 + Cell), cz = Mathf.Clamp(p.y, z0, z0 + Cell);
                        float dx = p.x - cx, dz = p.y - cz, d2 = dx * dx + dz * dz;
                        if (d2 >= r * r) continue;
                        if (d2 > 1e-8f)
                        {
                            float d = Mathf.Sqrt(d2), pen = r - d;
                            if (pen > best) { best = pen; push = new Vector2(dx / d * pen, dz / d * pen); }
                        }
                        else
                        {   // centre is inside a wall: leave through the nearest side of the cell
                            float l = p.x - x0, rr = x0 + Cell - p.x, b = p.y - z0, t = z0 + Cell - p.y, m = Mathf.Min(Mathf.Min(l, rr), Mathf.Min(b, t));
                            best = r + m;
                            push = m == l ? new Vector2(-best, 0) : m == rr ? new Vector2(best, 0) : m == b ? new Vector2(0, -best) : new Vector2(0, best);
                        }
                    }
                if (best <= 0) break;
                p += push; hit = true;
            }
            return hit;
        }

        public bool Free(Vector2 p, byte flag = Blocked) => (At(p.x, p.y) & flag) == 0;
        // Walk by d in steps shorter than a wall is thick, so no speed can carry a body through. Returns true if it touched something.
        public bool Move(ref Vector2 p, Vector2 d, float r, byte flag = Blocked)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(d.magnitude / 0.25f), 1, 40); bool hit = false; d /= n;
            for (int k = 0; k < n; k++) { Vector2 old = p; p += d; hit |= Resolve(ref p, r, flag); if (!Free(p, flag) && Free(old, flag)) { p = old; return true; } }
            return hit;
        }

        // Can a body of this size fly straight from a to b?
        public bool Line(Vector2 a, Vector2 b, float r, byte flag) { Move(ref a, b - a, r, flag); return (a - b).sqrMagnitude < 0.02f; }

        // Distance along dir until a cell with the flag, up to max.
        public float Ray(Vector2 from, Vector2 dir, float max, byte flag)
        {
            for (float t = 0; t < max; t += 0.2f)
                if ((At(from.x + dir.x * t, from.y + dir.y * t) & flag) != 0) return t;
            return max;
        }

        // For the generator: mark every cell whose centre is in the rotated rectangle. angle in degrees around Y.
        public void Stamp(Vector2 c, Vector2 size, float angle, byte set, byte clear = 0)
        {
            float a = angle * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a), rad = size.magnitude / 2 + Cell;
            int i0 = Mathf.Max(0, Mathf.FloorToInt((c.x - rad - Origin.x) / Cell)), i1 = Mathf.Min(W - 1, Mathf.FloorToInt((c.x + rad - Origin.x) / Cell));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((c.y - rad - Origin.y) / Cell)), j1 = Mathf.Min(H - 1, Mathf.FloorToInt((c.y + rad - Origin.y) / Cell));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float dx = Origin.x + (i + 0.5f) * Cell - c.x, dz = Origin.y + (j + 0.5f) * Cell - c.y;
                    float lx = dx * ca - dz * sa, lz = dx * sa + dz * ca;
                    if (Mathf.Abs(lx) <= size.x / 2 && Mathf.Abs(lz) <= size.y / 2) Flags[j * W + i] = (byte)((Flags[j * W + i] & ~clear) | set);
                }
        }

        public byte[] Save()
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms);
            w.Write(W); w.Write(H); w.Write(Origin.x); w.Write(Origin.y); w.Write(Spawn.x); w.Write(Spawn.y);
            w.Write(Places.Count); foreach (var p in Places) { w.Write(p.x); w.Write(p.y); }
            w.Write(Flags); w.Write(4); // version, after the old fields: files without it have no shops
            w.Write(Shops.Count); foreach (var s in Shops) { w.Write(s.Pos.x); w.Write(s.Pos.y); w.Write(s.Yaw); w.Write(s.Keeper.x); w.Write(s.Keeper.y); }
            w.Write(Door.Pos.x); w.Write(Door.Pos.y); w.Write(Door.Yaw);
            w.Write(Bare.Count); foreach (var (c, f) in Bare) { w.Write(c); w.Write(f); }
            return ms.ToArray();
        }
        public static CityMap Load(byte[] data)
        {
            var r = new BinaryReader(new MemoryStream(data));
            var m = new CityMap(r.ReadInt32(), r.ReadInt32(), new Vector2(r.ReadSingle(), r.ReadSingle())) { Spawn = new Vector2(r.ReadSingle(), r.ReadSingle()) };
            for (int n = r.ReadInt32(); n > 0; n--) m.Places.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
            m.Flags = r.ReadBytes(m.W * m.H);
            int version = r.BaseStream.Position < r.BaseStream.Length ? r.ReadInt32() : 1;
            if (version >= 2) for (int n = r.ReadInt32(); n > 0; n--) m.Shops.Add(new Shop { Pos = new Vector2(r.ReadSingle(), r.ReadSingle()), Yaw = r.ReadSingle(), Keeper = new Vector2(r.ReadSingle(), r.ReadSingle()) });
            if (version >= 3) m.Door = new Shop { Pos = new Vector2(r.ReadSingle(), r.ReadSingle()), Yaw = r.ReadSingle() };
            if (version >= 4) for (int n = r.ReadInt32(); n > 0; n--) m.Bare.Add((r.ReadInt32(), r.ReadByte()));
            return m;
        }
    }
}
