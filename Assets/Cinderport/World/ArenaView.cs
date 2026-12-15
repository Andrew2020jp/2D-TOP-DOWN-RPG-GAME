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
        int rendered, retry;
        float lastFrame;
        bool recovering;
        static ArenaView current;

        internal static void Watch()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            current = new GameObject("Arena view check").AddComponent<ArenaView>();
            current.view = Camera.main;
            current.MarkFrame();
        }

        internal static bool Missing => current && (current.recovering || !current.Visible ||
            Time.frameCount-current.rendered > 3 && Time.unscaledTime-current.lastFrame > .25f);

        bool Visible => view && view.isActiveAndEnabled && !view.targetTexture &&
            view.targetDisplay == 0 && view.cullingMask != 0 && view.orthographicSize > 0;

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
                if (!view) view = Camera.main;
                if (!view)
                {
                    var go = new GameObject("Arena recovery camera");
                    go.tag = "MainCamera";
                    view = go.AddComponent<Camera>();
                    view.orthographic = true;
                    view.orthographicSize = 8;
                    go.AddComponent<Cinemachine.CinemachineBrain>();
                    go.AddComponent<AudioListener>();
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
                view.ResetProjectionMatrix();
                view.ResetWorldToCameraMatrix();
                view.ResetCullingMatrix();
                view.enabled = true;
                if (CameraController.Instance) CameraController.Instance.SetPlayerCameraFollow();
            }
            // If the renderer still cannot finish a frame, leave a usable menu
            // rather than allowing combat to continue behind a frozen image.
            else if (Time.frameCount >= retry && game.Interface.IsPlaying && PlayerHealth.Instance && !PlayerHealth.Instance.isDead)
            {
                game.Interface.Pause();
                retry = Time.frameCount + 30;
            }
        }
    }
}
