using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cinderport
{
    internal enum HitKind { Normal, Critical, Frost, Slam, Thrust, Spark, Tide }

    // Belongs to the current scene. Recycle labels, including during sustained fire.
    internal sealed class CombatJuice : MonoBehaviour
    {
        const int Capacity = 24;
        const float Duration = .68f, FreezeScale = .05f;
        static CombatJuice instance;
        readonly Popup[] pool = new Popup[Capacity];
        RectTransform canvasRect;
        int next;
        float stopUntil, stopStart, nextStop;

        sealed class Popup
        {
            internal TMP_Text text;
            internal Vector2 position;
            internal float age, side;
        }

        static CombatJuice Current
        {
            get
            {
                if (!instance) instance = new GameObject("Combat feedback", typeof(RectTransform)).AddComponent<CombatJuice>();
                return instance;
            }
        }

        void Awake()
        {
            var overlay = gameObject.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 85;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasRect = (RectTransform)transform;
        }

        internal static void FirstCounter()
        {
            // Extend a finishing hit in place. Never unpause a menu or load.
            Current.Hitstop(.09f);
            InlandCombat.Play("bell peal", .56f, 1.24f);
        }

        internal static void KnightCounter(Vector2 knight,Vector2 hero)
        {
            // Extend the critical hit's own stop instead of queuing a second one.
            Current.Hitstop(.075f);
            Vector2 toward=(hero-knight).normalized;
            Vector2 contact=knight+toward*.42f+Vector2.up*.32f;
            float angle=Mathf.Atan2(toward.y,toward.x)*Mathf.Rad2Deg;
            bool bright=HarborSettings.Flashes;
            for(int i=0;i<2;i++)
            {
                var size=new Vector3(i==0?1.6f:.98f,.0625f,1);
                InlandFade.Create(InlandCombat.FxRoot,BossArt.Square,contact,size,
                    new Vector3(size.x*1.45f,.01f,1),i==0?new Color(1,.82f,.4f):new Color(.62f,.91f,1),
                    bright?.90f:.45f,.13f,8,rotation:Quaternion.Euler(0,0,angle+(i==0?52:-38)));
            }
        }

        internal static void HitEnemy(Vector2 pos, int damage, HitKind kind)
        {
            if (damage <= 0) return;
            if (!HarborWorld.Solo && PlayerController.Instance) PlayerController.Instance.Charge(4);
            HarborParty.Clash();
            bool critical = kind == HitKind.Critical;
            var color = critical ? new Color(1f, .82f, .19f) :
                kind == HitKind.Frost ? new Color(.58f, .93f, 1f) : new Color(1f, .97f, .88f);
            Current.Show(pos, critical ? damage + "!" : damage.ToString(), color, critical ? 31 : 22);
            if(PlayerController.Instance && !HarborWorld.Solo && kind==HitKind.Normal)
            {
                Vector2 away=(pos-(Vector2)PlayerController.Instance.transform.position).normalized;
                float heading=Mathf.Atan2(away.y,away.x)*Mathf.Rad2Deg;
                for(int side=-1;side<=1;side+=2)
                {
                    var axis=Quaternion.Euler(0,0,heading+side*21);
                    InlandFade.Create(InlandCombat.FxRoot,BossArt.Square,pos+(Vector2)(axis*Vector3.right)*.32f,
                        new Vector3(.08f,.05f,1),new Vector3(.42f,.025f,1),color,.9f,.13f,10,rotation:axis);
                }
            }
            if (kind != HitKind.Normal)
            {
                Color spark = kind switch {
                    HitKind.Thrust => new Color(.65f, .95f, 1f),
                    HitKind.Spark => new Color(1f, .76f, .3f),
                    HitKind.Slam => new Color(1f, .45f, .16f),
                    HitKind.Tide => new Color(.32f, .93f, .94f),
                    _ => color
                };
                BossArt.Burst(InlandCombat.FxRoot, pos, spark, HarborSettings.Flashes ? Color.white : spark,
                    critical ? 9 : 4, 1.2f, 3.5f, .035f, .085f, .24f, order: 12);
            }
            if (kind == HitKind.Slam) Current.Hitstop(.068f);
            else if (critical) Current.Hitstop(.052f);
            else if (damage >= 4) Current.Hitstop();
        }

        internal static void FinishingBlow(Component victim, SpriteRenderer body)
        {
            if (!HarborGame.Instance || !PlayerController.Instance) return;
            HeroTargetLock.Killed(victim);
            if (!body || !body.sprite || !body.enabled) return;
            Vector2 from=body.transform.position;
            Vector2 away=(from-(Vector2)PlayerController.Instance.transform.position).normalized;
            if (away.sqrMagnitude<.01f) away=Vector2.up;
            Current.Hitstop(.062f);
            Vector2 landing=InlandCombat.Sweep(from,from+away*.92f,.22f,victim.transform);
            // Only the sprite travels. Physics, loot and mission triggers stay at the impact.
            var echo=BossArt.NewSprite(InlandCombat.FxRoot,"Final hit",body.sprite,body.color,12);
            echo.flipX=body.flipX;
            echo.flipY=body.flipY;
            echo.sortingLayerID=body.sortingLayerID;
            echo.transform.localScale=body.transform.lossyScale;
            echo.transform.rotation=body.transform.rotation;
            body.enabled=false;
            Current.StartCoroutine(Tumble(echo,from,landing));
            int count=HarborSettings.Flashes ? 7 : 3;
            for(int i=0;i<count;i++)
            {
                var angle=Quaternion.Euler(0,0,Mathf.Atan2(away.y,away.x)*Mathf.Rad2Deg+Mathf.Lerp(-48,48,i/(count-1f)));
                Vector2 ray=angle*Vector3.right;
                InlandFade.Create(InlandCombat.FxRoot,BossArt.Square,from+ray*(i%2==0?.42f:.63f),
                    new Vector3(.05f,.065f,1),new Vector3(i%2==0?.47f:.29f,.015f,1),
                    i%2==0 ? new Color(1,.68f,.28f) : new Color(1,.9f,.67f),HarborSettings.Flashes?.92f:.6f,.19f,14,rotation:angle);
            }
        }

        static System.Collections.IEnumerator Tumble(SpriteRenderer echo,Vector2 start,Vector2 end)
        {
            var scale=echo.transform.localScale;
            var angle=echo.transform.rotation;
            var tint=echo.color;
            for (float t=0;echo && t<1;t+=Time.deltaTime/.26f)
            {
                echo.transform.position=Vector2.Lerp(start,end,t)+Vector2.up*(2.2f*t*(1-t));
                echo.transform.rotation=angle*Quaternion.Euler(0,0,(end.x>=start.x?-42:42)*t);
                echo.transform.localScale=scale*(1f-.46f*t*t);
                echo.color=InlandCombat.A(tint,1f-t*t);
                yield return null;
            }
            if (echo) Destroy(echo.gameObject);
        }

        internal static void HitCompanion(Vector2 pos, int lost, bool down)
        {
            Current.Show(pos, down ? "Down" : "-" + lost, new Color(1f, .56f, .4f), 18);
        }

        internal static void HitPlayer(Vector2 pos, int damage)
        {
            if (damage <= 0) return;
            HarborParty.Clash();
            Current.Show(pos, "-" + damage, new Color(1f, .38f, .35f), 26);
            Current.Hitstop();
        }

        internal static void Heal(Vector2 pos, int amount)
        {
            if (amount > 0) Current.Show(pos, "+" + amount, new Color(.48f, .96f, .76f), 23);
        }

        // One shared line follows its speaker without borrowing a damage-number slot.
        internal const float RemarkDuration = 1.6f;
        Popup remark;
        Transform speaker;
        int speakerId;

        internal static void Remark(Transform speaker, int id, string line, Color color)
        {
            var juice = Current;
            var popup = juice.remark ??= juice.NewLabel("Remark", new Vector2(220, 30));
            popup.text.gameObject.SetActive(true);
            popup.text.color = color;
            popup.text.alpha = 0;
            popup.text.text = line;
            popup.text.fontSize = 15;
            popup.age = 0;
            juice.speaker = speaker;
            juice.speakerId = id;
        }

        internal static void ClearRemarks()
        {
            if (!instance || instance.remark == null) return;
            instance.remark.text.gameObject.SetActive(false);
            instance.speaker = null;
        }

        // A story cutaway stops scaled time. Retire any floating labels so
        // their screen-space positions do not stay pinned over a camera move.
        internal static void ClearReadouts()
        {
            if (!instance) return;
            ClearRemarks();
            foreach (var popup in instance.pool)
                if (popup != null && popup.text) popup.text.gameObject.SetActive(false);
        }

        Popup NewLabel(string name, Vector2 size)
        {
            var popup = new Popup();
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(canvasRect, false);
            var label = popup.text = go.AddComponent<TextMeshProUGUI>();
            label.rectTransform.sizeDelta = size;
            if (TMP_Settings.defaultFontAsset) label.font = TMP_Settings.defaultFontAsset;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            label.outlineWidth = .22f;
            label.outlineColor = new Color32(14, 16, 32, 235);
            return popup;
        }

        void UpdateRemark(Camera cam)
        {
            if (remark == null || !remark.text.gameObject.activeSelf) return;
            var game = HarborGame.Instance;
            remark.age += Time.deltaTime;
            float u = remark.age / RemarkDuration;
            if (u >= 1 || !speaker || !speaker.gameObject.activeInHierarchy || !game ||
                !game.Progress.FightingFit(speakerId) || !HarborSettings.ShowHints || HarborParty.GiveCounterSpace ||
                !PlayerHealth.Instance || PlayerHealth.Instance.isDead)
            {
                ClearRemarks();
                return;
            }
            Vector3 head = speaker.position + Vector3.up * (1.62f + .18f * Mathf.Min(1, u * 4));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, cam.WorldToScreenPoint(head), null, out var local);
            remark.text.rectTransform.anchoredPosition = local;
            remark.text.alpha = Mathf.Clamp01(Mathf.Min(u * 8, (1f - u) * 4));
        }

        void Show(Vector2 pos, string value, Color color, int size)
        {
            int index = next;
            next = (next + 1) % Capacity;
            var popup = pool[index];
            if (popup == null)
            {
                popup = pool[index] = NewLabel("Damage", new Vector2(138, 42));
                popup.text.fontStyle = FontStyles.Bold;
            }
            popup.text.gameObject.SetActive(true);
            popup.text.color = color;
            popup.text.text = value;
            popup.text.fontSize = size;
            popup.side = (index % 5 * 3 % 5 - 2) * .16f;
            popup.position = pos + new Vector2(popup.side, .64f);
            popup.age = 0;
        }

        void Hitstop(float duration = .035f)
        {
            if (HarborGame.Blocked) return;
            // Simultaneous hits share the strongest pause, never add durations.
            if (stopUntil > 0 && Time.timeScale == FreezeScale)
            {
                stopUntil = Mathf.Max(stopUntil,stopStart+duration);
                return;
            }
            if (Time.timeScale != 1 || Time.unscaledTime < nextStop) return;
            stopStart = Time.unscaledTime;
            nextStop = stopStart + .24f;
            stopUntil = Time.unscaledTime + duration;
            Time.timeScale = FreezeScale;
        }

        void Release()
        {
            // Never undo a menu pause or a scene transition.
            if (stopUntil > 0 && Time.timeScale == FreezeScale) Time.timeScale = 1;
            stopUntil = 0;
        }

        void OnDisable() => Release();

        void LateUpdate()
        {
            if (stopUntil > 0 && Time.unscaledTime >= stopUntil) Release();
            if (Time.timeScale == 0) return;
            var cam = Camera.main;
            if (!cam) return;
            UpdateRemark(cam);
            foreach (var p in pool)
            {
                if (p == null || !p.text.gameObject.activeSelf) continue;
                float u = p.age / Duration;
                if (u >= 1f)
                {
                    p.text.gameObject.SetActive(false);
                    continue;
                }
                p.age += Time.deltaTime;
                var screen = cam.WorldToScreenPoint(p.position + new Vector2(p.side * u, u * (1.3f - .5f * u)));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
                p.text.rectTransform.anchoredPosition = local;
                p.text.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.32f, 1f, u * 6);
                p.text.alpha = Mathf.Clamp01((1f - u) * 3);
            }
        }
    }

    // Read by movement and attack code. Never re-enable a disabled boss brain
    // or tint the body permanently when an enemy is killed or despawned.
    internal sealed class EnemyStatus : MonoBehaviour
    {
        float stunnedUntil, chilledUntil;
        SpriteRenderer star, frost;
        internal bool Stunned => Time.time < stunnedUntil;
        internal float MoveScale => Stunned ? 0 : Time.time < chilledUntil ? .55f : 1;
        internal static bool StunnedOn(Component body) => body.TryGetComponent(out EnemyStatus s) && s.Stunned;

        internal static void Apply(GameObject target, HitKind kind)
        {
            if (kind != HitKind.Slam && kind != HitKind.Frost) return;
            if (!target.activeInHierarchy || target.TryGetComponent<IBossEncounter>(out _) ||
                target.TryGetComponent<HarborBoss>(out _)) return;
            if (!target.TryGetComponent(out EnemyStatus status)) status = target.AddComponent<EnemyStatus>();
            status.enabled = true;
            if (kind == HitKind.Slam)
            {
                status.stunnedUntil = Time.time + .9f;
                if (target.TryGetComponent(out InlandEnemy enemy)) enemy.Interrupt();
                if (!status.star)
                {
                    status.star = BossArt.NewSprite(target.transform, "Stun", BossArt.Square, new Color(1f,.86f,.28f), 18);
                    status.star.transform.localScale = Vector3.one * .14f;
                }
                status.star.enabled = true;
            }
            else
            {
                status.chilledUntil = Time.time + 2.5f;
                if (!status.frost)
                {
                    status.frost = BossArt.NewSprite(target.transform, "Chilled", BossArt.Ring, new Color(.4f,.93f,1f,.81f), 5);
                    status.frost.transform.localPosition = Vector3.down * .32f;
                    status.frost.transform.localScale = new Vector3(1.2f, .4f, 1);
                }
                status.frost.enabled = true;
            }
        }

        void LateUpdate()
        {
            if (star)
            {
                star.enabled = Stunned;
                float a = Time.time * 9f;
                star.transform.localPosition = new Vector3(Mathf.Cos(a) * .34f, .78f + Mathf.Sin(a) * .08f, 0);
                star.transform.localRotation = Quaternion.Euler(0, 0, Time.time * 240f);
            }
            if (frost) frost.enabled = Time.time < chilledUntil;
            if (!Stunned && Time.time >= chilledUntil) enabled = false;
        }

        void OnDisable()
        {
            stunnedUntil = chilledUntil = 0;
            if (star) star.enabled = false;
            if (frost) frost.enabled = false;
        }
    }
}
