using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    public class HeroView
    {
        readonly Sim s; readonly Transform root; readonly Animation anim; readonly Renderer[] rends; readonly MaterialPropertyBlock block = new MaterialPropertyBlock(); readonly SkinnedMeshRenderer[] skins;
        readonly List<(Mesh m, Matrix4x4 t, float life)> ghosts = new List<(Mesh, Matrix4x4, float)>(); float ghostT, lean, dieT, hurt; bool ended; string current; int slash;
        public Transform Root => root; Transform hand; Vector3 tip, guard; // the blade, for its element
        public bool HasBlade => hand; public Vector3 Tip => hand.TransformPoint(tip); public Vector3 Guard => hand.TransformPoint(guard);
        public HeroView(Sim sim)
        {
            s = sim; var a = GameAssets.I;
            if (a.hero) { root = Object.Instantiate(a.hero).transform; anim = root.GetComponentInChildren<Animation>(); }
            else { var g = new GameObject("Hero"); g.AddComponent<MeshFilter>().sharedMesh = Shapes.Capsule("#f0b01e", "#ffffff"); g.AddComponent<MeshRenderer>().sharedMaterial = a.toonBold; root = g.transform; }
            root.name = "Hero"; rends = root.GetComponentsInChildren<Renderer>(); skins = root.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var k in skins) { k.updateWhenOffscreen = true; k.quality = SkinQuality.Bone4; }
            foreach (var k in skins)
            {
                var o = new GameObject("See through").AddComponent<SkinnedMeshRenderer>(); o.transform.SetParent(k.transform, false); o.sharedMesh = k.sharedMesh; o.bones = k.bones; o.rootBone = k.rootBone; o.updateWhenOffscreen = true;
                var ms = new Material[k.sharedMesh.subMeshCount]; System.Array.Fill(ms, a.seeThrough); o.sharedMaterials = ms; o.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; o.receiveShadows = false;
            }
            FindBlade(); if (!anim) return;
            Transform spine = null; foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name == "Spine") spine = t;
            foreach (AnimationState st in anim)
            {
                st.wrapMode = st.name == "Idle" || st.name == "Run" ? WrapMode.Loop : WrapMode.ClampForever;
                if (st.name.StartsWith("Slash")) { st.layer = 2; st.wrapMode = WrapMode.Once; if (spine) st.AddMixingTransform(spine, true); }
                if (st.name == "Hurt") { st.layer = 3; st.wrapMode = WrapMode.Once; st.weight = .6f; if (spine) st.AddMixingTransform(spine, true); }
            }
            Play("Idle", 0);
        }
        // The sword is part of her mesh: its tip is the point of the right hand's bone that lies farthest from the hand.
        void FindBlade()
        {
            float far = 0; foreach (var k in skins)
            {
                int h = System.Array.FindIndex(k.bones, x => x && x.name == "Hand_R"); if (h < 0) continue; var v = k.sharedMesh.vertices; var w = k.sharedMesh.boneWeights; var bind = k.sharedMesh.bindposes[h];
                for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == h && w[i].weight0 > .9f) { var q = bind.MultiplyPoint3x4(v[i]); if (q.sqrMagnitude > far) { far = q.sqrMagnitude; tip = q; hand = k.bones[h]; } }
            }
            guard = tip * .16f;
        }
        // Her moon double: one frozen pose that fades out.
        public void Double(Vector2 at, float yaw)
        {
            var move = Matrix4x4.TRS(new Vector3(at.x, s.Map.Height(at.x, at.y), at.y), Quaternion.Euler(0, yaw, 0), Vector3.one) * root.worldToLocalMatrix;
            foreach (var k in skins) { var m = new Mesh(); k.BakeMesh(m, true); ghosts.Add((m, move * k.transform.localToWorldMatrix, .42f)); }
        }
        void Play(string n, float fade) { if (!anim || current == n || anim[n] == null) return; current = n; anim.CrossFade(n, fade); }
        public void On(Event e)
        {
            if (e.Kind == Ev.PlayerHurt) { hurt = 1; if (anim && anim["Hurt"]) anim.CrossFade("Hurt", .05f); }
            if (e.Kind == Ev.Shadow) Double(e.A, e.V);
            if (e.Kind != Ev.Swing || !anim) return;
            string n = "Slash" + (e.N == 3 ? 3 : e.N + 1); var st = anim[n]; if (st == null) return;
            float speed = Mathf.Max(1, s[Stat.AtkSpeed] * (s.RushT > 0 ? 1.7f : 1) * (s.TurboOn > 0 ? 2 : 1)); st.speed = speed * 1.15f; st.time = 0; anim.CrossFade(n, .05f, PlayMode.StopSameLayer);
        }
        public void Update(float dt)
        {
            Vector3 p = new Vector3(s.Pos.x, s.Map.Height(s.Pos.x, s.Pos.y), s.Pos.y); p.y = Mathf.Lerp(root.position.y, p.y, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            if ((root.position - p).sqrMagnitude > 25) root.position = p;
            float turn = Mathf.DeltaAngle(root.eulerAngles.y, s.Yaw); lean = Mathf.Lerp(lean, Mathf.Clamp(-turn * .6f, -14, 14), 1 - Mathf.Exp(-10 * dt));
            root.SetPositionAndRotation(p, Quaternion.Euler(0, s.Yaw, lean * Mathf.Clamp01(s.Vel.magnitude / 6)));
            if (s.Phase == Phase.Lost) Play("Death", .1f); else if (s.Phase == Phase.Won) Play("Victory", .25f);
            else if (s.DashT > 0) Play("Dash", .04f);
            else if (s.Vel.magnitude > .8f) { Play("Run", .1f); if (anim && anim["Run"]) anim["Run"].speed = Mathf.Clamp(s.Vel.magnitude / 6.2f, .6f, 1.7f); }
            else Play("Idle", .2f);
            hurt = Mathf.MoveTowards(hurt, 0, dt * 4); bool blink = s.HurtT > 0 && Mathf.Repeat(Time.time * 14, 1) > .5f;
            foreach (var r in rends) { r.GetPropertyBlock(block); block.SetFloat("_Flash", Mathf.Max(hurt * .42f, blink ? .2f : 0)); r.SetPropertyBlock(block); }
            ghostT -= dt; if (s.DashT > 0 && ghostT <= 0 && skins.Length > 0) { ghostT = .055f; foreach (var k in skins) { var m = new Mesh(); k.BakeMesh(m, true); ghosts.Add((m, k.transform.localToWorldMatrix, .3f)); } }
            for (int i = ghosts.Count - 1; i >= 0; i--)
            {
                var g = ghosts[i]; g.life -= dt; if (g.life <= 0) { Object.Destroy(g.m); ghosts.RemoveAt(i); continue; } ghosts[i] = g;
                block.Clear(); block.SetColor("_Tint", Color.Lerp(Pal.Violet, g.life > .3f ? Pal.Lunar : Pal.Xp, g.life / .3f) * Mathf.Min(1, g.life / .3f)); Graphics.RenderMesh(new RenderParams(GameAssets.I.fx[6]) { matProps = block }, g.m, 0, g.t);
            }
        }
    }
}
