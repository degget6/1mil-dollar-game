using UnityEngine;

namespace Night
{
    // How ordinary zombies think: some cut her off, some rush along a warned line, some hide behind a shield, the rest close a ring instead of queueing behind her.
    public partial class Sim
    {
        public const int Flanker = 1, Charger = 2, Bearer = 3;
        readonly float[] roles = new float[3]; // share of flankers among runners, of chargers and of shield bearers among walkers, for this minute
        static Vector2 Turn(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c + v.y * s, v.y * c - v.x * s); }

        public void SetRole(int i, int role)
        {
            ref Enemy e = ref E[i]; var r = B.roles; e.Role = role; e.Mode = 0; e.ModeT = 0; if (role == 0) return;
            if (role >= Stilt) { var d = Foe(e); e.Type = role < Doll ? 0 : 1; e.Hp = e.MaxHp = d.hp * HpMul; e.Radius = d.radius * e.Scale; e.Cool = Rng.Range(0.6f, 2); return; }
            float hp = role == Charger ? r.chargerHp : role == Bearer ? r.bearerHp : 1; e.Hp *= hp; e.MaxHp *= hp; if (role != Flanker && !e.Champion) { e.Scale = 1.12f; e.Radius = Foes[e.Type].radius * 1.12f; }
            e.Guard = role == Bearer ? r.guard * (e.Champion ? 2 : 1) : 0; if (role == Charger) e.Cool = Rng.Range(0.6f, 2);
        }

        // Where a zombie that sees her (or not) wants to go.
        Vector2 Approach(ref Enemy e, Vector2 dir, float dist, float dt)
        {
            if (!e.Sees) return Flow.Dir(e.Pos);
            bool runs = Vel.sqrMagnitude > 9; float side = (e.Id & 1) * 2 - 1;
            if (e.Role == Flanker && e.Mode == 0)
            {   // gets in front of a running hero or behind a standing one, then comes straight
                Vector2 f = runs ? Vel.normalized : -Face, at = Pos + f * 4.5f + new Vector2(f.y, -f.x) * (side * 2.5f) - e.Pos; e.ModeT += dt;
                if (e.ModeT < 2.4f && at.sqrMagnitude > 3 && dist < 16) return at.normalized; if (dist < 16) { e.Mode = 1; e.ModeT = 0; }
            }
            if (e.Role == Flanker && (e.ModeT += dt) > 3) { e.Mode = 0; e.ModeT = 0; }
            if (dist < 2.5f) return dir;
            if (e.Id % 3 == 0) return (Pos + Vel * Mathf.Min(1.1f, dist * 0.11f) - e.Pos).normalized; // to where she will be
            return Turn(dir, (e.Id * 37 % 100 - 50) * Mathf.Clamp01((dist - 2.5f) / 7)); // a wide front that closes near her
        }

        // The warned straight rush. True while it decides what the body does.
        bool Rush(ref Enemy e, float dt, Vector2 dir, float dist, ref Vector2 want, ref float speed)
        {
            var r = B.roles; if (e.Role != Charger) return false;
            if (e.Mode == 0)
            {
                if (e.Cool > 0 || !e.Sees || dist < 3.5f || dist > r.rushLength - 1 || Air > 0) return false; int lines = 0; foreach (var w in Warns) if (w.Len > 0) lines++; if (lines > 2) return false; // three lines on the street are still readable
                e.Mode = 1; e.ModeT = 0; e.Struck = false; e.Aim = ((Pos + Vel * 0.35f) - e.Pos).normalized; Warns.Add(new Warn { Pos = e.Pos, Dir = e.Aim, R = e.Radius + 0.25f, Max = r.rushWarn, Kind = 1, By = e.Id, Len = r.rushLength });
            }
            if (e.Mode == 1 && e.ModeT > 0 && e.Atk <= 0) { e.Mode = 3; e.ModeT = 0; } // stunned or blown away while winding up: no rush without its warning
            e.ModeT += dt;
            if (e.Mode == 1) { e.Atk = Mathf.Min(0.3f, 0.001f + e.ModeT); if (e.ModeT >= r.rushWarn) { e.Mode = 2; e.ModeT = 0; } }
            else if (e.Mode == 2)
            {
                want = e.Aim; speed = r.rushSpeed; e.Vel = want * speed; e.Atk = 0.3f;
                if (!e.Struck && dist < e.Radius + B.hero.radius + 0.3f) { if (!High) e.Struck = true; Hurt(Foes[e.Type].dmg * r.rushDmg * Weak(e) * DmgMul, e.Pos, e.Type); }
                if (e.ModeT >= r.rushLength / r.rushSpeed) { e.Mode = 3; e.ModeT = 0; e.Atk = 0; }
            }
            else if (e.ModeT > r.rushTired) { e.Mode = 0; e.ModeT = 0; e.Cool = Rng.Range(3.5f, 6); return false; } // out of breath: the moment to strike back
            return true;
        }

        // The shield takes what comes from the front. True when the blow goes no further.
        bool Shielded(int i, bool sword)
        {
            ref Enemy e = ref E[i]; if (e.Guard <= 0 || Vector2.Dot(Dir(e.Yaw), (Pos - e.Pos).normalized) < 0.2f) return false;
            bool heavy = sword && (hitMul > 1 || !Grounded); e.Guard -= heavy ? 99 : sword ? 1 : 1.5f; // the third blow, a blow from above, two touches of any element
            if (e.Guard > 0) { e.Flash = 0.5f; Emit(Ev.GuardHit, e.Pos); return true; }
            e.Guard = 0; Emit(Ev.GuardBreak, e.Pos); e.Firm = 0; StunIt(i, 0.8f); return !heavy;
        }
    }
}
