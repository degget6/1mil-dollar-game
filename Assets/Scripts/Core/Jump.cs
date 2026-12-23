using UnityEngine;

namespace Night
{
    // The jump: a real rise and fall over low blows, bodies and low things (benches, hedges, cars). Tall walls stop her as always.
    public partial class Sim
    {
        public float LandT; float jumpT, spanG, hoverT; int leaps; bool crossed, hover; Vector2 ground, glide; // ground: the last place she could stand on
        public float JumpCost => B.hero.jumpCost * (Has("w10") ? 0.25f : 1) * (Lv.leap > 0 ? 1.6f : 1);
        float Leap => Lv.leap > 0 ? Lv.leap : 1; float Hang => Lv.hang > 0 ? Lv.hang : 1; // the moon: higher and longer
        public float Clear => B.hero.jumpClear * (Lv.leap > 0 ? Lv.leap * 0.6f : 1); public bool High => Air > Clear; // low blows and low things pass under her feet

        void Jump(float dt, bool press)
        {
            var h = B.hero; LandT -= dt; if (press) jumpT = h.jumpBuffer; else if (LandT <= 0 && DashT <= 0) jumpT -= dt; // pressed a little too early still counts
            float up = h.jumpHeight * Leap, time = h.jumpTime * Hang; spanG = 8 * up / (time * time); bool first = Grounded;
            if (jumpT > 0 && DashT <= 0 && LandT <= 0 && (first || leaps == 1 && Has("w4")))
            {
                jumpT = 0; if (Stamina < JumpCost) { if (press) Emit(Ev.NoStamina, Pos); return; }
                Stamina -= JumpCost; StaminaWait = Mathf.Max(StaminaWait, 0.35f); if (first) { leaps = 0; ground = Pos; crossed = hover = false; }
                leaps++; AirV = 4 * up / time * (first ? 1 : 0.85f); Emit(Ev.Jump, Pos, 0, first ? 0 : 1);
            }
            if (Grounded || DashT > 0) { hover = false; return; } // a dash in the air flies level
            Air += AirV * dt - spanG * dt * dt / 2; AirV -= spanG * dt; hover = false;
            if (!Stands(Pos))
            {   // something is still under her: float over it to the nearest free place
                float low = Clear * 0.8f; if (Air > low || AirV > 0) return; if (Air < low) Air = low; AirV = 0; hover = true; if ((hoverT += dt) > 2) Pos = ground; return;
            }
            hoverT = 0; if (Air > 0) return;
            float fall = -AirV; Air = AirV = 0; LandT = h.landPause; leaps = 0; bool blast = Has("w6"); if (blast) LandBlast(fall); Emit(Ev.Land, Pos, fall, blast ? 1 : 0);
        }

        // While she has not crossed anything any place that fits her is joined to where she jumped from.
        bool Stands(Vector2 p) { if ((p - ground).sqrMagnitude < 0.0001f) return true; if (crossed) return Flow.Lands(p, B.hero.radius - 0.08f); return !Map.Resolve(ref p, B.hero.radius - 0.08f); }

        void Fly(Vector2 d, float dt)
        {
            float r = B.hero.radius, slim = r * 0.7f; if (Grounded) { Map.Move(ref Pos, d, r); return; }
            bool over = !Stands(Pos); if (hover) { if (glide == default) glide = Landing(); Vector2 to = glide - Pos; Vel = to.normalized * 7; d = Vector2.ClampMagnitude(to, 7 * dt); } else glide = default;
            Vector2 old = Pos; Map.Move(ref Pos, d, over ? slim : r, over || High && Ahead(d) ? CityMap.Tall : CityMap.Blocked);
            if (Stands(Pos)) { ground = Pos; return; }
            crossed = true; if ((Pos - ground).sqrMagnitude > 49 * Hang * Hang || !Map.Line(Pos, ground, slim, CityMap.Tall)) { Pos = old; if (hover) glide = ground; else Vel = default; } // the way back must stay open
        }
        // Low things are crossed only when there is a free place behind them within this leap: a wide canal is a wall.
        bool Ahead(Vector2 d)
        {
            float rest = (AirV + Mathf.Sqrt(Mathf.Max(0, AirV * AirV + 2 * spanG * Air))) / spanG, far = Vel.magnitude * rest + 1; if (DashT > 0) far = B.hero.dashSpeed * DashT + 3;
            Vector2 u = d.normalized; if (u == default) return false; bool met = false;
            for (float t = 0.2f; t < far; t += 0.2f)
            {
                Vector2 p = Pos + u * t; byte f = Map.At(p.x, p.y); if ((f & CityMap.Tall) != 0) return false;
                if ((f & CityMap.Blocked) != 0) met = true; else if (met && Flow.Lands(p, B.hero.radius)) return true;
            }
            return false;
        }
        Vector2 Landing()
        {
            float r = B.hero.radius; Vector2 u = Vel.normalized; if (u != default) for (float t = 0.25f; t <= 2.5f; t += 0.25f) if (Flow.Lands(Pos + u * t, r) && Map.Line(Pos, Pos + u * t, r * 0.7f, CityMap.Tall)) return Pos + u * t;
            for (float m = 0.5f; m <= 6; m += 0.5f) for (int k = 0; k < 16; k++) { Vector2 p = Pos + Dir(k * 22.5f) * m; if (Flow.Lands(p, r) && Map.Line(Pos, p, r * 0.7f, CityMap.Tall)) return p; }
            return ground;
        }
    }
}
