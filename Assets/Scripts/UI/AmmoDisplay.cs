using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Possession
{
    // Row of pips next to the mouse cursor (the aiming crosshair): filled = uses left, faded = spent.
    public class AmmoDisplay : MonoBehaviour
    {
        [SerializeField] private RectTransform pipRow;
        [SerializeField] private Sprite pipSprite;
        [SerializeField] private Sprite bulletSprite;
        [SerializeField] private Sprite hammerSprite;
        [SerializeField] private float pipSize = 56f;
        [SerializeField] private float pipSpacing = 2f;
        [SerializeField] private Vector2 cursorOffset = new Vector2(32f, -32f);
        [SerializeField] private Color fullColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color spentColor = new Color(1f, 1f, 1f, 0.2f);

        private readonly List<Image> pips = new List<Image>();
        private Canvas canvas;
        private readonly Vector3[] corners = new Vector3[4];

        // Heavy hammer: one smash per possession, told without words. A loaded hammer breathes; the
        // smash breaks it in two and the halves fall away, leaving a dim empty slot; clicking again
        // with nothing left shakes that slot red.
        private const float BreakDuration = 0.6f;
        private const float ShakeDuration = 0.35f;
        private static readonly Color HammerSpentColor = new Color(0.35f, 0.36f, 0.4f, 0.55f);
        private static readonly Color HammerDeniedColor = new Color(1f, 0.3f, 0.25f, 0.9f);
        private bool hammerMode;
        private int lastLeft = -1;
        private float breakTime = -1f;
        private float shakeTime = -1f;
        private Image shardLeft, shardRight;
        private int brokenIndex;

        public bool IsBreaking => breakTime >= 0f && breakTime < BreakDuration;

        public void Show(int left, int max)
        {
            gameObject.SetActive(max > 0);
            if (max <= 0 || pipRow == null) return;

            while (pips.Count < max) pips.Add(CreatePip(pips.Count));
            bool justSpent = hammerMode && lastLeft > left && left >= 0 && left < max;
            if (left >= max) ResetHammer();
            lastLeft = left;
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < max);
                pips[i].color = i < left ? fullColor : hammerMode ? HammerSpentColor : spentColor;
            }
            if (justSpent) BreakHammer(left);
            FollowCursor();
        }

        public void UseBulletSprite()
        {
            hammerMode = false;
            lastLeft = -1; // a new host: nothing has been spent yet
            ResetHammer();
            pipSprite = bulletSprite != null ? bulletSprite : pipSprite;
            fullColor = new Color(1f, 0.85f, 0.3f);
            ResizePips(48f);
        }

        public void UseHammerSprite()
        {
            hammerMode = true;
            lastLeft = -1;
            ResetHammer();
            pipSprite = hammerSprite != null ? hammerSprite : pipSprite;
            fullColor = Color.white;
            ResizePips(60f);
        }

        private void ResizePips(float size)
        {
            pipSize = size;
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].sprite = pipSprite;
                pips[i].color = fullColor;
                var rect = (RectTransform)pips[i].transform;
                rect.sizeDelta = new Vector2(size, size);
                rect.anchoredPosition = new Vector2(i * (size + pipSpacing), 0f);
            }
        }

        public void Hide()
        {
            lastLeft = -1;
            ResetHammer();
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (hammerMode) AnimateHammer(Time.unscaledDeltaTime);
            FollowCursor(); // after the animation, so the screen-edge clamp sees the final size
        }

        private void ResetHammer()
        {
            breakTime = shakeTime = -1f;
            if (shardLeft != null) shardLeft.gameObject.SetActive(false);
            if (shardRight != null) shardRight.gameObject.SetActive(false);
            for (int i = 0; i < pips.Count; i++)
            {
                var rect = pips[i].rectTransform;
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
                rect.anchoredPosition = Home(i);
            }
        }

        private Vector2 Home(int index) => new Vector2(index * (pipSize + pipSpacing), 0f);

        // The smash was just used: split the hammer into a left and a right half that fly apart
        private void BreakHammer(int index)
        {
            brokenIndex = index;
            breakTime = 0f;
            shakeTime = -1f;
            if (shardLeft == null) shardLeft = CreateShard("Hammer shard left", 0);
            if (shardRight == null) shardRight = CreateShard("Hammer shard right", 1);
            foreach (var shard in new[] { shardLeft, shardRight })
            {
                shard.sprite = pips[index].sprite;
                shard.rectTransform.sizeDelta = new Vector2(pipSize, pipSize);
                shard.gameObject.SetActive(true);
                shard.rectTransform.SetAsLastSibling();
            }
        }

        private void AnimateHammer(float dt)
        {
            float now = Time.unscaledTime;
            bool spentOut = lastLeft == 0;

            // A click with no smash left: the empty slot refuses with a shake
            if (spentOut && !IsBreaking && Time.timeScale > 0f && Input.GetMouseButtonDown(0)) shakeTime = 0f;

            for (int i = 0; i < pips.Count; i++)
            {
                if (!pips[i].gameObject.activeSelf) continue;
                var rect = pips[i].rectTransform;
                if (i < lastLeft)
                {
                    // Loaded: a slow breathing pulse
                    float wave = 0.5f + 0.5f * Mathf.Sin(now * 5f);
                    float scale = 1f + 0.12f * wave;
                    rect.localScale = Vector3.one * scale;
                    pips[i].color = Color.Lerp(fullColor, new Color(1f, 0.85f, 0.3f), wave * 0.6f);
                    rect.anchoredPosition = Home(i) - new Vector2((scale - 1f) * pipSize * 0.5f, 0f);
                    continue;
                }

                // Spent: the empty slot fades in once the halves have flown off
                Color slot = HammerSpentColor;
                if (i == brokenIndex && IsBreaking)
                    slot.a *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, BreakDuration, breakTime));
                Vector2 offset = new Vector2(pipSize * 0.075f, 0f); // keeps the 0.85 slot centred
                rect.localScale = Vector3.one * 0.85f;
                if (shakeTime >= 0f && shakeTime < ShakeDuration)
                {
                    float fade = 1f - shakeTime / ShakeDuration;
                    offset.x = Mathf.Sin(shakeTime * 70f) * 9f * fade;
                    slot = Color.Lerp(slot, HammerDeniedColor, fade);
                }
                pips[i].color = slot;
                rect.anchoredPosition = Home(i) + offset;
            }

            if (IsBreaking)
            {
                float k = breakTime / BreakDuration;
                MoveShard(shardLeft, -1f, k);
                MoveShard(shardRight, 1f, k);
                breakTime += dt;
                if (!IsBreaking)
                {
                    shardLeft.gameObject.SetActive(false);
                    shardRight.gameObject.SetActive(false);
                }
            }
            if (shakeTime >= 0f) shakeTime = shakeTime + dt < ShakeDuration ? shakeTime + dt : -1f;
        }

        // side -1 = left half, +1 = right half; k runs 0..1 over the break
        private void MoveShard(Image shard, float side, float k)
        {
            var rect = shard.rectTransform;
            rect.anchoredPosition = Home(brokenIndex) + new Vector2(pipSize * 0.5f + side * 38f * k, 14f * k - 60f * k * k);
            rect.localRotation = Quaternion.Euler(0f, 0f, -side * 55f * k);
            rect.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(Mathf.Min(k * 4f, 1f) * Mathf.PI * 0.5f) * (1f - k));
            // A white flash at the moment of impact, then the gold halves fade as they fall
            Color c = Color.Lerp(Color.white, fullColor, Mathf.Clamp01(k * 3f));
            c.a = 1f - k * k;
            shard.color = c;
        }

        private Image CreateShard(string name, int fillOrigin)
        {
            var shard = CreatePip(0);
            shard.name = name;
            shard.type = Image.Type.Filled;
            shard.fillMethod = Image.FillMethod.Horizontal;
            shard.fillOrigin = fillOrigin;
            shard.fillAmount = 0.5f;
            shard.rectTransform.pivot = new Vector2(0.5f, 0.5f); // halves spin about the icon's centre
            shard.gameObject.SetActive(false);
            return shard;
        }

        // Overlay canvas works in screen pixels; the offset is scaled like the rest of the HUD
        private void FollowCursor()
        {
            PositionPips(Input.mousePosition);
        }

        private void PositionPips(Vector2 screenPosition)
        {
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            if (canvas == null || pipRow == null) return;
            var root = canvas.rootCanvas.transform as RectTransform;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPosition, uiCamera, out Vector2 cursor)) return;
            transform.position = root.TransformPoint(cursor + cursorOffset);

            // Clamp the visible symbols, rather than the old fixed-size row, inside the canvas.
            Bounds bounds = new Bounds();
            bool found = false;
            foreach (var pip in pips)
            {
                if (!pip.gameObject.activeSelf) continue;
                pip.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Vector3 point = root.InverseTransformPoint(corner);
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                }
            }
            if (!found) return;
            Rect safe = root.rect;
            Vector2 shift = new Vector2(
                Mathf.Max(0f, safe.xMin + 8f - bounds.min.x) - Mathf.Max(0f, bounds.max.x - safe.xMax + 8f),
                Mathf.Max(0f, safe.yMin + 8f - bounds.min.y) - Mathf.Max(0f, bounds.max.y - safe.yMax + 8f));
            transform.position += root.TransformVector(shift);
        }

        private Image CreatePip(int index)
        {
            var go = new GameObject("Pip" + index, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(pipRow, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(pipSize, pipSize);
            rect.anchoredPosition = new Vector2(index * (pipSize + pipSpacing), 0f);

            var img = go.GetComponent<Image>();
            img.sprite = pipSprite;
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }
    }
}
