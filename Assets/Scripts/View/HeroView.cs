using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    public class HeroView
    {
        readonly Sim s; Transform root; Animation anim; Renderer[] rends; readonly MaterialPropertyBlock block = new MaterialPropertyBlock(); SkinnedMeshRenderer[] skins;
        readonly List<(Mesh m, Matrix4x4 t, float life)> ghosts = new List<(Mesh, Matrix4x4, float)>(); readonly Stack<Mesh> spare = new Stack<Mesh>(); float ghostT, lean, dieT, hurt; bool ended; string current; int slash;
        Vector3 size; float stroll, street, spring, springV, spinT, tilt, landT, high, facing, rush; // the jump: her size at rest, the smoothed street under her, a spring that stretches and squashes her
        public Transform Root => root; public Vector3 Ground => new Vector3(root.position.x, street, root.position.z); float brake; Transform hand; Vector3 tip, guard; // the blade, for its element
        public bool HasBlade => hand; public Vector3 Tip => hand.TransformPoint(tip); public Vector3 Guard => hand.TransformPoint(guard);
        public HeroView(Sim sim) { s = sim; Wear(); }
        // Puts the chosen heroine on the stage: any model with the bones Spine, Hand_R, Hand_L and the clips Idle, Run, Dash, Slash1.. fits.
        int worn = -1; public void Wear()
        {
            if (worn == s.Hero) return; worn = s.Hero; var a = GameAssets.I; if (root) { foreach (var g in ghosts) spare.Push(g.m); ghosts.Clear(); Object.Destroy(root.gameObject); } extra = null; hand = muzzle = null; fists[0] = fists[1] = null; System.Array.Clear(twist, 0, 2); aimT = aimW = offset = 0; current = null; anim = null; cut = null; shown = -1;
            if (a.heroes[worn]) { root = Object.Instantiate(a.heroes[worn]).transform; anim = root.GetComponentInChildren<Animation>(); }
            else { var g = new GameObject("Hero"); g.AddComponent<MeshFilter>().sharedMesh = Shapes.Capsule("#f0b01e", "#ffffff"); g.AddComponent<MeshRenderer>().sharedMaterial = a.toonBold; root = g.transform; }
            root.name = "Hero"; rends = root.GetComponentsInChildren<Renderer>(); skins = root.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var k in skins) { k.updateWhenOffscreen = true; k.quality = SkinQuality.Bone4; k.forceMatrixRecalculationPerRender = Application.isBatchMode; } // test pictures are drawn before Unity poses the meshes: without this her sword is one picture late there
            var ink = new Material(a.seeThrough); ink.SetFloat("_Grow", 5); var ice = new Material(a.seeThrough) { renderQueue = ink.renderQueue + 1 };
            foreach (var k in skins) foreach (var m in new[] { ink, ice })
            {
                var o = new GameObject("See through").AddComponent<SkinnedMeshRenderer>(); o.transform.SetParent(k.transform, false); o.sharedMesh = k.sharedMesh; o.bones = k.bones; o.rootBone = k.rootBone; o.updateWhenOffscreen = true;
                var ms = new Material[k.sharedMesh.subMeshCount]; System.Array.Fill(ms, m); o.sharedMaterials = ms; o.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.receiveShadows = false;
            }
            if (ColorUtility.TryParseHtmlString(s.B.heroes[worn].tint, out var tone)) foreach (var r in rends) { block.Clear(); block.SetColor("_BaseColor", tone); r.SetPropertyBlock(block); }
            size = root.localScale; gait = s.B.heroes[worn].gait > 0 ? s.B.heroes[worn].gait : 6.2f; FindBlade(); if (!anim) return;
            Transform spine = null; foreach (var t in root.GetComponentsInChildren<Transform>()) switch (t.name) { case "Spine": spine = twist[0] = t; break; case "Chest": twist[1] = t; break; case "Muzzle": muzzle = t; break; case "Hand_R": fists[0] = t; break; case "Hand_L": fists[1] = t; break; }
            foreach (AnimationState st in anim)
            {
                st.wrapMode = st.name == "Idle" || st.name == "Run" || st.name == "Move" || st.name == "Fall" ? WrapMode.Loop : WrapMode.ClampForever;
                if (st.name.StartsWith("Slash") || st.name.StartsWith("Cast") || st.name == "Shoot") { st.layer = 2; st.wrapMode = st.name == "Shoot" ? WrapMode.ClampForever : WrapMode.Once; if (spine) st.AddMixingTransform(spine, true); }
                if (st.name == "Hurt") { st.layer = 3; st.wrapMode = WrapMode.Once; st.weight = .6f; if (spine) st.AddMixingTransform(spine, true); }
            }
            Play("Idle", 0);
        }
        // The title screen shows her large and whole. In the street she is 250 pixels tall: half the triangles look the same there. Models without a simpler body stay as they are.
        public void Near(bool near) { short lod = (short)(near ? 0 : 1); if (lod == shown) return; shown = lod; foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.forceMeshLod = lod; } int shown = -1;
        // The sword is part of her mesh: its tip is the point of the right hand's bone that lies farthest from the hand.
        void FindBlade()
        {
            if (s.Flutters || s.B.heroes[worn].bare) return; // the witch has empty hands, Volt his fists, Raven a rifle
            float far = 0; foreach (var k in skins)
            {
                int h = System.Array.FindIndex(k.bones, x => x && x.name == "Hand_R"); if (h < 0) continue; var v = k.sharedMesh.vertices; var w = k.sharedMesh.boneWeights; var bind = k.sharedMesh.bindposes[h];
                for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == h && w[i].weight0 > .9f) { var q = bind.MultiplyPoint3x4(v[i]); if (q.sqrMagnitude > far) { far = q.sqrMagnitude; tip = q; hand = k.bones[h]; } }
            }
            guard = tip * .16f;
        }
        // What she holds: the katana of her model, two knives (the same blade cut short, a second one in the left hand) or an umbrella on the same grip.
        GameObject extra; bool folds; float gait = 6.2f, open; Vector3 full; // the umbrella opens only for a blow
        public void Hold(string kind)
        {
            if (extra) Object.Destroy(extra); if (kind == "sword" || !hand) return; Vector3 axis = tip.normalized; float len = tip.magnitude, from = len * .2f, keep = kind == "twins" ? .5f : 0;
            foreach (var k in skins)
            {
                int h = System.Array.FindIndex(k.bones, x => x == hand); if (h < 0) continue; var old = k.sharedMesh; var bind = old.bindposes[h]; var back = bind.inverse; var v = old.vertices; var w = old.boneWeights; bool any = false;
                for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == h && w[i].weight0 > .9f) { var q = bind.MultiplyPoint3x4(v[i]); float a = Vector3.Dot(q, axis); if (a <= from) continue; any = true; v[i] = back.MultiplyPoint3x4(keep > 0 ? q - axis * (a - from) * (1 - keep) : axis * from); }
                if (!any) continue; var m = Object.Instantiate(old); m.vertices = v; k.sharedMesh = m; foreach (var o in k.GetComponentsInChildren<SkinnedMeshRenderer>()) o.sharedMesh = m;
            }
            var at = hand; if (kind == "twins") foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name == "Hand_L") at = t;
            extra = new GameObject("Held"); extra.AddComponent<MeshFilter>().sharedMesh = kind == "twins" ? Shapes.Knife() : Shapes.Umbrella(); extra.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.I.toonBold; /* drawn together with her, or her outline seen through walls shines through it */ extra.transform.SetParent(at, false);
            extra.transform.localPosition = kind == "twins" ? Vector3.zero : axis * from * .5f; extra.transform.localRotation = Quaternion.FromToRotation(Vector3.up, axis); float size = len * (kind == "twins" ? .6f : .95f); extra.transform.localScale = full = Vector3.one * size; folds = kind == "umbrella"; open = 0;
            if (keep > 0) tip = axis * (from + (len - from) * keep);
        }
        // Frozen poses use the same few meshes over and over: a long night has thousands of dashes.
        void Freeze(SkinnedMeshRenderer k, Matrix4x4 at, float life) { var m = spare.Count > 0 ? spare.Pop() : new Mesh(); k.BakeMesh(m, true); ghosts.Add((m, at, life)); }
        // Her moon double: one frozen pose that fades out.
        public void Double(Vector2 at, float yaw)
        {
            var move = Matrix4x4.TRS(new Vector3(at.x, s.Map.Height(at.x, at.y), at.y), Quaternion.Euler(0, yaw, 0), Vector3.one) * root.worldToLocalMatrix;
            foreach (var k in skins) Freeze(k, move * k.transform.localToWorldMatrix, .42f);
        }
        // In the air: her own clips if the model has them, otherwise one long stride of the run that goes with the height: knee up, then the front foot reaches for the street.
        void Fly()
        {
            if (!anim) return; if (anim["Jump"] && (s.AirV > 0 || !anim["Fall"])) { Play("Jump", .05f); return; } if (anim["Fall"]) { Play("Fall", .12f); return; }
            var st = anim["Run"]; if (st == null) return; Play("Run", .07f); st.speed = 0; st.normalizedTime = Mathf.Lerp(.24f, .47f, Mathf.InverseLerp(8, -9, s.AirV));
        }
        void Play(string n, float fade) { if (!anim || current == n || anim[n] == null) return; current = n; anim.CrossFade(n, fade); }
        public void On(Event e)
        {
            if (e.Kind == Ev.PlayerHurt) { hurt = 1; if (anim && anim["Hurt"]) anim.CrossFade("Hurt", .05f); }
            if (e.Kind == Ev.Shadow) Double(e.A, e.V);
            if (e.Kind == Ev.Dash) { spring = -.09f; springV = 2.6f; } if (e.Kind == Ev.Jump) { spring = -.15f; springV = 5.6f; /* sinks for a blink, then shoots up */ if (e.N == 1) spinT = 1; if (anim && anim["Jump"]) { anim["Jump"].time = 0; current = null; Play("Jump", .03f); } }
            if (e.Kind == Ev.Land) { spring = 0; springV = -Mathf.Clamp(e.V * .55f, 2.4f, 5.8f) - e.N; landT = .16f; }
            if (s.Ranged) { Aim(e); return; }
            if (e.Kind != Ev.Swing || !anim) return;
            string n = Choose(e.N); var st = anim[n]; if (st == null) return; cut = n;
            float speed = Mathf.Max(1, s[Stat.AtkSpeed] * (s.RushT > 0 ? 1.7f : 1) * (s.TurboOn > 0 ? 2 : 1)); st.speed = speed * Mathf.Max(1.15f, st.length / (s.B.sword.cooldown * s.Kit.cooldown * 1.05f)); /* never longer than the pause to the next blow */ st.time = s.Flutters ? Mathf.Max(0, .4f * st.length - s.B.sword.hitDelay / Mathf.Max(1, speed) * st.speed) : 0; /* her casts let go at 40%: that is when the blow lands */ anim.CrossFade(n, .05f, PlayMode.StopSameLayer);
        }
        // Which cut the blow of the rules is played with: never the same twice in a row. The rules do not know about it.
        static readonly string[][] Cuts = { new[] { "Slash1", "Slash4" }, new[] { "Slash2", "Slash5", "Slash4" }, new[] { "Slash3", "SlashSpin" }, new[] { "SlashSpin", "Slash3" } };
        string cut; public string Cut => cut; public bool Cutting => cut != null && anim && anim.IsPlaying(cut);
        string Choose(int n)
        {
            if (!s.Grounded && anim["SlashAir"] && cut != "SlashAir") return "SlashAir"; var all = Cuts[n]; if (n == 3 && anim[all[0]]) return all[0]; int from = Random.Range(0, all.Length);
            for (int i = 0; i < all.Length; i++) { string x = all[(from + i) % all.Length]; if (x != cut && anim[x]) return x; } return "Slash" + (n == 3 ? 3 : n + 1);
        }
        // ---------- those who strike from afar ----------
        // The upper body turns to the enemy while the legs run where they are told; an enemy behind his back makes him run backwards.
        Transform muzzle; readonly Transform[] fists = new Transform[2], twist = new Transform[2]; readonly Quaternion[] was = new Quaternion[2], wrote = new Quaternion[2]; float aimT, aimW, aimYaw, offset, turned; bool back; int throws;
        public Vector3 Muzzle => muzzle ? muzzle.position : root.position + Vector3.up * 1.2f; public Vector3 Fist(int i) => fists[i] ? fists[i].position : Muzzle; public Vector3 Held(int h) => h == 3 ? Muzzle : Fist(h - 1); /* 1, 2: his fists, 3: the end of the barrel */ public bool Both => throws == 2; public int Side => throws & 1; public float Aiming => aimW;
        void Aim(Event e)
        {
            if (!anim) return; Vector2 to = e.B - e.A; bool shot = e.Kind == Ev.Gun || e.Kind == Ev.Zap && e.N == 0; if (shot && to.sqrMagnitude > .01f) aimYaw = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            if (e.Kind == Ev.Gun && anim["Shoot"]) { anim["Shoot"].time = 0; aimT = Mathf.Max(aimT, .5f); }
            if (e.Kind != Ev.Swing) return; aimYaw = e.V; aimT = Mathf.Max(.55f, s.SwingT + .3f); if (s.Kit.shot != Sim.Bolts) return;
            throws = e.N >= 2 ? 2 : throws == 0 ? 1 : 0; var st = anim["Cast" + (throws + 1)]; if (st == null) return; float speed = Mathf.Max(1, s.B.sword.hitDelay / Mathf.Max(.02f, s.HitIn)); // the arm is straight at .1 s of the clip, just when the bolt leaves
            st.speed = Mathf.Max(speed, st.length / Mathf.Max(.05f, s.SwingT * 1.05f)); st.time = 0; anim.CrossFade(st.name, .04f, PlayMode.StopSameLayer);
        }
        // Returns how far the body stands off the way he runs.
        float Stance(float dt)
        {
            aimT -= dt; bool aims = s.Ranged && aimT > 0 && s.DashT <= 0 && s.Phase == Phase.Running && s.Hp > 0, runs = s.Vel.magnitude > .8f; aimW = Mathf.MoveTowards(aimW, aims ? 1 : 0, dt * (aims ? 12 : 4)); float lo = s.Kit.shot == Sim.Bullets ? -80 : -70, hi = s.Kit.shot == Sim.Bullets ? 45 : 70, want = 0; // the rifleman stands side on already: he has less room to his right
            if (aims) { float d = Mathf.DeltaAngle(s.Yaw, aimYaw); back = runs && Mathf.Abs(d) > (back ? 95 : 120); float from = runs ? back ? 180 : 0 : d; d = Mathf.DeltaAngle(from, d); want = from + d - Mathf.Clamp(d, lo, hi); } else if (aimW <= 0) back = false;
            offset = Mathf.MoveTowardsAngle(offset, aimW > 0 ? want : 0, 900 * dt); if (aimW <= 0 && Mathf.Abs(Mathf.DeltaAngle(offset, 0)) < .1f) offset = 0; turned = Mathf.Clamp(Mathf.DeltaAngle(s.Yaw + offset, aimYaw), lo - 15, hi + 15) * Mathf.SmoothStep(0, 1, aimW);
            var hold = anim ? anim["Shoot"] : null; if (hold != null && s.Ranged) { hold.enabled = aimW > 0; hold.weight = Mathf.SmoothStep(0, 1, aimW); } return offset;
        }
        // After the clips have posed him: spine and chest share the turn. A frozen game does not pose him anew, so last frame's turn is taken back first.
        public void Late()
        {
            for (int i = 0; i < 2; i++) { var t = twist[i]; if (!t || !s.Ranged) return; if (t.localRotation == wrote[i]) t.localRotation = was[i]; else was[i] = t.localRotation; }
            for (int i = 0; i < 2; i++) { twist[i].Rotate(Vector3.up, turned * .5f, Space.World); wrote[i] = twist[i].localRotation; }
        }
        // The spinning cut holds the blade out, the turn itself is made here.
        float Turn() { var st = anim ? anim["SlashSpin"] : null; return st == null || !anim.IsPlaying("SlashSpin") ? 0 : 360 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .75f, st.normalizedTime)); }
        public void Update(float dt)
        {
            Vector3 p = new Vector3(s.Pos.x, 0, s.Pos.y); float h = s.Map.Height(p.x, p.z); if ((new Vector2(root.position.x, root.position.z) - s.Pos).sqrMagnitude > 25) street = h;
            street = Mathf.Lerp(street, h, 1 - Mathf.Exp(-18 * Game.Step)); high = s.Phase == Phase.Lost || s.Phase == Phase.Won ? Mathf.MoveTowards(high, 0, dt * 7) : s.Air; p.y = street + high; bool air = !s.Grounded; // kerbs are smoothed, the jump itself is not
            float turn = Mathf.DeltaAngle(facing, s.Yaw); facing = s.Yaw; lean = Mathf.Lerp(lean, Mathf.Clamp(-turn * .6f, -14, 14), 1 - Mathf.Exp(-10 * dt));
            for (float left = Mathf.Min(dt, .1f); left > 0; left -= .01f) { float k = Mathf.Min(left, .01f); springV += (-420 * spring - 24 * springV) * k; spring += springV * k; } spring = Mathf.Clamp(spring, -.24f, .18f); rush = Mathf.Lerp(rush, s.DashT > 0 ? 1 : 0, 1 - Mathf.Exp(-22 * dt)); root.localScale = new Vector3(size.x * (1 - spring * .6f - .07f * rush), size.y * (1 + spring - .05f * rush), size.z * (1 - spring * .6f + .2f * rush)); // long and narrow in a dash
            tilt = Mathf.Lerp(tilt, s.DashT > 0 ? 17 : brake > 0 ? -9 : air ? Mathf.Clamp(-s.AirV * .8f, -7, 8) * Mathf.Clamp01(s.Vel.magnitude / 5) : 0, 1 - Mathf.Exp(-14 * dt)); spinT = Mathf.MoveTowards(spinT, 0, dt / .34f); landT -= dt; if (s.DashT > 0) brake = .12f; else brake -= dt; // leans into the dash, then digs her heels in
            root.SetPositionAndRotation(p, Quaternion.Euler(tilt, s.Yaw + Stance(dt) + 360 * spinT * spinT + Turn(), lean * Mathf.Clamp01(s.Vel.magnitude / 6)));
            if (s.Phase == Phase.Lost) Play("Death", .1f); else if (s.Phase == Phase.Won) Play("Victory", .25f);
            else if (s.DashT > 0) Play("Dash", .04f);
            else if (air) Fly();
            else if (landT > 0 && s.Vel.magnitude < 2 && anim && anim["Land"]) Play("Land", .04f);
            else if (s.Vel.magnitude > .5f && (stroll = s.Vel.magnitude < 2.6f ? stroll + dt : 0) > .25f && anim && anim["Move"]) { Play("Move", .2f); anim["Move"].speed = Mathf.Clamp(s.Vel.magnitude / 1.7f, .6f, 1.6f) * (back ? -1 : 1); }
            else if (s.Vel.magnitude > .8f) { Play("Run", .1f); if (anim && anim["Run"]) anim["Run"].speed = Mathf.Clamp(s.Vel.magnitude / gait, .6f, 1.7f) * (back ? -1 : 1); }
            else Play("Idle", .2f);
            if (extra && folds) { open = Mathf.MoveTowards(open, Cutting ? 1 : 0, dt * (Cutting ? 14 : 5)); float w = Mathf.Lerp(.6f, 1, open); extra.transform.localScale = new Vector3(full.x * w, full.y, full.z * w); }
            hurt = Mathf.MoveTowards(hurt, 0, dt * 4); bool blink = s.HurtT > 0 && Mathf.Repeat(Time.time * 14, 1) > .5f;
            foreach (var r in rends) { r.GetPropertyBlock(block); block.SetFloat("_Flash", Mathf.Max(hurt * .42f, blink ? .2f : 0)); r.SetPropertyBlock(block); }
            ghostT -= dt; if (s.DashT > 0 && s.Phase == Phase.Running && ghostT <= 0) { ghostT = .055f; foreach (var k in skins) Freeze(k, k.transform.localToWorldMatrix, .3f); }
            for (int i = ghosts.Count - 1; i >= 0; i--)
            {
                var g = ghosts[i]; g.life -= dt; if (g.life <= 0) { spare.Push(g.m); ghosts.RemoveAt(i); continue; } ghosts[i] = g;
                block.Clear(); block.SetColor("_Tint", Color.Lerp(Pal.Violet, g.life > .3f ? Pal.Lunar : Pal.Xp, g.life / .3f) * Mathf.Min(1, g.life / .3f)); Graphics.RenderMesh(new RenderParams(GameAssets.I.fx[6]) { matProps = block }, g.m, 0, g.t);
            }
        }
    }
}
