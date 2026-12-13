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
            Sync();
        }

        AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Resources.Load<AudioClip>("Sound/" + name);
            return clip;
        }

        public void Sync()
        {
            if (prefs.quiet) music.Stop();
            else Wake();
        }

        public void Wake() { if (!prefs.quiet && !music.isPlaying) music.Play(); }

        void Sound(string name, float gain = 1)
        {
            if (!prefs.silent) sfx.PlayOneShot(Clip(name), gain);
        }

        public void Click() { Wake(); Sound("click", .6f); }
        public void Pocket() => Sound("pocket");
        public void Soft() => Sound("soft");
        public void Pack(bool complete, int count) => Sound(complete ? "packed" : "pack", count % 2 == 0 ? .9f : 1);
        public void Arrive(int index) => Sound("star" + island.rooms[index].pitch, .76f);

        public void Song(int notes)
        {
            if (phrase != null) host.StopCoroutine(phrase);
            phrase = host.StartCoroutine(Ring(notes));
        }

        IEnumerator Ring(int notes)
        {
            for (int i = 0; i < notes; i++)
            {
                Arrive(i);
                yield return new WaitForSecondsRealtime(i == 2 ? .56f : .37f);
            }
            phrase = null;
        }
    }
}
