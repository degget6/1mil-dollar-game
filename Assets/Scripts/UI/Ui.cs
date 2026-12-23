using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Night
{
    // Small helpers to build the interface from code with one look.
    public static class Ui
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        public static Sprite Spr(string n)
        {
            if (cache.TryGetValue(n, out var s) && s) return s; s = Resources.Load<Sprite>("UI/" + n); if (!s) { Debug.LogWarning("no sprite " + n); var t = Texture2D.whiteTexture; s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one / 2); } return cache[n] = s;
        }
        public static RectTransform Box(Transform p, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(p, false); r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        public static RectTransform Fill(Transform p, string name) { var r = Box(p, name, Vector2.zero, Vector2.zero, Vector2.zero); r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
        public static Image Img(RectTransform r, string sprite, Color c, bool sliced = false) { var i = r.gameObject.AddComponent<Image>(); if (sprite != null) i.sprite = Spr(sprite); i.color = c; i.type = sliced ? Image.Type.Sliced : Image.Type.Simple; if (sliced) i.pixelsPerUnitMultiplier = 2; i.raycastTarget = false; return i; }
        public static Image Icon(Transform p, string sprite, Vector2 anchor, Vector2 pos, float size, Color? c = null) { var i = Img(Box(p, sprite, anchor, pos, Vector2.one * size, Vector2.one / 2), sprite, c ?? Color.white); i.preserveAspect = true; return i; }
        // Skill pictures are square paintings, seen through a round hole; a thin ring hides the hard edge a mask leaves.
        static Sprite hole; static Sprite Hole()
        {
            if (hole) return hole; const int n = 512; var t = new Texture2D(n, n, TextureFormat.Alpha8, false); var px = new byte[n * n]; float r = n / 2f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = (byte)((x + .5f - r) * (x + .5f - r) + (y + .5f - r) * (y + .5f - r) < r * r ? 255 : 0); t.SetPixelData(px, 0); t.Apply(); return hole = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one / 2);
        }
        public static Image Round(Transform p, string sprite, Vector2 anchor, Vector2 pos, float size, Color? c = null)
        {
            if (!sprite.StartsWith("node_") || sprite == "node_core") return Icon(p, sprite, anchor, pos, size, c); var d = Icon(p, "dot", anchor, pos, size); d.sprite = Hole(); d.gameObject.AddComponent<Mask>().showMaskGraphic = false; var pic = Icon(d.transform, sprite, Vector2.one / 2, Vector2.zero, size, c); Icon(p, "ring_white", anchor, pos, size * 1.06f, Pal.Ink); return pic;
        }
        public static TextMeshProUGUI Text(Transform p, string t, float size, Color c, Vector2 anchor, Vector2 pos, Vector2 box, TextAlignmentOptions al = TextAlignmentOptions.Center, bool bold = false, Vector2? pivot = null)
        {
            var x = Box(p, "text", anchor, pos, box, pivot ?? Vector2.one / 2).gameObject.AddComponent<TextMeshProUGUI>(); x.font = GameAssets.I.font; x.text = t; x.fontSize = size; x.color = c; x.alignment = al; x.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; x.raycastTarget = false; x.textWrappingMode = TextWrappingModes.Normal; return x;
        }
        public static Button Button(Transform p, string label, Vector2 anchor, Vector2 pos, Vector2 size, Action click, float font = 30)
        {
            var r = Box(p, "button " + label, anchor, pos, size, Vector2.one / 2); var i = Img(r, "button", Color.white, true); i.raycastTarget = true; var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.SpriteSwap; b.spriteState = new SpriteState { highlightedSprite = Spr("button_hot"), selectedSprite = Spr("button_hot"), pressedSprite = Spr("button_hot") };
            var t = Text(r, label, font, Pal.Ink, Vector2.one / 2, new Vector2(0, 2), size - new Vector2(30, 10), bold: true); t.fontSharedMaterial = GameAssets.I.fontPlain; b.onClick.AddListener(() => { AudioHub.Play("ui_click", .7f); click(); }); r.gameObject.AddComponent<Hover>().Init(1.05f); return b;
        }
    }

    // Pops the element under the pointer and reports it.
    public class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        float big = 1.05f, k; bool on; public Action In, Out; public float Base = 1;
        public void Init(float b) => big = b;
        public void OnPointerEnter(PointerEventData e) { if (!on) AudioHub.Play("card_hover", .35f); on = true; In?.Invoke(); }
        public void OnPointerExit(PointerEventData e) { on = false; Out?.Invoke(); }
        public void OnSelect(BaseEventData e) { on = true; In?.Invoke(); }
        public void OnDeselect(BaseEventData e) { on = false; Out?.Invoke(); }
        void OnDisable() { on = false; k = 0; }
        void Update() { k = Mathf.MoveTowards(k, on ? 1 : 0, Time.unscaledDeltaTime * 9); transform.localScale = Vector3.one * Base * Mathf.Lerp(1, big, k * (2 - k)); }
    }
}
