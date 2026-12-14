using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Tidywick
{
    public sealed class Score
    {
        readonly AudioSource music, sfx;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Island island;
        readonly Journal prefs;
        readonly MonoBehaviour host;
        Coroutine phrase;
        public bool IsRinging => phrase != null;
        public event System.Action<int> Chimed;
        public event System.Action SongFinished;

        public Score(GameObject owner, Island island, Journal prefs)
        {
            this.island = island;
            this.prefs = prefs;
            host = owner.GetComponent<TidywickGame>();
            music = owner.AddComponent<AudioSource>();
            sfx = owner.AddComponent<AudioSource>();
            music.playOnAwake = sfx.playOnAwake = false;
            music.loop = true;
            music.clip = Clip("harbor");
            music.volume = .34f;
            foreach (var name in new[] { "click", "pocket", "soft", "pack", "packed" }) Clip(name);
            foreach (var room in island.rooms) Clip("star" + room.pitch);
            host.StartCoroutine(LoadMusic());
        }

        AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Resources.Load<AudioClip>("Sound/" + name);
            return clip;
        }

        IEnumerator LoadMusic()
        {
            while (music.clip.loadState == AudioDataLoadState.Loading) yield return null;
            Sync();
        }

        public void Sync()
        {
            if (prefs.quiet) music.Stop();
            else Wake();
        }

        public void Wake() { if (!prefs.quiet && music.clip.loadState == AudioDataLoadState.Loaded && !music.isPlaying) music.Play(); }

        void Sound(string name, float gain = 1)
        {
            if (prefs.silent) return;
            var clip = Clip(name);
            if (clip.loadState == AudioDataLoadState.Loaded) sfx.PlayOneShot(clip, gain);
            else host.StartCoroutine(PlayWhenReady(clip, gain));
        }

        IEnumerator PlayWhenReady(AudioClip clip, float gain)
        {
            while (clip.loadState == AudioDataLoadState.Loading) yield return null;
            if (!prefs.silent && clip.loadState == AudioDataLoadState.Loaded) sfx.PlayOneShot(clip, gain);
        }

        public void Click() { Wake(); Sound("click", .6f); }
        public void Pocket() => Sound("pocket");
        public void Soft() => Sound("soft");
        public void Pack(bool complete, int count) => Sound(complete ? "packed" : "pack", count % 2 == 0 ? .9f : 1);
        public void Arrive(int index)
        {
            Sound("star" + island.rooms[index].pitch, .76f);
            Chimed?.Invoke(index);
        }

        public void StopSong()
        {
            if (phrase != null) host.StopCoroutine(phrase);
            phrase = null;
        }

        public void Song(int first, int notes)
        {
            StopSong();
            if (notes > 0) phrase = host.StartCoroutine(Ring(first, notes));
        }

        IEnumerator Ring(int first, int notes)
        {
            for (int i = 0; i < notes; i++)
            {
                Arrive(first + i);
                yield return new WaitForSecondsRealtime(i % 6 == 5 ? .94f : i % 6 == 2 ? .56f : .37f);
            }
            phrase = null;
            SongFinished?.Invoke();
        }
    }
}
