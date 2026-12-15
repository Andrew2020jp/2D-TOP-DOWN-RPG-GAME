using UnityEngine;
using UnityEngine.Rendering;

namespace Cinderport
{
    // Lives outside the camera hierarchy. Overlay canvases can keep drawing
    // damage numbers over the last world frame if the base camera disappears.
    [DefaultExecutionOrder(-300)]
    internal sealed class ArenaView : MonoBehaviour
    {
        Camera view;
        HarborWorld world;
        int rendered, retry;
        float lastFrame;
        bool recovering, crystal;
        static ArenaView current;

        internal static Camera Watch(HarborWorld world = null)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return Camera.main;
            current = new GameObject("Arena view check").AddComponent<ArenaView>();
            current.world = world;
            current.crystal = HarborPlaces.Name(current.gameObject.scene.name) == HarborPlaces.CrystalKeep;
            current.view = Camera.main;
            if (!current.view || current.crystal) current.RestoreCamera();
            current.MarkFrame();
            return current.view;
        }

        internal static bool Missing => current && (current.recovering || !current.Visible ||
            Time.frameCount-current.rendered > 3 && Time.unscaledTime-current.lastFrame > .25f);

        bool Visible => view && view.isActiveAndEnabled && !view.targetTexture &&
            view.targetDisplay == 0 && view.cullingMask != 0 && view.orthographicSize > 0 &&
            view.rect.width > 0 && view.rect.height > 0;

        void OnEnable()
        {
            RenderPipelineManager.endCameraRendering += EndCamera;
            Camera.onPostRender += Rendered;
        }

        void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= EndCamera;
            Camera.onPostRender -= Rendered;
            if (current == this) current = null;
        }

        void EndCamera(ScriptableRenderContext context, Camera cam) => Rendered(cam);
        void Rendered(Camera cam)
        {
            if (cam == view && Visible) MarkFrame();
        }

        void MarkFrame()
        {
            rendered = Time.frameCount;
            lastFrame = Time.unscaledTime;
            recovering = false;
        }

        void Update()
        {
            var game = HarborGame.Instance;
            if (!game || game.Busy || !Missing || current != this) return;
            if (!recovering)
            {
                Debug.LogWarning("Arena camera lost in " + game.SceneName + " at frame " + Time.frameCount +
                    ", last render " + rendered + ", camera " + view);
                recovering = true;
                retry = Time.frameCount + 6;
                RestoreCamera();
            }
            // If the renderer still cannot finish a frame, leave a usable menu
            // rather than allowing combat to continue behind a frozen image.
            else if (Time.frameCount >= retry && game.Interface.IsPlaying && PlayerHealth.Instance && !PlayerHealth.Instance.isDead)
            {
                game.Interface.Pause();
                retry = Time.frameCount + 30;
            }
        }

        // Crystal Keep has a rectangular playfield. Frame it directly, including
        // on the first render before the old state-driven rig has a follow target.
        void LateUpdate()
        {
            if (!crystal || !view) return;
            var hero = PlayerController.Instance;
            Vector2 p = hero ? (Vector2)hero.transform.position : Vector2.zero;
            float halfWidth = view.orthographicSize * view.aspect;
            float limit = Mathf.Max(0, 19f - halfWidth);
            view.transform.SetPositionAndRotation(new Vector3(
                Mathf.Clamp(p.x, -limit, limit), Mathf.Clamp(p.y, -2.9f, 2f), -10f), Quaternion.identity);
        }

        void RestoreCamera()
        {
            if (!view) view = Camera.main;
            if (!view)
            {
                var go = new GameObject("Arena recovery camera");
                go.tag = "MainCamera";
                view = go.AddComponent<Camera>();
                view.orthographic = true;
                view.orthographicSize = 8;
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,gameObject.scene);
                if (!world && !crystal) go.AddComponent<Cinemachine.CinemachineBrain>();
                if (!FindObjectOfType<AudioListener>()) go.AddComponent<AudioListener>();
            }
            view.enabled = false;
            for (var t=view.transform; t; t=t.parent)
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            view.targetTexture = null;
            view.targetDisplay = 0;
            view.rect = new Rect(0,0,1,1);
            view.clearFlags = CameraClearFlags.SolidColor;
            if (view.cullingMask == 0) view.cullingMask = ~0;
            if (!(view.orthographicSize > 0)) view.orthographicSize = 8;
            if (crystal)
            {
                if (view.TryGetComponent(out Cinemachine.CinemachineBrain brain)) brain.enabled = false;
                view.orthographic = true;
                view.orthographicSize = 8;
                view.nearClipPlane = .1f;
                view.farClipPlane = 100;
                view.cullingMask = ~0;
                view.ResetAspect();
                LateUpdate();
            }
            view.ResetProjectionMatrix();
            view.ResetWorldToCameraMatrix();
            view.ResetCullingMatrix();
            view.enabled = true;
            if (world) world.RestoreView(view);
            else if (CameraController.Instance) CameraController.Instance.SetPlayerCameraFollow();
        }
    }
}
