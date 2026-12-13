using System.Collections.Generic;
using UnityEngine;

namespace Cinderport
{
    /// <summary>
    /// Procedural pixel-art ambient weather for Cinderport areas.
    /// Area 0: City Harbor (gliding seagulls, drifting coastal leaves, warm lantern fireflies).
    /// Area 1: West Kiln Arena (rising furnace sparks, drifting ash flakes, glowing heat streaks).
    /// Area 2: East Tide Shrine Arena (bioluminescent droplets, low tidal mist, shimmering sea glints).
    /// Generates all tiny pixel sprites at runtime with no external asset dependencies.
    /// </summary>
    public sealed class HarborWeather : MonoBehaviour
    {
        private const float PixelsPerUnit = 16f;
        private const float MaxDeltaTime = 0.05f;
        private const string SortingLayerDefault = "Default";

        private const int OrderGullShadow = -40;
        private const int OrderLowAmbient = 5;
        private const int OrderMidAmbient = 28;
        private const int OrderHighAmbient = 32;
        private const int OrderAccent = 35;
        private const int OrderSeagull = 40;

        private enum MoteKind
        {
            HarborLeaf,
            HarborFirefly,
            KilnSpark,
            KilnAsh,
            KilnStreak,
            TideDroplet,
            TideMist,
            TideGlint
        }

        private struct Mote
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public MoteKind Kind;
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Age;
            public float Lifetime;
            public float Phase;
            public float Freq;
            public float Amp;
            public float BaseAlpha;
            public float Scale;
            public Color ColorStart;
            public Color ColorEnd;
            public float AnimTimer;
            public float AnimInterval;
            public bool FrameToggle;
        }

        private struct Gull
        {
            public Transform BodyTransform;
            public SpriteRenderer BodyRenderer;
            public Transform ShadowTransform;
            public SpriteRenderer ShadowRenderer;
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float BobPhase;
            public float BobFreq;
            public float BobAmp;
            public float FlapTimer;
            public float GlideTimer;
            public int FlapsRemaining;
            public int WingStep;
            public bool IsGliding;
        }

        private readonly List<Object> _ownedAssets = new List<Object>(24);
        private readonly System.Random _rng = new System.Random();

        private bool _assetsReady;
        private bool _active;
        private int _currentArea;
        private Rect _bounds;
        private float _simTime;

        private Transform _root;
        private Mote[] _motes;
        private Gull[] _gulls;

        private Material _sharedMaterial;
        private Sprite[] _gullSprites;
        private Sprite _gullShadowSprite;
        private Sprite[] _leafSprites;
        private Sprite _glowMoteSprite;
        private Sprite _sparkDotSprite;
        private Sprite _ashFlakeSprite;
        private Sprite _ashSpeckSprite;
        private Sprite _heatStreakSprite;
        private Sprite _dropletSprite;
        private Sprite _bubbleSprite;
        private Sprite _mistWispSprite;
        private Sprite _starGlintSprite;

        /// <summary>
        /// Starts or switches the ambient weather for the specified area and world XY bounds.
        /// </summary>
        public void Begin(int area, Rect bounds)
        {
            EnsureAssets();
            ClearParticles();

            _currentArea = (area >= 0 && area <= 2) ? area : 0;
            _bounds = NormalizeBounds(bounds, _currentArea);
            _simTime = 0f;

            GameObject rootObj = new GameObject("HarborWeather_Particles");
            _root = rootObj.transform;
            _root.SetParent(transform, false);
            _root.localPosition = Vector3.zero;
            _root.localRotation = Quaternion.identity;
            _root.localScale = Vector3.one;

            switch (_currentArea)
            {
                case 0:
                    BuildHarborWeather();
                    break;
                case 1:
                    BuildKilnWeather();
                    break;
                case 2:
                    BuildTideShrineWeather();
                    break;
            }

            _active = true;
            UpdateVisuals(0f);
        }

        private void Update()
        {
            if (!_active)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (dt > MaxDeltaTime)
            {
                dt = MaxDeltaTime;
            }

            _simTime += dt;
            UpdateVisuals(dt);
        }

        private void OnDestroy()
        {
            ClearParticles();

            for (int i = 0; i < _ownedAssets.Count; i++)
            {
                Object asset = _ownedAssets[i];
                if (asset != null)
                {
                    Destroy(asset);
                }
            }

            _ownedAssets.Clear();
            _sharedMaterial = null;
            _gullSprites = null;
            _leafSprites = null;
            _assetsReady = false;
        }

        private void ClearParticles()
        {
            _active = false;
            _motes = null;
            _gulls = null;

            if (_root != null)
            {
                _root.gameObject.SetActive(false);
                Destroy(_root.gameObject);
                _root = null;
            }
        }

        private Rect NormalizeBounds(Rect bounds, int area)
        {
            float w = Mathf.Abs(bounds.width);
            float h = Mathf.Abs(bounds.height);

            if (w < 1f || h < 1f)
            {
                w = (area == 0) ? 30f : 16f;
                h = (area == 0) ? 18f : 9f;
                Vector3 pos = transform.position;
                return new Rect(pos.x - w * 0.5f, pos.y - h * 0.5f, w, h);
            }

            float xMin = Mathf.Min(bounds.xMin, bounds.xMax);
            float yMin = Mathf.Min(bounds.yMin, bounds.yMax);
            return new Rect(xMin, yMin, w, h);
        }

        private void BuildHarborWeather()
        {
            float areaFactor = Mathf.Clamp((_bounds.width * _bounds.height) / 540f, 0.45f, 1.5f);
            int gullCount = Mathf.Clamp(Mathf.RoundToInt(4f * areaFactor), 2, 6);
            int leafCount = Mathf.Clamp(Mathf.RoundToInt(16f * areaFactor), 8, 24);
            int fireflyCount = Mathf.Clamp(Mathf.RoundToInt(16f * areaFactor), 8, 24);

            _gulls = new Gull[gullCount];
            for (int i = 0; i < gullCount; i++)
            {
                _gulls[i] = CreateGull(i, true);
            }

            _motes = new Mote[leafCount + fireflyCount];
            int idx = 0;
            for (int i = 0; i < leafCount; i++)
            {
                _motes[idx++] = CreateMote(MoteKind.HarborLeaf, true);
            }

            for (int i = 0; i < fireflyCount; i++)
            {
                _motes[idx++] = CreateMote(MoteKind.HarborFirefly, true);
            }
        }

        private void BuildKilnWeather()
        {
            float areaFactor = Mathf.Clamp((_bounds.width * _bounds.height) / 144f, 0.55f, 1.6f);
            int sparkCount = Mathf.Clamp(Mathf.RoundToInt(18f * areaFactor), 10, 28);
            int ashCount = Mathf.Clamp(Mathf.RoundToInt(18f * areaFactor), 10, 28);
            int streakCount = Mathf.Clamp(Mathf.RoundToInt(7f * areaFactor), 4, 12);

            _gulls = null;
            _motes = new Mote[sparkCount + ashCount + streakCount];
            int idx = 0;

            for (int i = 0; i < sparkCount; i++)
            {
                _motes[idx++] = CreateMote(MoteKind.KilnSpark, true);
            }

            for (int i = 0; i < ashCount; i++)
            {
                _motes[idx++] = CreateMote(MoteKind.KilnAsh, true);
            }

            for (int i = 0; i < streakCount; i++)
            {
                _motes[idx++] = CreateMote(MoteKind.KilnStreak, true);
            }
        }

        private void BuildTideShrineWeather()
        {
            float areaFactor = Mathf.Clamp((_bounds.width * _bounds.height) / 144f, 0.55f, 1.6f);
            int dropletCount = Mathf.Clamp(Mathf.RoundToInt(20f * areaFactor), 10, 30);
            int mistCount = Mathf.Clamp(Mathf.RoundToInt(14f * areaFactor), 8, 22);
            int glintCount = Mathf.Clamp(Mathf.RoundToInt(11f * areaFactor), 6, 18);

            _gulls = null;
            _motes = new Mote[dropletCount + mistCount + glintCount];
            int idx = 0;

            for (int i = 0; i < dropletCount; i++)
            {
                _motes[idx++] = CreateMote(MoteKind.TideDroplet, true);
            }

            for (int i = 0; i < mistCount; i++)
            {
                _motes[idx++] = CreateMote(MoteKind.TideMist, true);
            }

            for (int i = 0; i < glintCount; i++)
            {
                _motes[idx++] = CreateMote(MoteKind.TideGlint, true);
            }
        }

        private Gull CreateGull(int index, bool prewarm)
        {
            GameObject bodyObj = new GameObject("Seagull_" + index);
            bodyObj.transform.SetParent(_root, false);
            SpriteRenderer bodySr = ConfigureRenderer(bodyObj, _gullSprites[1], OrderSeagull);

            GameObject shadowObj = new GameObject("SeagullShadow_" + index);
            shadowObj.transform.SetParent(_root, false);
            SpriteRenderer shadowSr = ConfigureRenderer(shadowObj, _gullShadowSprite, OrderGullShadow);

            Gull gull = new Gull
            {
                BodyTransform = bodyObj.transform,
                BodyRenderer = bodySr,
                ShadowTransform = shadowObj.transform,
                ShadowRenderer = shadowSr
            };

            ResetGull(ref gull, prewarm);
            return gull;
        }

        private void ResetGull(ref Gull gull, bool prewarm)
        {
            bool flyRight = NextFloat() < 0.72f;
            float speedX = NextRange(1.25f, 2.05f) * (flyRight ? 1f : -1f);
            float speedY = NextRange(0.22f, 0.58f) * (NextFloat() < 0.65f ? 1f : -1f);
            float margin = 1.6f;

            if (prewarm)
            {
                gull.X = NextRange(_bounds.xMin - margin * 0.5f, _bounds.xMax + margin * 0.5f);
                gull.Y = NextRange(_bounds.yMin + _bounds.height * 0.12f, _bounds.yMax - _bounds.height * 0.08f);
            }
            else
            {
                gull.X = flyRight ? (_bounds.xMin - margin) : (_bounds.xMax + margin);
                gull.Y = NextRange(_bounds.yMin + _bounds.height * 0.1f, _bounds.yMax - _bounds.height * 0.1f);
            }

            gull.Vx = speedX;
            gull.Vy = speedY;
            gull.BobPhase = NextRange(0f, Mathf.PI * 2f);
            gull.BobFreq = NextRange(1.1f, 1.7f);
            gull.BobAmp = NextRange(0.08f, 0.16f);
            gull.IsGliding = NextFloat() < 0.6f;
            gull.GlideTimer = NextRange(1.4f, 3.2f);
            gull.FlapsRemaining = NextInt(2, 5);
            gull.FlapTimer = NextRange(0.08f, 0.18f);
            gull.WingStep = gull.IsGliding ? 1 : 0;

            gull.BodyRenderer.flipX = !flyRight;
            gull.BodyTransform.localScale = Vector3.one * NextRange(0.92f, 1.08f);
        }

        private Mote CreateMote(MoteKind kind, bool prewarm)
        {
            GameObject go = new GameObject(kind.ToString());
            go.transform.SetParent(_root, false);

            Sprite sprite;
            int sortingOrder;
            SelectMoteSpriteAndOrder(kind, out sprite, out sortingOrder);
            SpriteRenderer sr = ConfigureRenderer(go, sprite, sortingOrder);

            Mote mote = new Mote
            {
                Transform = go.transform,
                Renderer = sr,
                Kind = kind
            };

            ResetMote(ref mote, prewarm);
            return mote;
        }

        private void SelectMoteSpriteAndOrder(MoteKind kind, out Sprite sprite, out int order)
        {
            switch (kind)
            {
                case MoteKind.HarborLeaf:
                    sprite = _leafSprites[0];
                    order = OrderHighAmbient;
                    break;
                case MoteKind.HarborFirefly:
                    sprite = (NextFloat() < 0.72f) ? _glowMoteSprite : _sparkDotSprite;
                    order = OrderMidAmbient + 2;
                    break;
                case MoteKind.KilnSpark:
                    sprite = (NextFloat() < 0.55f) ? _sparkDotSprite : _glowMoteSprite;
                    order = OrderHighAmbient;
                    break;
                case MoteKind.KilnAsh:
                    sprite = (NextFloat() < 0.6f) ? _ashFlakeSprite : _ashSpeckSprite;
                    order = (NextFloat() < 0.45f) ? OrderLowAmbient : OrderMidAmbient;
                    break;
                case MoteKind.KilnStreak:
                    sprite = _heatStreakSprite;
                    order = OrderAccent;
                    break;
                case MoteKind.TideDroplet:
                    sprite = (NextFloat() < 0.65f) ? _dropletSprite : _bubbleSprite;
                    order = OrderHighAmbient;
                    break;
                case MoteKind.TideMist:
                    sprite = _mistWispSprite;
                    order = OrderLowAmbient;
                    break;
                default:
                    sprite = _starGlintSprite;
                    order = OrderAccent;
                    break;
            }
        }

        private void ResetMote(ref Mote mote, bool prewarm)
        {
            mote.Phase = NextRange(0f, Mathf.PI * 2f);
            mote.AnimTimer = 0f;
            mote.FrameToggle = NextFloat() < 0.5f;

            switch (mote.Kind)
            {
                case MoteKind.HarborLeaf:
                    mote.Lifetime = NextRange(5.5f, 10.0f);
                    mote.X = prewarm
                        ? NextRange(_bounds.xMin, _bounds.xMax)
                        : (NextFloat() < 0.65f
                            ? _bounds.xMin - 0.5f
                            : NextRange(_bounds.xMin, _bounds.xMax));
                    mote.Y = prewarm
                        ? NextRange(_bounds.yMin, _bounds.yMax)
                        : (mote.X < _bounds.xMin
                            ? NextRange(_bounds.yMin + _bounds.height * 0.2f, _bounds.yMax)
                            : _bounds.yMax + 0.4f);
                    mote.Vx = NextRange(0.55f, 1.15f);
                    mote.Vy = NextRange(-0.42f, -0.18f);
                    mote.Freq = NextRange(2.1f, 3.6f);
                    mote.Amp = NextRange(0.22f, 0.45f);
                    mote.BaseAlpha = NextRange(0.62f, 0.86f);
                    mote.Scale = NextRange(0.9f, 1.1f);
                    mote.AnimInterval = NextRange(0.32f, 0.52f);
                    mote.ColorStart = PickHarborLeafColor();
                    mote.ColorEnd = mote.ColorStart;
                    mote.Renderer.sprite = _leafSprites[mote.FrameToggle ? 1 : 0];
                    break;

                case MoteKind.HarborFirefly:
                    mote.Lifetime = NextRange(4.8f, 9.2f);
                    mote.X = NextRange(_bounds.xMin + 0.4f, _bounds.xMax - 0.4f);
                    mote.Y = NextRange(_bounds.yMin + 0.4f, _bounds.yMax - 0.4f);
                    mote.Vx = NextRange(-0.18f, 0.22f);
                    mote.Vy = NextRange(0.05f, 0.24f);
                    mote.Freq = NextRange(1.4f, 2.8f);
                    mote.Amp = NextRange(0.28f, 0.58f);
                    mote.BaseAlpha = NextRange(0.58f, 0.88f);
                    mote.Scale = NextRange(0.85f, 1.15f);
                    mote.AnimInterval = 0f;
                    mote.ColorStart = PickFireflyColor();
                    mote.ColorEnd = new Color(1.00f, 0.78f, 0.36f, 1f);
                    break;

                case MoteKind.KilnSpark:
                    mote.Lifetime = NextRange(2.2f, 4.6f);
                    mote.X = NextRange(_bounds.xMin + 0.2f, _bounds.xMax - 0.2f);
                    mote.Y = prewarm
                        ? NextRange(_bounds.yMin, _bounds.yMax)
                        : NextRange(_bounds.yMin - 0.3f, _bounds.yMin + _bounds.height * 0.45f);
                    mote.Vx = NextRange(-0.35f, 0.55f);
                    mote.Vy = NextRange(0.85f, 1.85f);
                    mote.Freq = NextRange(3.2f, 6.2f);
                    mote.Amp = NextRange(0.35f, 0.85f);
                    mote.BaseAlpha = NextRange(0.78f, 0.98f);
                    mote.Scale = NextRange(0.85f, 1.15f);
                    mote.AnimInterval = 0f;
                    mote.ColorStart = (NextFloat() < 0.45f)
                        ? new Color(1.00f, 0.94f, 0.66f, 1f)
                        : new Color(1.00f, 0.66f, 0.24f, 1f);
                    mote.ColorEnd = new Color(0.84f, 0.24f, 0.08f, 1f);
                    break;

                case MoteKind.KilnAsh:
                    mote.Lifetime = NextRange(4.5f, 8.2f);
                    mote.X = NextRange(_bounds.xMin, _bounds.xMax);
                    mote.Y = prewarm
                        ? NextRange(_bounds.yMin, _bounds.yMax)
                        : NextRange(_bounds.yMin - 0.4f, _bounds.yMin + _bounds.height * 0.5f);
                    mote.Vx = NextRange(0.12f, 0.48f);
                    mote.Vy = NextRange(0.22f, 0.58f);
                    mote.Freq = NextRange(1.4f, 2.7f);
                    mote.Amp = NextRange(0.25f, 0.55f);
                    mote.BaseAlpha = NextRange(0.42f, 0.68f);
                    mote.Scale = NextRange(0.85f, 1.2f);
                    mote.AnimInterval = 0f;
                    mote.ColorStart = PickKilnAshColor();
                    mote.ColorEnd = new Color(0.28f, 0.24f, 0.24f, 1f);
                    break;

                case MoteKind.KilnStreak:
                    mote.Lifetime = NextRange(1.1f, 2.1f);
                    mote.X = NextRange(_bounds.xMin + 0.3f, _bounds.xMax - 0.3f);
                    mote.Y = prewarm
                        ? NextRange(_bounds.yMin, _bounds.yMax)
                        : NextRange(_bounds.yMin - 0.2f, _bounds.yMin + _bounds.height * 0.35f);
                    mote.Vx = NextRange(-0.18f, 0.34f);
                    mote.Vy = NextRange(2.1f, 3.2f);
                    mote.Freq = NextRange(5.0f, 8.0f);
                    mote.Amp = NextRange(0.2f, 0.45f);
                    mote.BaseAlpha = NextRange(0.68f, 0.92f);
                    mote.Scale = NextRange(0.9f, 1.15f);
                    mote.AnimInterval = 0f;
                    mote.ColorStart = new Color(1.00f, 0.88f, 0.48f, 1f);
                    mote.ColorEnd = new Color(0.95f, 0.36f, 0.12f, 1f);
                    break;

                case MoteKind.TideDroplet:
                    mote.Lifetime = NextRange(3.8f, 7.2f);
                    mote.X = NextRange(_bounds.xMin + 0.3f, _bounds.xMax - 0.3f);
                    mote.Y = prewarm
                        ? NextRange(_bounds.yMin, _bounds.yMax)
                        : NextRange(_bounds.yMin - 0.2f, _bounds.yMin + _bounds.height * 0.55f);
                    mote.Vx = NextRange(-0.14f, 0.18f);
                    mote.Vy = NextRange(0.32f, 0.72f);
                    mote.Freq = NextRange(1.6f, 3.0f);
                    mote.Amp = NextRange(0.22f, 0.46f);
                    mote.BaseAlpha = NextRange(0.62f, 0.90f);
                    mote.Scale = NextRange(0.85f, 1.12f);
                    mote.AnimInterval = 0f;
                    mote.ColorStart = PickTideDropletColor();
                    mote.ColorEnd = new Color(0.76f, 0.98f, 1.00f, 1f);
                    break;

                case MoteKind.TideMist:
                    mote.Lifetime = NextRange(6.0f, 10.5f);
                    mote.X = prewarm
                        ? NextRange(_bounds.xMin, _bounds.xMax)
                        : _bounds.xMin - 0.5f;
                    mote.Y = NextRange(_bounds.yMin + 0.3f, _bounds.yMax - 0.3f);
                    mote.Vx = NextRange(0.28f, 0.58f);
                    mote.Vy = NextRange(-0.06f, 0.12f);
                    mote.Freq = NextRange(0.8f, 1.5f);
                    mote.Amp = NextRange(0.14f, 0.28f);
                    mote.BaseAlpha = NextRange(0.18f, 0.32f);
                    mote.Scale = NextRange(1.1f, 1.6f);
                    mote.AnimInterval = 0f;
                    mote.ColorStart = new Color(0.62f, 0.92f, 0.96f, 1f);
                    mote.ColorEnd = new Color(0.42f, 0.78f, 0.90f, 1f);
                    break;

                case MoteKind.TideGlint:
                    mote.Lifetime = NextRange(2.4f, 4.4f);
                    mote.X = NextRange(_bounds.xMin + 0.3f, _bounds.xMax - 0.3f);
                    mote.Y = NextRange(_bounds.yMin + 0.3f, _bounds.yMax - 0.3f);
                    mote.Vx = NextRange(-0.08f, 0.12f);
                    mote.Vy = NextRange(-0.12f, 0.16f);
                    mote.Freq = NextRange(2.6f, 4.4f);
                    mote.Amp = NextRange(0.08f, 0.18f);
                    mote.BaseAlpha = NextRange(0.60f, 0.88f);
                    mote.Scale = NextRange(0.8f, 1.1f);
                    mote.AnimInterval = 0f;
                    mote.ColorStart = new Color(0.82f, 1.00f, 0.98f, 1f);
                    mote.ColorEnd = new Color(0.42f, 0.88f, 0.98f, 1f);
                    break;
            }

            mote.Age = prewarm ? NextRange(0f, mote.Lifetime) : 0f;
            mote.Transform.localScale = Vector3.one * mote.Scale;
        }

        private void UpdateVisuals(float dt)
        {
            float zBase = transform.position.z;

            if (_gulls != null)
            {
                for (int i = 0; i < _gulls.Length; i++)
                {
                    UpdateGull(ref _gulls[i], dt, zBase);
                }
            }

            if (_motes != null)
            {
                for (int i = 0; i < _motes.Length; i++)
                {
                    UpdateMote(ref _motes[i], dt, zBase);
                }
            }
        }

        private void UpdateGull(ref Gull gull, float dt, float zBase)
        {
            gull.X += gull.Vx * dt;
            gull.Y += gull.Vy * dt;

            float margin = 2.0f;
            if (gull.X < _bounds.xMin - margin ||
                gull.X > _bounds.xMax + margin ||
                gull.Y < _bounds.yMin - margin ||
                gull.Y > _bounds.yMax + margin)
            {
                ResetGull(ref gull, false);
            }

            if (dt > 0f)
            {
                if (gull.IsGliding)
                {
                    gull.GlideTimer -= dt;
                    if (gull.GlideTimer <= 0f)
                    {
                        gull.IsGliding = false;
                        gull.FlapsRemaining = NextInt(2, 5);
                        gull.FlapTimer = 0.11f;
                        gull.WingStep = 0;
                    }
                }
                else
                {
                    gull.FlapTimer -= dt;
                    if (gull.FlapTimer <= 0f)
                    {
                        gull.FlapTimer = 0.13f;
                        gull.WingStep = (gull.WingStep + 1) & 3;
                        if (gull.WingStep == 1)
                        {
                            gull.FlapsRemaining--;
                            if (gull.FlapsRemaining <= 0)
                            {
                                gull.IsGliding = true;
                                gull.GlideTimer = NextRange(1.6f, 3.6f);
                            }
                        }
                    }
                }
            }

            int spriteIndex;
            if (gull.IsGliding)
            {
                spriteIndex = 1;
            }
            else
            {
                // 0 = Up, 1 = Level, 2 = Down, 3 = Level
                spriteIndex = (gull.WingStep == 3) ? 1 : gull.WingStep;
            }

            gull.BodyRenderer.sprite = _gullSprites[spriteIndex];

            float bob = Mathf.Sin(_simTime * gull.BobFreq + gull.BobPhase) * gull.BobAmp;
            float drawY = gull.Y + bob;
            gull.BodyTransform.position = new Vector3(gull.X, drawY, zBase);

            float shadowX = gull.X + 0.32f;
            float shadowY = gull.Y - 0.62f - bob * 0.25f;
            gull.ShadowTransform.position = new Vector3(shadowX, shadowY, zBase);

            float edgeFade = ComputeBoundsFade(gull.X, gull.Y, 1.35f);
            gull.BodyRenderer.color = new Color(1f, 1f, 1f, 0.94f * edgeFade);
            gull.ShadowRenderer.color = new Color(0.08f, 0.11f, 0.16f, 0.22f * edgeFade);
        }

        private void UpdateMote(ref Mote mote, float dt, float zBase)
        {
            mote.Age += dt;

            float pad = 1.0f;
            if (mote.Age >= mote.Lifetime ||
                mote.X < _bounds.xMin - pad ||
                mote.X > _bounds.xMax + pad ||
                mote.Y < _bounds.yMin - pad ||
                mote.Y > _bounds.yMax + pad)
            {
                ResetMote(ref mote, false);
            }

            float t = Mathf.Clamp01(mote.Age / mote.Lifetime);
            float wave = Mathf.Sin(_simTime * mote.Freq + mote.Phase);
            float waveCos = Mathf.Cos(_simTime * (mote.Freq * 0.65f) + mote.Phase);

            float dx = mote.Vx;
            float dy = mote.Vy;

            switch (mote.Kind)
            {
                case MoteKind.HarborLeaf:
                    dx += wave * mote.Amp;
                    dy += waveCos * (mote.Amp * 0.35f);
                    if (mote.AnimInterval > 0f)
                    {
                        mote.AnimTimer += dt;
                        if (mote.AnimTimer >= mote.AnimInterval)
                        {
                            mote.AnimTimer -= mote.AnimInterval;
                            mote.FrameToggle = !mote.FrameToggle;
                            mote.Renderer.sprite = _leafSprites[mote.FrameToggle ? 1 : 0];
                        }
                    }
                    break;

                case MoteKind.HarborFirefly:
                    dx += wave * mote.Amp;
                    dy += waveCos * (mote.Amp * 0.72f);
                    break;

                case MoteKind.KilnSpark:
                    dx += wave * mote.Amp + Mathf.Sin(_simTime * 0.9f + mote.Y * 0.4f) * 0.25f;
                    dy += Mathf.Abs(waveCos) * 0.25f;
                    break;

                case MoteKind.KilnAsh:
                    dx += wave * mote.Amp;
                    dy += waveCos * (mote.Amp * 0.35f);
                    break;

                case MoteKind.KilnStreak:
                    dx += wave * mote.Amp;
                    break;

                case MoteKind.TideDroplet:
                    dx += wave * mote.Amp;
                    dy += waveCos * 0.08f;
                    break;

                case MoteKind.TideMist:
                    dy += wave * mote.Amp;
                    break;

                case MoteKind.TideGlint:
                    dx += wave * mote.Amp;
                    dy += waveCos * mote.Amp;
                    break;
            }

            mote.X += dx * dt;
            mote.Y += dy * dt;
            mote.Transform.position = new Vector3(mote.X, mote.Y, zBase);

            float lifeFade = ComputeLifetimeFade(t);
            float boundsFade = ComputeBoundsFade(mote.X, mote.Y, 0.75f);
            float pulse = 1f;

            if (mote.Kind == MoteKind.HarborFirefly)
            {
                pulse = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(_simTime * (mote.Freq * 1.35f) + mote.Phase));
            }
            else if (mote.Kind == MoteKind.KilnSpark || mote.Kind == MoteKind.KilnStreak)
            {
                pulse = 0.70f + 0.30f * (0.5f + 0.5f * Mathf.Sin(_simTime * 11.0f + mote.Phase));
            }
            else if (mote.Kind == MoteKind.TideDroplet)
            {
                pulse = 0.68f + 0.32f * (0.5f + 0.5f * Mathf.Sin(_simTime * 3.1f + mote.Phase));
            }
            else if (mote.Kind == MoteKind.TideGlint)
            {
                float twinkle = 0.5f + 0.5f * Mathf.Sin(_simTime * (mote.Freq * 1.4f) + mote.Phase);
                pulse = twinkle * twinkle;
                float s = mote.Scale * (0.75f + 0.35f * pulse);
                mote.Transform.localScale = new Vector3(s, s, 1f);
            }

            Color col = Color.Lerp(mote.ColorStart, mote.ColorEnd, t);
            col.a = mote.BaseAlpha * lifeFade * boundsFade * pulse;
            mote.Renderer.color = col;
        }

        private float ComputeLifetimeFade(float t)
        {
            if (t < 0.16f)
            {
                return t / 0.16f;
            }

            if (t > 0.74f)
            {
                return (1f - t) / 0.26f;
            }

            return 1f;
        }

        private float ComputeBoundsFade(float x, float y, float margin)
        {
            float fx = 1f;
            if (x < _bounds.xMin)
            {
                fx = 1f - Mathf.Clamp01((_bounds.xMin - x) / margin);
            }
            else if (x > _bounds.xMax)
            {
                fx = 1f - Mathf.Clamp01((x - _bounds.xMax) / margin);
            }

            float fy = 1f;
            if (y < _bounds.yMin)
            {
                fy = 1f - Mathf.Clamp01((_bounds.yMin - y) / margin);
            }
            else if (y > _bounds.yMax)
            {
                fy = 1f - Mathf.Clamp01((y - _bounds.yMax) / margin);
            }

            return fx * fy;
        }

        private SpriteRenderer ConfigureRenderer(GameObject go, Sprite sprite, int sortingOrder)
        {
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = SortingLayerDefault;
            sr.sortingOrder = sortingOrder;
            if (_sharedMaterial != null)
            {
                sr.sharedMaterial = _sharedMaterial;
            }

            return sr;
        }

        private void EnsureAssets()
        {
            if (_assetsReady)
            {
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader != null)
            {
                _sharedMaterial = new Material(shader);
                _sharedMaterial.name = "HarborWeather_UnlitSpriteMat";
                _ownedAssets.Add(_sharedMaterial);
            }

            Color white = new Color(0.98f, 0.97f, 0.94f, 1f);
            Color shade = new Color(0.79f, 0.83f, 0.88f, 1f);
            Color tip = new Color(0.42f, 0.48f, 0.56f, 1f);

            _gullSprites = new Sprite[3];
            _gullSprites[0] = BuildPixelSprite("Gull_Up", new[]
            {
                "t.......t",
                ".w.....w.",
                "..w.w.w..",
                "...sws...",
                "....s...."
            }, white, shade, tip);

            _gullSprites[1] = BuildPixelSprite("Gull_Glide", new[]
            {
                ".........",
                ".........",
                "tw.www.wt",
                "..swsws..",
                "....s...."
            }, white, shade, tip);

            _gullSprites[2] = BuildPixelSprite("Gull_Down", new[]
            {
                ".........",
                "....w....",
                "..wwwww..",
                ".s..s..s.",
                "t.......t"
            }, white, shade, tip);

            _gullShadowSprite = BuildAlphaSprite("Gull_Shadow", new[]
            {
                ".www.",
                "wwwww"
            });

            _leafSprites = new Sprite[2];
            _leafSprites[0] = BuildPixelSprite("Leaf_A", new[]
            {
                "..ww",
                ".wws",
                "w..."
            }, Color.white, new Color(0.78f, 0.78f, 0.78f, 1f), Color.white);

            _leafSprites[1] = BuildPixelSprite("Leaf_B", new[]
            {
                "ww..",
                "sww.",
                "...w"
            }, Color.white, new Color(0.78f, 0.78f, 0.78f, 1f), Color.white);

            _glowMoteSprite = BuildAlphaSprite("Glow_Mote", new[]
            {
                ".h.",
                "hch",
                ".h."
            });

            _sparkDotSprite = BuildAlphaSprite("Spark_Dot", new[]
            {
                "cw",
                "wh"
            });

            _ashFlakeSprite = BuildAlphaSprite("Ash_Flake", new[]
            {
                ".cw",
                "wh."
            });

            _ashSpeckSprite = BuildAlphaSprite("Ash_Speck", new[]
            {
                "cw"
            });

            _heatStreakSprite = BuildAlphaSprite("Heat_Streak", new[]
            {
                "h",
                "c",
                "h"
            });

            _dropletSprite = BuildAlphaSprite("Tide_Droplet", new[]
            {
                ".h.",
                "hch",
                "cww",
                ".w."
            });

            _bubbleSprite = BuildAlphaSprite("Tide_Bubble", new[]
            {
                ".c.",
                "w.h",
                ".h."
            });

            _mistWispSprite = BuildAlphaSprite("Tide_Mist", new[]
            {
                ".hhh.",
                "hwwwh"
            });

            _starGlintSprite = BuildAlphaSprite("Tide_Glint", new[]
            {
                ".w.",
                "wcw",
                ".w."
            });

            _assetsReady = true;
        }

        private Sprite BuildPixelSprite(string spriteName, string[] rows, Color wCol, Color sCol, Color tCol)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            Texture2D tex = CreatePixelTexture(spriteName + "_Tex", w, h);
            Color[] pixels = new Color[w * h];

            for (int r = 0; r < h; r++)
            {
                string row = rows[r];
                int y = h - 1 - r;
                for (int x = 0; x < w; x++)
                {
                    char ch = row[x];
                    Color c;
                    if (ch == 'w')
                    {
                        c = wCol;
                    }
                    else if (ch == 's')
                    {
                        c = sCol;
                    }
                    else if (ch == 't')
                    {
                        c = tCol;
                    }
                    else
                    {
                        c = Color.clear;
                    }

                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return CreateCenteredSprite(spriteName, tex);
        }

        private Sprite BuildAlphaSprite(string spriteName, string[] rows)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            Texture2D tex = CreatePixelTexture(spriteName + "_Tex", w, h);
            Color[] pixels = new Color[w * h];

            for (int r = 0; r < h; r++)
            {
                string row = rows[r];
                int y = h - 1 - r;
                for (int x = 0; x < w; x++)
                {
                    char ch = row[x];
                    Color c;
                    if (ch == 'c')
                    {
                        c = new Color(1f, 1f, 1f, 1.00f);
                    }
                    else if (ch == 'w')
                    {
                        c = new Color(1f, 1f, 1f, 0.78f);
                    }
                    else if (ch == 'h')
                    {
                        c = new Color(1f, 1f, 1f, 0.36f);
                    }
                    else
                    {
                        c = Color.clear;
                    }

                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return CreateCenteredSprite(spriteName, tex);
        }

        private Texture2D CreatePixelTexture(string texName, int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.name = texName;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            _ownedAssets.Add(tex);
            return tex;
        }

        private Sprite CreateCenteredSprite(string spriteName, Texture2D tex)
        {
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                PixelsPerUnit,
                0u,
                SpriteMeshType.FullRect);
            sprite.name = spriteName;
            _ownedAssets.Add(sprite);
            return sprite;
        }

        private Color PickHarborLeafColor()
        {
            int pick = NextInt(0, 4);
            switch (pick)
            {
                case 0:
                    return new Color(0.68f, 0.78f, 0.56f, 1f);
                case 1:
                    return new Color(0.86f, 0.72f, 0.44f, 1f);
                case 2:
                    return new Color(0.94f, 0.89f, 0.76f, 1f);
                default:
                    return new Color(0.76f, 0.56f, 0.42f, 1f);
            }
        }

        private Color PickFireflyColor()
        {
            int pick = NextInt(0, 3);
            switch (pick)
            {
                case 0:
                    return new Color(1.00f, 0.92f, 0.58f, 1f);
                case 1:
                    return new Color(1.00f, 0.84f, 0.46f, 1f);
                default:
                    return new Color(0.98f, 0.96f, 0.76f, 1f);
            }
        }

        private Color PickKilnAshColor()
        {
            int pick = NextInt(0, 3);
            switch (pick)
            {
                case 0:
                    return new Color(0.46f, 0.40f, 0.39f, 1f);
                case 1:
                    return new Color(0.62f, 0.56f, 0.53f, 1f);
                default:
                    return new Color(0.34f, 0.30f, 0.30f, 1f);
            }
        }

        private Color PickTideDropletColor()
        {
            int pick = NextInt(0, 4);
            switch (pick)
            {
                case 0:
                    return new Color(0.42f, 0.94f, 0.92f, 1f);
                case 1:
                    return new Color(0.74f, 1.00f, 0.96f, 1f);
                case 2:
                    return new Color(0.34f, 0.78f, 0.96f, 1f);
                default:
                    return new Color(0.62f, 0.88f, 1.00f, 1f);
            }
        }

        private float NextFloat()
        {
            return (float)_rng.NextDouble();
        }

        private float NextRange(float min, float max)
        {
            return min + (max - min) * (float)_rng.NextDouble();
        }

        private int NextInt(int minInclusive, int maxExclusive)
        {
            return _rng.Next(minInclusive, maxExclusive);
        }
    }
}
