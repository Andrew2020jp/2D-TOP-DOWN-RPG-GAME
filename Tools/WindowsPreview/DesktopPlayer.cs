using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Compatibility for the project's older Windows player; all art, audio and game
// logic are local. The Unity project itself uses its native input and Resources.
namespace Cinderport
{
    internal sealed class DesktopPlayer : MonoBehaviour
    {
        static readonly KeyCode[] Special =
        {
            KeyCode.Space, KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftShift, KeyCode.RightShift,
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
            KeyCode.Return, KeyCode.Escape, KeyCode.Tab,
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
            KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5
        };
        static readonly Key[] Codes =
        {
            Key.Space, Key.LeftCtrl, Key.RightCtrl, Key.LeftShift, Key.RightShift,
            Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow,
            Key.Enter, Key.Escape, Key.Tab, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5
        };

        bool gotKeys, gotMouse, keysFallback, mouseFallback;
        AudioClip calm, action;
        internal static AudioClip thunder, landing;
        int lastArea = -100;

        public static void Connect()
        {
            var host=HarborGame.Instance.gameObject;
            if (!host.GetComponent<DesktopPlayer>()) host.AddComponent<DesktopPlayer>();
        }

        IEnumerator Start()
        {
            yield return Load("clouds-67847.mp3", AudioType.MPEG, clip=>calm=clip);
            yield return Load("to-adventure-193760.mp3", AudioType.MPEG, clip=>action=clip);
            yield return Load("thunder.wav", AudioType.WAV, clip=>thunder=clip);
            yield return Load("45_Landing_01.wav", AudioType.WAV, clip=>landing=clip);
        }

        IEnumerator Load(string file, AudioType type, Action<AudioClip> ready)
        {
            var path = Path.Combine(Application.streamingAssetsPath,"Cinderport",file);
            using (var req=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,type))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success) ready(DownloadHandlerAudioClip.GetContent(req));
                else Debug.LogWarning("Could not load "+file+": "+req.error);
            }
        }

        void Update()
        {
            var game=HarborGame.Instance;
            if (game && !game.Busy && calm && action)
            {
                int area=game.InMenu ? -2 : game.Area;
                if (!MusicManager.Instance || area!=lastArea)
                {
                    if(!MusicManager.Instance) new GameObject("Music").AddComponent<MusicManager>();
                    MusicManager.Instance.ChangeMusic(area>0 ? action : calm);
                    lastArea=area;
                }
            }
            if (!Application.isFocused) return;
            // Some remote desktops and Wine installations deliver only legacy input
            // stream. Keep native hardware input untouched when it is present.
            var keyboard=Keyboard.current;
            if(!gotKeys && !keysFallback)
            {
                gotKeys=keyboard != null && keyboard.anyKey.isPressed;
                if(!gotKeys && !string.IsNullOrEmpty(Input.inputString)) keysFallback=true;
                if(!gotKeys && !keysFallback)
                    for(int i=0;i<Special.Length;i++) if(Input.GetKeyDown(Special[i])) {keysFallback=true;break;}
            }
            if(keysFallback)
            {
                if (keyboard==null) keyboard=InputSystem.AddDevice<Keyboard>();
                var state=new KeyboardState();
                for (int i=0; i<26; i++) if (Input.GetKey(KeyCode.A+i)) state.Press(Key.A+i);
                for (int i=0; i<Special.Length; i++) if(Input.GetKey(Special[i])) state.Press(Codes[i]);
                InputSystem.QueueStateEvent(keyboard,state);
            }
            var mouse=Mouse.current;
            if(!gotMouse && !mouseFallback)
            {
                gotMouse=mouse!=null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed);
                mouseFallback=!gotMouse && (Input.GetMouseButton(0)||Input.GetMouseButton(1));
            }
            if(mouseFallback)
            {
                if (mouse==null) mouse=InputSystem.AddDevice<Mouse>();
                InputSystem.QueueStateEvent(mouse,new MouseState {position=Input.mousePosition}
                    .WithButton(MouseButton.Left,Input.GetMouseButton(0))
                    .WithButton(MouseButton.Right,Input.GetMouseButton(1)));
            }
        }
    }
}
