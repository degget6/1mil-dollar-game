using UnityEngine;

namespace Night
{
    // Orbit camera behind the hero. Walls are read from the city grid, so it never needs physics.
    public class CameraRig
    {
        public readonly Camera Cam; readonly Sim s; public float Yaw, Pitch = 17, Shake, Kick; float dist = 7, seed, lift, steep = 66, boss, crowd, looked; Vector3 focus; public static float Sens = 1; public static int Tremor = 2; static float Calm => Tremor == 2 ? 1 : Tremor * .4f; /* the setting: 2 on, 1 weak, 0 off */ float tired, rise, dip = 9, dipBy; public void Land(float v) { dip = 0; dipBy = Mathf.Clamp(v * .011f, .05f, .17f); }
        public const float IntroLength = 3.2f; public float IntroT; Vector2 star; // the Mayor's entrance
        public CameraRig(Camera c, Sim sim) { Cam = c; s = sim; focus = Focus(); }
        Vector3 Focus() => new Vector3(s.Pos.x, 1.75f, s.Pos.y);
        public void Look(Vector2 d) { Yaw += d.x * Sens; Pitch = Mathf.Clamp(Pitch - d.y * Sens, -4, 52); if (d.sqrMagnitude > .02f) looked = 1; }
        public void Update(float dt)
        {
            if (s.Phase == Phase.Shop) { Counter(dt); return; } shopT = 0;
            if (IntroT > 0) { Intro(dt); return; }
            // The Mayor is five metres tall: step back, look from above, slowly turn so that both stay in the picture unless the player is looking around.
            bool fight = s.BossIndex >= 0; Vector2 to = fight ? s.E[s.BossIndex].Pos - s.Pos : default; float away = to.magnitude; looked = Mathf.MoveTowards(looked, 0, dt * .8f); boss = Mathf.MoveTowards(boss, fight ? Mathf.InverseLerp(30, 18, away) : 0, dt * .9f);
            if (fight && away > .5f) { float off = Mathf.DeltaAngle(Yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg), over = Mathf.Abs(off) - 38; if (over > 0) Yaw += Mathf.Sign(off) * Mathf.Min(over * 2.2f, 130) * boss * (1 - looked) * dt; }
            int near = 0; for (int i = 0; i < s.EN; i++) if ((s.E[i].Pos - s.Pos).sqrMagnitude < 90) near++; crowd = Mathf.Lerp(crowd, Mathf.InverseLerp(8, 45, near), 1 - Mathf.Exp(-.8f * dt));
            Vector3 aim = Focus(); if (fight) { Vector2 k = Vector2.ClampMagnitude(to * .22f, 2.2f) * boss; aim += new Vector3(k.x, .5f * boss, k.y); }
            focus = Vector3.Lerp(focus, aim, 1 - Mathf.Exp(-(boss > .1f ? 8 : 16) * dt)); if ((focus - aim).sqrMagnitude > 60) focus = aim;
            float pitch = Mathf.Min(52, Pitch + 5 * crowd * (1 - boss) + 5 * boss), ya = Yaw * Mathf.Deg2Rad, room = s.Map.Ray(new Vector2(focus.x, focus.z), new Vector2(-Mathf.Sin(ya), -Mathf.Cos(ya)), 6, CityMap.Tall); // little room behind her: look from above instead of from her shoulder
            lift = Mathf.Lerp(lift, Mathf.Clamp01((5 - room) / 3.8f), 1 - Mathf.Exp(-8 * dt)); steep = Mathf.Lerp(steep, Mathf.Clamp(Mathf.Acos(Mathf.Clamp01((room - .45f) / 5)) * Mathf.Rad2Deg, 66, 82), 1 - Mathf.Exp(-8 * dt)); rise = Mathf.Lerp(rise, s.Air * (s.Lv.leap > 0 ? .85f : .38f), 1 - Mathf.Exp(-7 * dt)); dip += dt / .26f; var rot = Quaternion.Euler(Mathf.Lerp(pitch, Mathf.Max(pitch, steep), lift), Yaw, 0); Vector3 back = rot * Vector3.back; Vector2 flat = new Vector2(back.x, back.z); float fl = flat.magnitude, want = 6.1f + pitch * .035f + 1.1f * crowd * (1 - boss) + 2.3f * boss;
            Vector3 side = rot * Vector3.right * .55f; Vector2 f2 = new Vector2(focus.x, focus.z);
            if (fl > .05f)
            {
                // never closer than 3.4 m: walls are one-sided, so for a moment inside one the camera still sees out
                float free = Mathf.Min(s.Map.Ray(f2, flat / fl, want * fl + .6f, CityMap.Tall), s.Map.Ray(f2 + new Vector2(side.x, side.z), flat / fl, want * fl + .6f, CityMap.Tall)) - .45f; want = Mathf.Clamp(free / fl, 3.4f, want);
            }
            dist = want < dist ? Mathf.Lerp(dist, want, 1 - Mathf.Exp(-25 * dt)) : Mathf.Lerp(dist, want, 1 - Mathf.Exp(-4 * dt));
            // follows a jump late and only a third of the way, so her height is seen; a small nod when she lands
            Vector3 p = focus + back * dist + side * Mathf.Clamp01(dist / 4); p.y = Mathf.Max(.35f, p.y + rise - (dip < 1 ? dipBy * Calm * Mathf.Sin(Mathf.PI * Mathf.Sqrt(dip)) : 0)); Kick = Mathf.Lerp(Kick, 0, 1 - Mathf.Exp(-7 * dt)); Put(p, rot, 60 + Kick * 9 * Calm, dt);
        }
        void Put(Vector3 p, Quaternion rot, float fov, float dt)
        {
            seed += dt * 27; tired = Mathf.Lerp(tired, Shake > .1f ? 1 : 0, 1 - Mathf.Exp(-.6f * dt)); Shake = Mathf.MoveTowards(Shake, 0, dt * (Shake * 7 + .4f)); float k = Shake * Shake * Calm; Vector3 n = new Vector3(Mathf.PerlinNoise(seed, 0) - .5f, Mathf.PerlinNoise(0, seed) - .5f, Mathf.PerlinNoise(seed, seed) - .5f);
            Cam.transform.SetPositionAndRotation(p + rot * new Vector3(n.x, n.y, 0) * k * 1.2f, rot * Quaternion.Euler(n.y * k * 9, n.x * k * 9, n.z * k * 8)); Cam.fieldOfView = fov;
        }
        // At the counter: the keeper stands on the left, the shelf with upgrades covers the right side.
        float shopT;
        void Counter(float dt)
        {
            shopT += dt; var shop = s.Map.Shops[s.ShopIndex]; Vector2 d = shop.Keeper - shop.Pos; if (d.sqrMagnitude < .1f) d = Vector2.up; d.Normalize(); Vector2 side = new Vector2(d.y, -d.x), eye = shop.Keeper - d * 2.5f + side * (1.12f + .06f * Mathf.Sin(shopT * .6f)); float h = s.Map.Height(shop.Pos.x, shop.Pos.y);
            Vector3 p = new Vector3(eye.x, h + 1.62f, eye.y), at = new Vector3(shop.Keeper.x + side.x * 1.12f, h + 1.42f, shop.Keeper.y + side.y * 1.12f); Put(p, Quaternion.LookRotation(at - p), 46, 0); focus = Focus();
        }
        public void StartIntro() { if (s.BossIndex < 0) return; IntroT = IntroLength; star = s.E[s.BossIndex].Pos; Shake = 0; }
        // Low in front of him, slowly rising past his face, then cut back to the player who already looks his way.
        void Intro(float dt)
        {
            IntroT -= dt; float k = 1 - Mathf.Clamp01(IntroT / IntroLength); Vector2 d = (s.Pos - star).normalized; float best = -1, face = 0;
            for (int i = 0; i < 12; i++) { float a = Mathf.Atan2(d.x, d.y) + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .5f, r = s.Map.Ray(star, new Vector2(Mathf.Sin(a), Mathf.Cos(a)), 9, CityMap.Tall); if (r > best + .5f) { best = r; face = a; } }
            IntroYaw = face * Mathf.Rad2Deg; face += Mathf.Lerp(-.22f, .16f, k); float far = Mathf.Min(best - .6f, Mathf.Lerp(7.6f, 6.3f, k)); Vector3 p = new Vector3(star.x + Mathf.Sin(face) * far, Mathf.Lerp(.9f, 2.1f, k), star.y + Mathf.Cos(face) * far), at = new Vector3(star.x, 2.9f, star.y);
            Put(p, Quaternion.LookRotation(at - p), 48, dt); if (IntroT <= 0) { Yaw = Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg; boss = 1; focus = Focus(); dist = 10; }
        }
        public float IntroYaw;
        // Menu shot: heroine on the right, close, the moon behind her.
        public void Portrait(float t, float moonYaw)
        {
            var rot = Quaternion.Euler(-3.5f, moonYaw - 9 + Mathf.Sin(t * .25f) * 4, 0); Vector3 at = new Vector3(s.Pos.x, s.Map.Height(s.Pos.x, s.Pos.y) + 1.12f, s.Pos.y); Cam.fieldOfView = 42;
            Cam.transform.SetPositionAndRotation(at + rot * new Vector3(-1.05f, .02f, -3.5f), rot);
        }
        // The longer it has been shaking, the less a small blow adds: a big crowd full of explosions stays readable, a boss is still felt.
        public void Hit(float v) => Shake = Mathf.Max(Shake, Mathf.Min(.85f, v - .35f * tired));
    }
}
