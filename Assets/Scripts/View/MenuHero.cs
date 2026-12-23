using UnityEngine;

namespace Night
{
    // The rich heroine of the title screen: stands where the small one stands, brings her own three lamps, breathes (clip Idle), blinks and looks around.
    public class MenuHero
    {
        GameObject g; Transform head, neck; readonly Transform[] lids = new Transform[2], eyes = new Transform[2]; readonly Vector3[] eyeAxis = new Vector3[2]; Vector3[] eyeRest; Renderer[] small; float blinkIn = 1.6f, blink = 9, lookIn = 2; Vector2 look, want; bool shown;
        static readonly int KeyDir = Shader.PropertyToID("_HKeyDir"), RimDir = Shader.PropertyToID("_HRimDir"), FillDir = Shader.PropertyToID("_HFillDir");

        // The same picture for every heroine: from head to shoes, in the middle of the right half on any screen, above her name.
        public static void Frame(Transform body, Camera cam) => cam.transform.position = body.position + Vector3.up * .68f + cam.transform.rotation * new Vector3(-.5f * Dist * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect, 0, -Dist);
        // Call it after the camera has moved. on = the title is on screen, body = the heroine of the game, she hides while the big one is here.
        public void Update(bool on, Transform body, Camera cam, float dt)
        {
            if (!GameAssets.I.menuHero) return; if (small != null && small.Length > 0 && !small[0]) small = null; /* another heroine was put on */ if (on != shown || (on && small == null)) Show(on, body); if (!on) return;
            g.transform.SetPositionAndRotation(body.position, body.rotation); Lamps(body.rotation); if (dt <= 0) return;
            // eyes: small jumps, then rest; the head follows a little; now and then a quick blink
            if ((lookIn -= dt) < 0) { lookIn = Random.Range(.9f, 3.2f); want = Random.value < .55f ? Vector2.zero : new Vector2(Random.Range(-9f, 9f), Random.Range(-3f, 4f)); } look = Vector2.Lerp(look, want, 1 - Mathf.Exp(-28 * dt));
            if ((blinkIn -= dt) < 0) { blinkIn = Random.value < .18f ? .28f : Random.Range(2.2f, 5.2f); blink = 0; } blink += dt; float shut = blink < .07f ? Mathf.SmoothStep(0, 1, blink / .07f) : blink < .10f ? 1 : 1 - Mathf.SmoothStep(0, 1, (blink - .10f) / .13f);
            if (!head) return; Vector3 right = head.parent.rotation * Quaternion.Inverse(neckRest) * Vector3.right, up = Vector3.Cross(head.position - neck.position, right).normalized; up = Vector3.Cross(right, up); var toCam = cam.transform.position - head.position;
            var f = Vector3.Cross(right, up).normalized; float gaze = Mathf.Clamp(-Vector3.SignedAngle(Vector3.ProjectOnPlane(f, right), Vector3.ProjectOnPlane(toCam, right), right), -MaxGaze, MaxGaze);
            for (int i = 0; i < 2; i++)
            {
                if (eyes[i]) { eyes[i].localPosition = eyeRest[i]; eyes[i].localRotation = eyeTurn[i]; Aim(eyes[i], eyeAxis[i], f, cam.transform.position); eyes[i].rotation = Quaternion.AngleAxis(look.x, up) * Quaternion.AngleAxis(-look.y, right) * eyes[i].rotation; eyes[i].position -= f * (.0022f * shut); }
                if (lids[i]) { lids[i].localRotation = lidTurn[i]; lids[i].rotation = Quaternion.AngleAxis(shut * LidAngle - (look.y + gaze) * .45f * (1 - shut), right) * lids[i].rotation; }
            }
        }
        const float LidAngle = 41, Dist = 3.15f; Quaternion neckRest; readonly Quaternion[] eyeTurn = new Quaternion[2], lidTurn = new Quaternion[2];
        // Each eye turns to the target by itself, so both meet in one point; no further from the way the face looks than an eye can.
        const float MaxGaze = 16;
        public static void Aim(Transform eye, Vector3 axis, Vector3 face, Vector3 target) => eye.rotation = Quaternion.FromToRotation(eye.rotation * axis, Vector3.RotateTowards(face, (target - eye.position).normalized, MaxGaze * Mathf.Deg2Rad, 0)) * eye.rotation;
        void Show(bool on, Transform body)
        {
            shown = on; small ??= body.GetComponentsInChildren<Renderer>(true); foreach (var r in small) if (r) r.enabled = !on; if (!g && on) Make(); if (g) g.SetActive(on);
        }
        void Make()
        {
            g = Object.Instantiate(GameAssets.I.menuHero); g.name = "Menu heroine"; g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); eyeRest = new Vector3[2];
            foreach (var k in g.GetComponentsInChildren<SkinnedMeshRenderer>()) { k.updateWhenOffscreen = true; k.quality = SkinQuality.Bone4; k.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; }
            foreach (var t in g.GetComponentsInChildren<Transform>())
            {
                int i = t.name.EndsWith("_R") ? 1 : 0; if (t.name == "Head") head = t; if (t.name == "Neck") neck = t; if (t.name.StartsWith("Lid_")) { lids[i] = t; lidTurn[i] = t.localRotation; }
                if (t.name.StartsWith("Eye_")) { eyes[i] = t; eyeAxis[i] = Quaternion.Inverse(t.rotation) * Vector3.forward; eyeRest[i] = t.localPosition; eyeTurn[i] = t.localRotation; }
            }
            if (head) neckRest = head.parent.rotation; var a = g.GetComponentInChildren<Animation>(); if (a && a["Idle"]) { a["Idle"].wrapMode = WrapMode.Loop; a.cullingType = AnimationCullingType.AlwaysAnimate; a.Play("Idle"); }
        }
        // Warm key from her right, orange rim from behind on her left, cool fill: directions belong to her body, so the baked shadow of the key always fits.
        public static void Lamps(Quaternion q)
        {
            Shader.SetGlobalVector(KeyDir, q * new Vector3(.78f, .60f, .90f).normalized); Shader.SetGlobalVector(RimDir, q * new Vector3(-.80f, .45f, -.75f).normalized); Shader.SetGlobalVector(FillDir, q * new Vector3(-.80f, .10f, .60f).normalized);
            Shader.SetGlobalVector("_HKeyCol", new Vector4(1.16f, .90f, .70f)); Shader.SetGlobalVector("_HRimCol", new Vector4(2.1f, .95f, .38f)); Shader.SetGlobalVector("_HFillCol", new Vector4(.17f, .21f, .42f)); Shader.SetGlobalVector("_HSky", new Vector4(.13f, .12f, .23f)); Shader.SetGlobalVector("_HGround", new Vector4(.13f, .07f, .06f));
        }
    }
}
