using UnityEngine;

namespace Night
{
    // The three shopkeepers behind their counters. Time stands still in a shop, so they are animated by real time.
    public class Keepers
    {
        readonly Sim s; readonly Animation[] who = new Animation[3]; public static readonly float[] Head = new float[3]; readonly float[] greet = new float[3], idle = new float[3];
        public Keepers(Sim sim)
        {
            s = sim; var a = GameAssets.I.keepers; for (int i = 0; i < 3 && a != null && i < a.Length; i++) if (a[i]) { var g = Object.Instantiate(a[i]); who[i] = g.GetComponentInChildren<Animation>(); who[i].playAutomatically = false; } Stage();
        }
        public void Stage()
        {
            for (int i = 0; i < 3; i++)
            {
                if (!who[i]) continue; bool on = s.B.shops && i < s.Map.Shops.Count; who[i].transform.root.gameObject.SetActive(on); if (!on) continue; var q = s.Map.Shops[i]; Vector2 d = q.Pos - q.Keeper;
                who[i].transform.root.SetPositionAndRotation(new Vector3(q.Keeper.x, s.Map.Height(q.Pos.x, q.Pos.y), q.Keeper.y), Quaternion.Euler(0, d.sqrMagnitude > .01f ? Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg : q.Yaw + 180, 0)); Head[i] = 0; foreach (var r in who[i].GetComponentsInChildren<SkinnedMeshRenderer>()) Head[i] = Mathf.Max(Head[i], r.bounds.max.y); // where the portrait in the shop looks
            }
        }
        public void Greet() { if (s.ShopIndex >= 0) greet[s.ShopIndex] = .001f; }
        int was = -1;
        public void Update(float dt)
        {
            if (s.ShopIndex != was) { was = s.ShopIndex; Greet(); }
            for (int i = 0; i < who.Length; i++)
            {
                var a = who[i]; if (!a || !s.B.shops || i >= s.Map.Shops.Count || (s.Map.Shops[i].Pos - s.Pos).sqrMagnitude > 2500) continue; bool hi = greet[i] > 0; var st = a[hi ? "Greet" : "Idle"]; if (st == null) continue;
                foreach (AnimationState x in a) { x.enabled = x == st; x.weight = x == st ? 1 : 0; } if (hi) { greet[i] += dt; st.time = Mathf.Min(greet[i], st.length - .001f); if (greet[i] >= st.length) greet[i] = 0; } else { idle[i] += dt; st.time = Mathf.Repeat(idle[i], st.length); } a.Sample();
            }
        }
    }
}
