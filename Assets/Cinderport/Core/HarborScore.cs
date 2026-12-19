using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using static Cinderport.HarborSong;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace Cinderport
{
    // Crossfade two local tracks. The original scene source is a fallback for a missing file.
    internal sealed class HarborScore : MonoBehaviour
    {
        const float FadeSeconds = .9f;
        readonly AudioSource[] decks = new AudioSource[2];
        readonly HarborSong[] track = { Auto, Auto };
        readonly float[] level = new float[2];
        readonly HashSet<HarborSong> unavailable = new HashSet<HarborSong>();
        HarborSong selected = Auto, target = Auto, playing = Auto, location = Auto;
        Scene activeScene, cueScene;
        bool fetching, cueStarted;
        float field, ambience = 1;
        MusicManager manager;
        AudioSource drums;
        float drumLevel;
        internal int Current => (int)playing;
        internal string Title => playing.Title();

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

        void SelectCue(HarborSong id)
        {
            selected = id;
            if (id != Auto) cueScene = SceneManager.GetActiveScene();
            cueStarted = false;
        }
        internal void FollowScene() => SelectCue(Auto);
        internal void ReleaseBellmaw() => SelectCue(FreeSong);
        internal void Celebrate() => SelectCue(Victory);
        internal void PlayShanty() => SelectCue(Shanty);

        HarborSong Choose(HarborGame game)
        {
            // The port stays loaded on a voyage. Follow the visible scene, including
            // the boat, its landings, interiors, secret rooms and return journeys.
            var scene = SceneManager.GetActiveScene();
            if (scene != activeScene || location == Auto)
            {
                activeScene = scene;
                // The archived player hosts port maps in the original forest scene.
                string name = game.Area >= 0 && game.World.gameObject.scene == scene
                    ? game.SceneName : HarborPlaces.Name(scene.name);
                location = HarborMusic.ForScene(name);
                if (selected != Auto && scene != cueScene) FollowScene();
            }
            if (game.InMenu) return Beacon;
            // Combat has ended, but keep its score until the victory card is ready.
            if (game.AwaitingVictoryScene && target >= 0) return target;
            int encounter = game.ActiveEncounter;
            if (encounter == HarborAftermath.Bellmaw && game.World && game.World.RoomBoss)
            {
                int phase=game.World.RoomBoss.TrialPhase;
                return phase==3 ? StormTide : phase==2 ? ChainTide : Soundings;
            }
            if ((uint)encounter < HarborAftermath.Count) return HarborAftermath.All[encounter].battle;
            if (selected != Auto) return selected;
            if (location != Lamplight) return location;
            if (game.Progress.stage >= HarborProgress.Complete) return Homecoming;
            return game.Progress.sawStorm ? Rainwatch : Lamplight;
        }

        void Update()
        {
            var g=HarborGame.Instance;
            if (!g) return;
            if (!g.Busy)
            {
                target=Choose(g);
                if (selected!=Auto && (target!=selected || unavailable.Contains(selected))) FollowScene();
                if (target == Native || unavailable.Contains(target)) playing=Native;
                else if (track[0]==target || track[1]==target) playing=target;
                else if (!fetching) StartCoroutine(Fetch(target));
            }
            float step=Time.unscaledDeltaTime/(playing==FreeSong ? .23f : playing==Victory ? .36f : FadeSeconds);
            // Leave space for the mist chime and the ship's bell without silencing either map.
            bool mist = location == Lamplight && g.World && g.World.MistAtPier;
            float gain = mist ? .46f : g.Interface && g.Interface.OnGhostShip ? .8f : 1f;
            ambience = Mathf.MoveTowards(ambience, gain, step);
            AudioSource vigil=null;
            for(int i=0;i<2;i++)
            {
                var deck=decks[i];
                bool on=track[i]>=0 && track[i]==playing;
                if(on && playing==Vigil) vigil=deck;
                if (on && deck.loop && !deck.isPlaying)
                {
                    // All three arrangements share a 64-second grid. Read the outgoing
                    // playhead after loading, including when a cached deck is reused.
                    var other=decks[1-i];
                    if (IsTide(playing) && IsTide(track[1-i]) && other.isPlaying)
                        deck.timeSamples=(int)((long)other.timeSamples*deck.clip.samples/other.clip.samples)%deck.clip.samples;
                    deck.Play();
                }
                if (on && !deck.loop && selected==playing)
                {
                    // Start just once, including when the clip was already cached. Time the
                    // return from playback, so disk latency never eats the end of a fanfare.
                    if (!cueStarted)
                    {
                        deck.timeSamples = 0;
                        deck.Play();
                        cueStarted=true;
                    }
                    else if (!deck.isPlaying || deck.clip.samples-deck.timeSamples<=FadeSeconds*deck.clip.frequency)
                        FollowScene();
                }
                level[i]=Mathf.MoveTowards(level[i],on?1:0,step);
                deck.volume=HarborSettings.Music*.48f*ambience*Mathf.Sqrt(level[i]);
                if (level[i]<=0 && !on && deck.isPlaying) deck.Stop();
            }
            if(vigil || drums) MixVigil(vigil,g);
            float next=Mathf.MoveTowards(field, playing==Native ? 1 : 0,step);
            if (MusicManager.Instance && (next!=field || manager!=MusicManager.Instance))
            {
                manager=MusicManager.Instance;
                manager.Mix(next);
            }
            field=next;
        }

        static bool IsTide(HarborSong song) => song==Soundings || song==ChainTide || song==StormTide;

        void MixVigil(AudioSource deck,HarborGame game)
        {
            if(!drums)
            {
                const int rate=22050;
                int count=Mathf.RoundToInt(deck.clip.length*rate/16);
                drums=gameObject.AddComponent<AudioSource>();
                drums.playOnAwake=false;
                drums.loop=true;
                drums.clip=AudioClip.Create("Vigil drums",count,1,rate,false);
                drums.clip.SetData(HarborMusic.VigilDrums(count,rate),0);
            }
            var knight=game.World ? game.World.RoomBoss : null;
            bool play=deck && knight && knight.LastFury && InlandCombat.PlayerAlive && !game.Busy;
            drumLevel=Mathf.MoveTowards(drumLevel,play ? 1 : 0,Time.unscaledDeltaTime*4);
            drums.volume=HarborSettings.Music*drumLevel*.41f;
            if(play && !drums.isPlaying)
            {
                drums.timeSamples=(int)((long)deck.timeSamples*drums.clip.frequency/deck.clip.frequency % drums.clip.samples);
                drums.Play();
            }
            if(drumLevel==0 && drums.isPlaying) drums.Stop();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Web Audio reads the clip data asynchronously. Keep its bundle until the deck is replaced.
        readonly Dictionary<AudioClip,AssetBundle> bundles = new Dictionary<AudioClip,AssetBundle>();
#endif
        IEnumerator Fetch(HarborSong id)
        {
            fetching=true;
#if UNITY_WEBGL && !UNITY_EDITOR
            string url=Application.streamingAssetsPath+"/WebTracks/"+id.ToString().ToLowerInvariant()+".bundle";
            using (var request=UnityWebRequestAssetBundle.GetAssetBundle(url))
            {
                yield return request.SendWebRequest();
                var bundle=request.result==UnityWebRequest.Result.Success ?
                    DownloadHandlerAssetBundle.GetContent(request) : null;
                AudioClip clip=bundle ? bundle.LoadAsset<AudioClip>(id.ToString()) : null;
                if (clip) bundles.Add(clip,bundle);
                else if (bundle) bundle.Unload(true);
                string error=request.error ?? url;
#else
            string path=Path.Combine(Application.streamingAssetsPath,"Cinderport","Music", id+".ogg");
            using (var req=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,AudioType.OGGVORBIS))
            {
                yield return req.SendWebRequest();
                AudioClip clip=req.result==UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null;
                string error=req.error;
#endif
                if (!clip)
                {
                    unavailable.Add(id);
                    Debug.LogWarning("Cannot load "+id+". Keeping the scene soundtrack. "+error);
                }
                else if(target!=id) ReleaseClip(clip);
                else
                {
                    // Keep the louder part of any unfinished fade.
                    int use=level[0]<=level[1]?0:1;
                    var deck=decks[use];
                    deck.Stop();
                    if (deck.clip) ReleaseClip(deck.clip);
                    level[use]=0;
                    deck.volume=0;
                    clip.name=id.Title();
                    deck.clip=clip;
                    deck.loop=id.Loops();
                    track[use]=playing=id;
                }
            }
            fetching=false;
        }

        void ReleaseClip(AudioClip clip)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (bundles.TryGetValue(clip,out var bundle))
            {
                bundles.Remove(clip);
                bundle.Unload(true);
            }
#else
            Destroy(clip);
#endif
        }

        void OnDestroy()
        {
            if (drums && drums.clip) Destroy(drums.clip);
            if (manager) manager.Mix(1);
            foreach(var source in decks) if (source && source.clip) ReleaseClip(source.clip);
        }
    }
}
