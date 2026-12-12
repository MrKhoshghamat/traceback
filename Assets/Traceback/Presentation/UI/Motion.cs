using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // Small code-only tween helper. Animations never block input: they change only visual values and always land on the end state.
    public static class Motion
    {
        // When false, every call applies its end state at once.
        public static bool Enabled = true;

        private const float FloatRise = 80f;
        private const float FloatSeconds = 0.6f;
        private const float Overshoot = 1.70158f;

        public static float EaseOutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        public static float EaseOutBack(float t)
        {
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + (Overshoot + 1f) * u * u * u + Overshoot * u * u;
        }

        // Changes alpha only; never changes interactable or blocksRaycasts.
        public static void Fade(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null)
            {
                return;
            }

            if (!CanAnimate())
            {
                group.alpha = to;
                return;
            }

            Start(group, "fade", 0f, duration, EaseOutCubic, null, e => group.alpha = Mathf.LerpUnclamped(from, to, e), () => group.alpha = to, true);
        }

        // Starts at the layout position plus offset and eases back. The layout position is read on the first frame of the tween.
        public static void SlideIn(RectTransform rt, Vector2 offset, float duration, float delay)
        {
            if (rt == null || !CanAnimate())
            {
                return;
            }

            Vector3 home = Vector3.zero;
            Vector3 start = Vector3.zero;
            Start(rt, "slide", delay, duration, EaseOutCubic,
                () =>
                {
                    home = rt.localPosition;
                    start = home + new Vector3(offset.x, offset.y, 0f);
                },
                e => rt.localPosition = Vector3.LerpUnclamped(start, home, e),
                () => rt.localPosition = home,
                false);
        }

        public static void Value(UnityEngine.Object owner, string channel, float from, float to, float duration, Action<float> apply)
        {
            if (apply == null)
            {
                return;
            }

            if (!CanAnimate() || owner == null)
            {
                apply(to);
                return;
            }

            Start(owner, channel, 0f, duration, EaseOutCubic, null, e => apply(Mathf.LerpUnclamped(from, to, e)), () => apply(to), true);
        }

        // Scale 1 to scale to 1 with an overshoot; always ends at exactly Vector3.one.
        public static void Pop(RectTransform rt, float scale, float duration)
        {
            if (rt == null)
            {
                return;
            }

            if (!CanAnimate())
            {
                rt.localScale = Vector3.one;
                return;
            }

            Start(rt, "pop", 0f, duration, t => t,
                null,
                t =>
                {
                    float s = t < 0.5f
                        ? Mathf.LerpUnclamped(1f, scale, EaseOutBack(t * 2f))
                        : Mathf.LerpUnclamped(scale, 1f, EaseOutBack((t - 0.5f) * 2f));
                    rt.localScale = new Vector3(s, s, 1f);
                },
                () => rt.localScale = Vector3.one,
                true);
        }

        // A label that rises 80 canvas units and fades out in 0.6 s, then destroys itself.
        public static void FloatText(RectTransform parent, TMP_FontAsset font, string text, Color color, Vector2 anchoredPosition, float size)
        {
            if (parent == null || !CanAnimate())
            {
                return;
            }

            TMP_Text label = Ui.Label("FloatText", parent, font, size, color, TextAlignmentOptions.Center);
            label.text = text;
            label.raycastTarget = false;
            RectTransform rt = label.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(800f, Mathf.Ceil(size * Ui.MinLineHeightFactor));
            rt.anchoredPosition = anchoredPosition;
            label.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            GameObject go = label.gameObject;
            Start(label, "float", 0f, FloatSeconds, t => t,
                null,
                t =>
                {
                    rt.anchoredPosition = anchoredPosition + new Vector2(0f, FloatRise * EaseOutCubic(t));
                    label.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
                },
                () => UnityEngine.Object.Destroy(go),
                true);
        }

        private static bool CanAnimate()
        {
            return Enabled && Application.isPlaying;
        }

        private static void Start(UnityEngine.Object target, string channel, float delay, float duration, Func<float, float> ease, Action begin, Action<float> step, Action finish, bool applyNow)
        {
            var tween = new Tween
            {
                Target = target,
                Channel = channel,
                Delay = Mathf.Max(0f, delay),
                Duration = Mathf.Max(0.0001f, duration),
                Ease = ease,
                Begin = begin,
                Step = step,
                Finish = finish
            };

            MotionRunner.Instance.Add(tween);
            if (applyNow && tween.Delay <= 0f && !tween.Advance(0f))
            {
                tween.Dead = true;
            }
        }

        internal sealed class Tween
        {
            public UnityEngine.Object Target;
            public string Channel;
            public float Delay;
            public float Duration;
            public Func<float, float> Ease;
            public Action Begin;
            public Action<float> Step;
            public Action Finish;
            public bool Started;
            public bool Dead;
            private float _elapsed;

            // Returns false when the tween is finished or dropped.
            public bool Advance(float dt)
            {
                if (Dead || Target == null)
                {
                    return false;
                }

                try
                {
                    if (!Started)
                    {
                        Delay -= dt;
                        if (Delay > 0f)
                        {
                            return true;
                        }

                        Started = true;
                        if (Begin != null)
                        {
                            Begin();
                        }

                        dt = 0f;
                    }

                    return Run(dt);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    return false;
                }
            }

            private bool Run(float dt)
            {
                _elapsed += dt;
                if (_elapsed >= Duration)
                {
                    Finish();
                    return false;
                }

                Step(Ease(_elapsed / Duration));
                return true;
            }
        }
    }

    internal sealed class MotionRunner : MonoBehaviour
    {
        private static MotionRunner _instance;

        private readonly List<Motion.Tween> _active = new List<Motion.Tween>();
        private readonly List<Motion.Tween> _pending = new List<Motion.Tween>();

        public static MotionRunner Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("Motion");
                    go.hideFlags = HideFlags.HideInHierarchy;
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<MotionRunner>();
                }

                return _instance;
            }
        }

        // A new tween on the same target and channel replaces the old one.
        public void Add(Motion.Tween tween)
        {
            Replace(_active, tween);
            Replace(_pending, tween);
            _pending.Add(tween);
        }

        private static void Replace(List<Motion.Tween> list, Motion.Tween tween)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (!list[i].Dead && ReferenceEquals(list[i].Target, tween.Target) && list[i].Channel == tween.Channel)
                {
                    list[i].Dead = true;
                }
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _active.AddRange(_pending);
            _pending.Clear();

            for (int i = 0; i < _active.Count; i++)
            {
                Motion.Tween tween = _active[i];
                if (!tween.Advance(dt))
                {
                    tween.Dead = true;
                }
            }

            _active.RemoveAll(t => t.Dead);
        }
    }
}
