using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Cinderport
{
    // Two decks keep transitions continuous. The scene music from the original
    // game is a third source, faded back up whenever the player returns inland.
    internal sealed class HarborScore : MonoBehaviour
    {
        internal static readonly string[] Tracks = { "Beacon", "Lamplight", "Cinder", "Saltglass",
            "Ironheart", "Undertow", "Homecoming", "Shanty", "Rainwatch", "Hearth" };
        internal static readonly string[] Titles = { "One Light Offshore", "Lanterns on the Quay",
            "Ash and Iron", "The Saltglass Road", "Heart of the Kiln", "Undertow", "All Home", "The Sailing Song",
            "Waiting in the Rain", "A Seat by the Fire" };
        const int Native = -1, Auto = -2;
        readonly AudioSource[] decks = new AudioSource[2];
        readonly int[] track = { Auto, Auto };
        readonly float[] level = new float[2];
        readonly bool[] unavailable = new bool[Tracks.Length];
        int selected = Auto, target = Auto, playing = Native;
        bool fetching;
        float field = 1, until;
        MusicManager manager;
        internal int Current => playing;
        internal string Title => playing < 0 ? "Forest score" : Titles[playing];

        void Awake()
        {
            for (int i=0;i<decks.Length;i++)
            {
                var source=gameObject.AddComponent<AudioSource>();
                source.spatialBlend=0;
                source.loop=true;
                source.playOnAwake=false;
                source.volume=0;
                decks[i]=source;
            }
        }

        internal void Preview(int id, float seconds = 0)
        {
            selected = (uint)id < Tracks.Length ? id : Auto;
            until = seconds > 0 ? Time.unscaledTime + seconds : 0;
        }
        internal void FollowScene() => Preview(Auto);

        int Choose(HarborGame game)
        {
            if (until > 0 && Time.unscaledTime >= until) FollowScene();
            if (selected != Auto) return selected;
            if (game.InMenu) return 0;
            switch (game.Area)
            {
                case 0:
                    if (game.World.Inside) return 9;
                    if (game.Progress.stage >= HarborProgress.Complete) return 6;
                    return game.Progress.sawStorm ? 8 : 1;
                case 1: return 4;
                case 2: return 5;
                case 3: return 2;
                case 4: return 3;
                default: return Native;
            }
        }
        void Update()
        {
            var g=HarborGame.Instance;
            if (!g) return;
            if (!g.Busy)
            {
                target=Choose(g);
                if (target == Native || unavailable[target]) playing=Native;
                else if (track[0]==target || track[1]==target) playing=target;
                else if (!fetching) StartCoroutine(Fetch(target));
            }
            bool quiet=g.World && g.World.MistAtPier || g.Interface && g.Interface.OnGhostShip;
            float step=Time.unscaledDeltaTime*1.12f;
            for(int i=0;i<2;i++)
            {
                var deck=decks[i];
                bool on=!quiet && track[i]>=0 && track[i]==playing;
                if (on && !deck.isPlaying) deck.Play();
                level[i]=Mathf.MoveTowards(level[i],on?1:0,step);
                deck.volume=HarborSettings.Music*.48f*Mathf.Sqrt(level[i]);
                if (level[i]<=0 && !on && deck.isPlaying) deck.Stop();
            }
            float next=Mathf.MoveTowards(field, !quiet && playing==Native ? 1 : 0,step);
            if (MusicManager.Instance && (next!=field || manager!=MusicManager.Instance))
            {
                manager=MusicManager.Instance;
                manager.Mix(next);
            }
            field=next;
        }

        IEnumerator Fetch(int id)
        {
            fetching=true;
            string path=Path.Combine(Application.streamingAssetsPath,"Cinderport","Music", Tracks[id]+".ogg");
            using (var req=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,AudioType.OGGVORBIS))
            {
                yield return req.SendWebRequest();
                AudioClip clip=req.result==UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null;
                if (!clip)
                {
                    unavailable[id]=true;
                    Debug.LogWarning("Cannot load "+Tracks[id]+". Keeping the scene soundtrack. "+req.error);
                }
                else if(target!=id) Destroy(clip);
                else
                {
                    // Keep the louder part of any unfinished fade.
                    int use=level[0]<=level[1]?0:1;
                    var deck=decks[use];
                    deck.Stop();
                    if (deck.clip) Destroy(deck.clip);
                    level[use]=0;
                    deck.volume=0;
                    clip.name=Titles[id];
                    deck.clip=clip;
                    track[use]=playing=id;
                    deck.Play();
                }
            }
            fetching=false;
        }

        void OnDestroy()
        {
            if (manager) manager.Mix(1);
            foreach(var source in decks) if (source && source.clip) Destroy(source.clip);
        }
    }
}
