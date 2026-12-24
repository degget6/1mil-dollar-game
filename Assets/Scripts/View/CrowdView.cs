using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // Draws every zombie from baked poses: one instanced call per type, no Animators.
    public class CrowdView
    {
        struct Corpse { public int Type, Kind, Id; public Vector2 Pos, Vel; public float Yaw, Scale, T, Up, Spin; public bool Champ; }
        readonly Sim s; readonly Kind[][] sets; Kind[] draw; GameAssets.Crowd[] c; readonly List<Corpse> dead = new List<Corpse>(); public int Drawn; public float Entrance, EntranceYaw; // 1..0 while the Mayor is presented
        // One kind of people in six calls: near and middle bodies, each whole or see-through, far ones without outline, and shadows. Only whole bodies let the chip skip what they hide.
        class Kind
        {
            readonly Batch[] all; public readonly CrowdClip Move, Run, Attack, Death, Charge, Hold, Summon, Throw, Sweep;
            public Kind(GameAssets.Crowd c)
            {
                Material M(bool solid, bool line) { var m = new Material(c.mat); if (solid) { m.EnableKeyword("_SOLID"); m.SetFloat("_A2C", 0); } if (!line) m.SetShaderPassEnabled("SRPDefaultUnlit", false); return m; }
                int half = Mathf.Min(1, c.mesh.subMeshCount - 1), few = Mathf.Min(2, c.mesh.subMeshCount - 1); var whole = M(true, true); var soft = M(false, true); Batch B(int part, Material m, bool shadow = false) => new Batch(c.mesh, m, "_Anim", "_Look", false, part, shadow);
                all = new[] { B(0, whole), B(half, whole), B(few, M(true, false)), B(0, soft), B(half, soft), B(half, soft), B(half, whole, true) }; CrowdClip Clip(string n) { foreach (var x in c.clips) if (x.name == n) return x; return c.clips[0]; } Move = Clip("Move"); Attack = Clip("Attack"); Death = Clip("Death"); Charge = Clip("Charge"); CrowdClip Own(string n) => System.Array.Find(c.clips, x => x.name == n); Hold = Own("Hold") ?? Own("Freeze"); Summon = Own("Summon"); Throw = Own("Throw"); Sweep = Own("Sweep"); Run = Own("Run") ?? Move;
            }
            public void Add(int lod, in Matrix4x4 at, Vector4 row, Vector4 look) { if (lod == 2) { if (row.z > .5f) row.x = row.y; row.z = 0; } all[look.w == 0 ? lod : lod + 3].Add(at, row, look); }
            public void Shade(in Matrix4x4 at, Vector4 row, Vector4 look) => all[6].Add(at, row, look);
            public void Warm(Matrix4x4 m) { foreach (var b in all) b.Add(m, Vector4.zero, Vector4.one); }
            public void Flush() { foreach (var b in all) b.Flush(); }
        }
        const float Far = 34, ShadowR = 36; // both faded out by the shader before they end
        float press; readonly Plane[] planes = new Plane[6]; Vector3 eye, ahead;
        bool Seen(Vector3 p, float r) { for (int i = 0; i < 5; i++) if (planes[i].GetDistanceToPoint(p) < -r) return false; return true; }
        int Lod(Vector3 p, float tall) { float z = Vector3.Dot(p - eye, ahead); return z > Far ? 2 : z > 9 * tall ? 1 : 0; }
        public CrowdView(Sim sim)
        {
            s = sim; for (int i = 0; i < 3; i++) guards[i] = new Batch(Shapes.Guard(i), GameAssets.I.toon, null, null, true); cone = new Batch(Shapes.Cone(), GameAssets.I.toon, null, null, true); flag = new Batch(Shapes.Flag(), GameAssets.I.toonGlow); sets = System.Array.ConvertAll(GameAssets.I.crowds, k => System.Array.ConvertAll(All(k), x => new Kind(x))); Stage();
        }
        public void Stage() { int i = Mathf.Min(s.Place, sets.Length - 1); draw = sets[i]; twins = GameAssets.I.crowds[i].twins ?? new GameAssets.Twin[0]; c = All(GameAssets.I.crowds[i]); dead.Clear(); Hand = default; Held = 0; thrown.Clear(); tracks = System.Array.ConvertAll(c, Track.Of); } // every level has its own people
        // Some have a second body: half of the walkers of the city, say. Always the same one for the same enemy.
        GameAssets.Twin[] twins; static GameAssets.Crowd[] All(GameAssets.Set s) { var l = new List<GameAssets.Crowd>(s.kinds); if (s.twins != null) foreach (var t in s.twins) l.Add(t.body); return l.ToArray(); }
        int Body(int kind, int id, bool champ)
        {
            if (kind >= draw.Length - twins.Length) return -1; for (int i = 0; i < twins.Length; i++) { var t = twins[i]; if (t.of == kind && (t.champ ? champ : ((id * 7919) >> 3 & 255) < t.share * 256)) return draw.Length - twins.Length + i; } return kind;
        }
        bool Own(int kind) => kind >= draw.Length - twins.Length && twins[kind - draw.Length + twins.Length].champ; // a body only champions wear needs no champion's colour
        internal int Body(in Enemy e) { int b = Body(s.LookOf(e), e.Id, e.Champion || e.Elite); return b < 0 ? e.Type : b; }
        public float Tall(in Enemy e) => c[Body(e)].height;
        // Whoever really gets on runs, whoever is held up by the others walks. Every change of a move takes an eighth of a second, from the pose he stood in.
        struct Gait { public int Id; public CrowdClip Clip; public bool Runs; public float Fast, Since, From, Row; } readonly Gait[] gaits = new Gait[2048]; const float Turnover = .13f;
        CrowdClip Legs(ref Gait g, Kind k, in Enemy e, float dt, ref float t)
        {
            float speed = Mathf.Max(.1f, s.Foe(e).speed); g.Fast = Mathf.Lerp(g.Fast, Mathf.Min(1.5f, e.Vel.magnitude / speed), 1 - Mathf.Exp(-5 * dt)); g.Runs = g.Fast > (g.Runs ? .3f : .5f);
            var m = g.Runs ? k.Run : k.Move; if (m.pace > 0) t *= Mathf.Clamp(speed / (m.pace * e.Scale), .75f, 2.3f); return m;
        }
        // The thing in his hand, until it flies: FxView draws it.
        public Vector3 Hand; public Quaternion HandTurn; public float Held;
        public void Warm(Vector3 at) { foreach (var k in draw) k.Warm(Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * .001f)); foreach (var x in guards) x.Add(Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * .001f)); cone.Add(Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * .001f)); flag.Add(Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * .001f)); }
        // Things in the hands and on the heads. The crowd has no bones, so the way of the head is read once from the baked poses.
        class Track
        {
            public Vector3[] Head; public float Wide = .2f; // the top of the head in every baked row
            public static Track Of(GameAssets.Crowd k)
            {
                var t = new Track(); var src = k.mat.HasProperty("_PosTex") ? k.mat.GetTexture("_PosTex") : null; var v = k.mesh.vertices; float top = 0; foreach (var q in v) top = Mathf.Max(top, q.y);
                var ids = new List<int>(); float l = 9, r = -9; for (int i = 0; i < v.Length; i++) if (v[i].y > top - .16f * top / 1.7f) { ids.Add(i); l = Mathf.Min(l, v[i].x); r = Mathf.Max(r, v[i].x); } t.Wide = Mathf.Clamp((r - l) / 2, .12f, .4f); t.Head = new[] { new Vector3(0, top, 0) }; if (!src) return t;
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear); Graphics.Blit(src, rt); var old = RenderTexture.active; RenderTexture.active = rt; var x = new Texture2D(src.width, src.height, TextureFormat.RGBAFloat, false, true); x.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
                var px = x.GetPixelData<Vector4>(0); int w = src.width; if (((Vector3)px[ids[0]] - v[ids[0]]).sqrMagnitude > .001f) { Debug.LogWarning("baked poses of " + k.id + " could not be read"); Object.Destroy(x); return t; }
                t.Head = new Vector3[src.height]; for (int j = 0; j < src.height; j++) { Vector3 sum = default; float hi = 0; foreach (int i in ids) { Vector3 q = px[j * w + i]; sum += q; hi = Mathf.Max(hi, q.y); } sum /= ids.Count; t.Head[j] = new Vector3(sum.x, hi, sum.z); }
                Object.Destroy(x); return t;
            }
            public Vector3 At(Vector4 row) => Head.Length == 1 ? Head[0] : Vector3.Lerp(Head[(int)row.x], Head[(int)row.y], row.z);
        }
        struct Thrown { public Vector3 Pos, Vel, Axis; public Quaternion Rot; public float T, Size; }
        Track[] tracks; readonly Batch[] guards = new Batch[3]; readonly Batch cone, flag; readonly List<Thrown> thrown = new List<Thrown>(); readonly Dictionary<int, float> bumped = new Dictionary<int, float>(); int City => s.Place < 5 ? Mathf.Min(s.Place, 2) : 0;
        int Bearer(Vector2 at) { int best = -1; float bd = 2; for (int i = 0; i < s.EN; i++) if (s.E[i].Role == 3) { float d = (s.E[i].Pos - at).sqrMagnitude; if (d < bd) { bd = d; best = i; } } return best; }
        public void GuardHit(Vector2 at) { if (bumped.Count > 200) bumped.Clear(); /* those who fell before their shield stopped shaking */ int i = Bearer(at); if (i >= 0) bumped[s.E[i].Id] = 1; }
        public void GuardBreak(Vector2 at) { if (thrown.Count > 12) return; int i = Bearer(at); float size = i < 0 ? 1 : s.E[i].Scale; Vector2 d = (at - s.Pos).normalized; thrown.Add(new Thrown { Pos = new Vector3(at.x, s.Map.Height(at.x, at.y) + 1.1f * size, at.y), Vel = new Vector3(d.x * 5, 5.5f, d.y * 5), Axis = Random.onUnitSphere, Rot = Quaternion.LookRotation(new Vector3(-d.x, 0, -d.y)), Size = size }); }
        void Wear(ref Enemy e, in Matrix4x4 body, Quaternion turn, Track tr, Vector4 row, float dt)
        {
            Vector3 head = tr.At(row), up = new Vector3(head.x, head.y * .55f, head.z); Quaternion bend = turn * Quaternion.FromToRotation(Vector3.up, up); float w = Mathf.Min(tr.Wide, .21f) / .2f * e.Scale; // hats and trays make some heads look wide
            if (e.Role == 2) cone.Add(Matrix4x4.TRS(body.MultiplyPoint3x4(head - up.normalized * (e.Type == 1 ? .18f : .03f)), bend * Quaternion.Euler(16, 0, 0), Vector3.one * w)); else if (e.Role == 1) flag.Add(Matrix4x4.TRS(body.MultiplyPoint3x4(new Vector3(head.x, Mathf.Min(head.y, 1.7f), head.z)), bend * Quaternion.Euler(-8 + 5 * Mathf.Sin(e.Anim * 11), 6 * Mathf.Sin(e.Anim * 7), 0), Vector3.one * e.Scale * .75f));
            if (e.Role != 3 || e.Guard <= 0) return; float k = 0; if (bumped.TryGetValue(e.Id, out k)) { if (k > 0) bumped[e.Id] = k - dt * 6; else bumped.Remove(e.Id); k = Mathf.Max(0, k); }
            guards[City].Add(body * Matrix4x4.TRS(new Vector3(head.x * .4f, head.y * .54f, head.z * .4f + .52f - .16f * k), Quaternion.Euler(-14 * k, 0, 5 * Mathf.Sin(e.Anim * 6) + 9 * k), Vector3.one));
        }
        static Vector4 Row(CrowdClip k, float t, float flash)
        {
            if (k.frames < 2) return new Vector4(k.start, k.start, 0, flash);
            float f = k.loop ? Mathf.Repeat(t / k.length, 1) * (k.frames - 1) : Mathf.Clamp01(t / k.length) * (k.frames - 1); int a = Mathf.Min((int)f, k.frames - 2);
            return new Vector4(k.start + a, k.start + a + 1, f - a, flash);
        }
        // push: how hard the last blow was. The body flies along it, hops, slides and does not go through walls.
        public void Died(Event e, Vector2 push) { if (dead.Count < 90) { float m = Mathf.Min(push.magnitude, 9), h = e.N == 4 ? 0 : e.N == 2 ? .35f : 1; dead.Add(new Corpse { Type = e.N, Kind = e.K, Id = e.Id, Pos = e.A, Yaw = e.V, Scale = e.B.x, Champ = e.B.y > 0, Vel = m > .1f ? push / push.magnitude * (1.5f + m * 1.15f) * h : default, Up = (.8f + m * .42f) * h, Spin = Random.Range(-1f, 1f) * m * 45 * h }); } }
        static float Hop(ref Corpse d) { float air = d.Up / 9; return d.T < air * 2 ? d.Up * d.T - 4.5f * d.T * d.T : 0; }

        public static double Ms; // what the last Draw cost
        public void Draw(float dt, Camera cam) { long t = System.Diagnostics.Stopwatch.GetTimestamp(); DrawAll(dt, cam); Ms = Since(t); }
        public static double Since(long t) => (System.Diagnostics.Stopwatch.GetTimestamp() - t) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        void DrawAll(float dt, Camera cam)
        {
            Vector3 cp = cam.transform.position, cf = cam.transform.forward; Drawn = 0; eye = cp; ahead = cf; GeometryUtility.CalculateFrustumPlanes(cam, planes); if (Probe.NoCrowd) return; Vector3 heroAt = new Vector3(s.Pos.x, 1.1f, s.Pos.y) - cp; float heroD = heroAt.magnitude; heroAt /= Mathf.Max(heroD, .01f);
            int close = 0; for (int i = 0; i < s.EN; i++) if ((s.E[i].Pos - s.Pos).sqrMagnitude < 20) close++; press = Mathf.Lerp(press, Mathf.InverseLerp(18, 45, close), 1 - Mathf.Exp(-3 * dt)); // in a crush the glass window around her grows
            Held = 0;
            for (int i = 0; i < s.EN; i++)
            {
                ref var e = ref s.E[i]; int kind = Body(e); float tall = c[kind].height * e.Scale; Vector3 p = new Vector3(e.Pos.x, 0, e.Pos.y), centre = new Vector3(p.x, tall * .5f, p.z); bool seen = Seen(centre, tall * .8f + (e.Lift > 0 ? 1 : 0)), shade = (e.Pos - s.Pos).sqrMagnitude < ShadowR * ShadowR && (seen || Seen(centre, tall * 2.4f)); // a shadow reaches into the picture from outside
                if (!seen && !shade) continue; p.y = s.Map.Height(p.x, p.z); var k = draw[kind];
                float t = e.Anim * (e.Type == 4 || e.Champion ? 0.9f : 1); bool boss = e.Type == 4, asleep = boss && e.Mode < 0;
                ref var gait = ref gaits[e.Id & 2047]; if (gait.Id != e.Id) gait = new Gait { Id = e.Id, Runs = e.Vel.sqrMagnitude > 1, Fast = e.Vel.sqrMagnitude > 1 ? 1 : 0, Since = 1 };
                var kc = k.Move; if (e.Role == Sim.Leaper && e.Mode > 0) { kc = k.Attack; t = Sim.LeapPose(e) * kc.length; } else if (boss && e.Mode == 3) kc = k.Charge; else if (e.Atk > 0 || (boss && e.Mode >= 4)) { kc = k.Attack; t = (boss && e.Mode >= 4 ? e.ModeT * 0.6f : e.Atk) / s.Foe(e).attack * kc.length; if (boss && e.Mode >= 6) { kc = (e.Mode == 6 ? k.Throw : k.Sweep) ?? k.Attack; t = e.ModeT / (e.Mode == 6 ? Sim.ThrowLen : Sim.SweepLen) * kc.length; } else if (boss && e.Mode >= 4 && k.Summon != null) { kc = k.Summon; t = e.ModeT / 1.3f * kc.length; } } else if (e.Mode == 1 && k.Hold != null && (e.Role == Sim.Mime || e.Role == Sim.Doll)) { kc = k.Hold; if (e.Role == Sim.Mime) t = e.ModeT; }
                if (kc == k.Move && !asleep) kc = Legs(ref gait, k, e, dt, ref t);
                if (asleep) { kc = k.Attack; t = kc.length * (.69f + .025f * Mathf.Sin(Time.time * 1.2f)); } // dozes on his feet, bowed over his cane, and nods a little
                if (boss && Entrance > 0) { kc = k.Attack; t = Mathf.Clamp01((1 - Entrance) * 1.5f - .25f) * kc.length * .55f; }
                Vector4 look = Tint(e.Id, e.Champion && !Own(kind)); if (asleep) look = Vector4.Scale(look, new Vector4(.6f, .64f, .82f, 1)); if (e.Burn > 0) { float w = .85f + .25f * Mathf.Sin(Time.time * 17 + e.Id); look = Vector4.Scale(look, new Vector4(1.75f * w, 1.05f * w, .55f, 1)); } if (e.Stun > 0) look = Vector4.Scale(look, new Vector4(.7f, 1.15f, 1.6f, 1)); if (e.Lift > 0) p.y += Mathf.Min(1, e.Lift * 3) * (.75f + .15f * Mathf.Sin(Time.time * 4 + e.Id)); Vector3 mid = p + Vector3.up * Mathf.Min(tall * .55f, cp.y) - cp; float along = Vector3.Dot(mid, heroAt), off = (mid - heroAt * Mathf.Clamp(along, 0, heroD)).magnitude, wide = tall * .3f + .25f; if (e.Type == 2) { Vector3 top = mid + Vector3.up * tall * .5f; off = Mathf.Min(off, (top - heroAt * Mathf.Clamp(Vector3.Dot(top, heroAt), 0, heroD)).magnitude); } /* brutes lift barrels over their heads */ // whoever stands between the lens and her turns to glass
                float near = boss ? Mathf.InverseLerp(wide + 2.1f, wide + .9f, mid.magnitude) : Mathf.InverseLerp(wide * 3 + (e.Type == 2 ? 2.4f : 1), wide * 3 - (e.Type == 2 ? -.6f : .4f), mid.magnitude) * Mathf.InverseLerp(heroD + .3f, heroD - .8f, along); // the bigger the body, the earlier it clears the lens
                float hide = Entrance > 0 ? 0 : Mathf.Max(Mathf.InverseLerp(wide * (1 + .7f * press), wide * (.55f + .6f * press), off) * Mathf.InverseLerp(heroD - .5f, heroD - 1.3f, along) * (boss ? .72f : .78f), near); if (Entrance > 0 && !boss && (mid.magnitude < 8 || s.BossIndex >= 0 && (e.Pos - s.E[s.BossIndex].Pos).sqrMagnitude < 9)) continue; if (hide > .97f && !boss) continue; look.w = -Mathf.Min(hide, boss ? .8f : 1);
                if (e.Role == 2) look = Vector4.Scale(look, new Vector4(1.35f, .8f, .6f, 1)); else if (e.Role == 1) look = Vector4.Scale(look, new Vector4(1.05f, .75f, 1.4f, 1)); float hit = e.Flash * e.Flash, bend = Mathf.Min(e.Push.magnitude * 5, 26); var turn = Quaternion.Euler(0, e.Yaw + (boss && e.Mode == 7 ? 360 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, .78f, e.ModeT / Sim.SweepLen)) : 0), 0); if (bend > 1) turn = Quaternion.AngleAxis(bend, new Vector3(e.Push.y, 0, -e.Push.x)) * turn; if (boss && Entrance > 0) turn = Quaternion.Euler(0, EntranceYaw, 0); if (asleep) turn *= Quaternion.Euler(5 + 2 * Mathf.Sin(Time.time * 1.2f), 0, 0); if (e.Role == 2) turn *= Quaternion.Euler(e.Mode == 1 ? -14 : e.Mode == 2 ? 24 : e.Mode == 3 ? 30 : 9, 0, 0); // leans back before the rush, dives into it, then pants bent over
                var at = Matrix4x4.TRS(p, turn, Vector3.one * (e.Scale * (1 + hit * (boss ? .015f : .06f)))); var row = Row(kc, t, hit * (boss ? .3f : e.Type == 2 ? .6f : .9f));
                if (gait.Clip != kc) { gait.From = gait.Clip == null ? row.x : gait.Row; gait.Since = gait.Clip == null ? 1 : 0; gait.Clip = kc; } gait.Since += dt; if (gait.Since < Turnover) row = new Vector4(gait.From, row.z > .5f ? row.y : row.x, gait.Since / Turnover, row.w); else gait.Row = row.z > .5f ? row.y : row.x;
                if (boss && e.Mode == 6 && !e.Struck && kc.hand != null && kc.hand.Length > 1) { float f = Mathf.Clamp01(t / kc.length) * (kc.hand.Length - 1); int n = Mathf.Min((int)f, kc.hand.Length - 2); Hand = at.MultiplyPoint3x4(Vector3.Lerp(kc.hand[n], kc.hand[n + 1], f - n)); HandTurn = turn; Held = Mathf.Clamp01((e.ModeT - .17f) / .17f); }
                if (shade) k.Shade(at, row, look); if (!seen) continue; k.Add(boss ? 0 : Lod(centre, tall), at, row, look); Drawn++; if (e.Role is > 0 and < 4 && hide < (e.Role == 3 ? .1f : .5f)) Wear(ref e, at, turn, tracks[kind], row, dt);
            }
            for (int i = dead.Count - 1; i >= 0; i--)
            {
                var d = dead[i]; d.T += dt; int kind = Body(d.Kind, d.Id, d.Champ || d.Type == 2 && d.Scale > 1.2f); /* an elite is known only by his size */ if (kind < 0) kind = d.Type; var k = draw[kind]; var kc = k.Death; float hold = kc.length + 0.25f, fade = d.Type == 4 ? 2.5f : 0.7f;
                if (d.T > hold + fade) { dead[i] = dead[dead.Count - 1]; dead.RemoveAt(dead.Count - 1); continue; }
                d.Vel *= Mathf.Exp(-(d.T < d.Up / 4.5f ? 1.5f : 7) * dt); s.Map.Move(ref d.Pos, d.Vel * dt, .3f); d.Yaw += d.Spin * dt * Mathf.Exp(-3 * d.T); dead[i] = d; Vector4 look = Tint(i, d.Champ && !Own(kind)); look.w = Mathf.Clamp01((d.T - hold) / fade);
                float big = c[kind].height * d.Scale; Vector3 mid = new Vector3(d.Pos.x, big * .3f, d.Pos.y); bool seen = Seen(mid, big), shade = (d.Pos - s.Pos).sqrMagnitude < ShadowR * ShadowR && (seen || Seen(mid, big * 2.4f)); if (!seen && !shade) continue;
                var at = Matrix4x4.TRS(new Vector3(d.Pos.x, s.Map.Height(d.Pos.x, d.Pos.y) + Hop(ref d), d.Pos.y), Quaternion.Euler(0, d.Yaw, 0), Vector3.one * d.Scale); var row = Row(kc, d.T, Mathf.Clamp01(1 - d.T * 12)); if (shade) k.Shade(at, row, look); if (seen) k.Add(d.Type == 4 ? 0 : Lod(mid, big), at, row, look);
            }
            for (int i = thrown.Count - 1; i >= 0; i--)
            {
                var d = thrown[i]; d.T += dt; if (d.T > 1.1f) { thrown.RemoveAt(i); continue; } d.Vel.y -= 16 * dt; d.Pos += d.Vel * dt; float low = s.Map.Height(d.Pos.x, d.Pos.z) + .12f; if (d.Pos.y < low) { d.Pos.y = low; d.Vel = new Vector3(d.Vel.x * .5f, -d.Vel.y * .35f, d.Vel.z * .5f); } d.Rot = Quaternion.AngleAxis(420 * dt * Mathf.Clamp01(d.Vel.magnitude / 6), d.Axis) * d.Rot; thrown[i] = d;
                guards[City].Add(Matrix4x4.TRS(d.Pos, d.Rot, Vector3.one * d.Size * Mathf.Clamp01((1.1f - d.T) * 4)));
            }
            foreach (var b in draw) b.Flush(); foreach (var b in guards) b.Flush(); cone.Flush(); flag.Flush();
        }
        static Vector4 Tint(int id, bool champ)
        {
            if (champ) return new Vector4(1.5f, 0.85f, 0.65f, 0);
            float a = ((id * 73) % 17) / 17f, b = ((id * 41) % 13) / 13f; return new Vector4(0.86f + a * 0.28f, 0.88f + b * 0.24f, 0.86f + (1 - a) * 0.28f, 0);
        }
    }
}
