using UnityEngine;

namespace Night
{
    // Orbit camera behind the hero. Walls are read from the city grid, so it never needs physics.
    public class CameraRig
    {
        public readonly Camera Cam; readonly Sim s; public float Yaw, Pitch = 14, Shake, Kick; float dist = 7, seed, lift; Vector3 focus; public static float Sens = 1;
        public CameraRig(Camera c, Sim sim) { Cam = c; s = sim; focus = Focus(); }
        Vector3 Focus() => new Vector3(s.Pos.x, 1.75f, s.Pos.y);
        public void Look(Vector2 d) { Yaw += d.x * Sens; Pitch = Mathf.Clamp(Pitch - d.y * Sens, -4, 52); }
        public void Update(float dt)
        {
            focus = Vector3.Lerp(focus, Focus(), 1 - Mathf.Exp(-16 * dt)); if ((focus - Focus()).sqrMagnitude > 60) focus = Focus();
            float ya = Yaw * Mathf.Deg2Rad, room = s.Map.Ray(new Vector2(focus.x, focus.z), new Vector2(-Mathf.Sin(ya), -Mathf.Cos(ya)), 6, CityMap.Tall); // little room behind her: look from above instead of from her shoulder
            lift = Mathf.Lerp(lift, Mathf.Clamp01((5 - room) / 3.8f), 1 - Mathf.Exp(-5 * dt)); var rot = Quaternion.Euler(Mathf.Lerp(Pitch, Mathf.Max(Pitch, 66), lift), Yaw, 0); Vector3 back = rot * Vector3.back; Vector2 flat = new Vector2(back.x, back.z); float fl = flat.magnitude, want = 6.6f + Pitch * .035f;
            Vector3 side = rot * Vector3.right * .55f; Vector2 f2 = new Vector2(focus.x, focus.z);
            if (fl > .05f)
            {
                float free = Mathf.Min(s.Map.Ray(f2, flat / fl, want * fl + .6f, CityMap.Tall), s.Map.Ray(f2 + new Vector2(side.x, side.z), flat / fl, want * fl + .6f, CityMap.Tall)) - .45f; want = Mathf.Clamp(free / fl, .9f, want);
            }
            dist = want < dist ? Mathf.Lerp(dist, want, 1 - Mathf.Exp(-25 * dt)) : Mathf.Lerp(dist, want, 1 - Mathf.Exp(-4 * dt));
            Vector3 p = focus + back * dist + side * Mathf.Clamp01(dist / 4); p.y = Mathf.Max(.35f, p.y);
            seed += dt * 27; Shake = Mathf.MoveTowards(Shake, 0, dt * (Shake * 5 + .3f)); Kick = Mathf.Lerp(Kick, 0, 1 - Mathf.Exp(-7 * dt)); float k = Shake * Shake;
            Vector3 n = new Vector3(Mathf.PerlinNoise(seed, 0) - .5f, Mathf.PerlinNoise(0, seed) - .5f, Mathf.PerlinNoise(seed, seed) - .5f);
            Cam.transform.SetPositionAndRotation(p + rot * new Vector3(n.x, n.y, 0) * k * 1.2f, rot * Quaternion.Euler(n.y * k * 9, n.x * k * 9, n.z * k * 8)); Cam.fieldOfView = 60 + Kick * 9;
        }
        // Menu shot: heroine on the right, close, the moon behind her.
        public void Portrait(float t, float moonYaw)
        {
            var rot = Quaternion.Euler(-3.5f, moonYaw - 9 + Mathf.Sin(t * .25f) * 4, 0); Vector3 at = new Vector3(s.Pos.x, s.Map.Height(s.Pos.x, s.Pos.y) + 1.12f, s.Pos.y); Cam.fieldOfView = 42;
            Cam.transform.SetPositionAndRotation(at + rot * new Vector3(-1.05f, .02f, -3.5f), rot);
        }
        public void Hit(float v) => Shake = Mathf.Min(1, Mathf.Max(Shake, v));
    }
}
