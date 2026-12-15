using UnityEngine;

namespace VseNaSvoihMestah
{
    // Both arrangements share a tempo and loop length. Keep their playheads aligned
    // while scenes change so the melody continues through the transition.
    public sealed class StoryMusic : MonoBehaviour
    {
        private static StoryMusic current;
        private AudioSource home, memory;
        private float mix, level, target;
        private bool remembering;

        public static void SetScene(bool inMemory)
        {
            if (!Application.isPlaying) return;
            if (current == null)
            {
                current = new GameObject("Story music").AddComponent<StoryMusic>();
                DontDestroyOnLoad(current.gameObject);
                current.home = current.Track("HomeAir");
                current.memory = current.Track("MemoryAir");
                current.mix = inMemory ? 1 : 0;
                double start = AudioSettings.dspTime + .12;
                current.home.PlayScheduled(start);
                current.memory.PlayScheduled(start);
                SetLevel(Volume);
            }
            current.remembering = inMemory;
        }

        public static int Volume => Mathf.Clamp(PlayerPrefs.GetInt("Nadya.Volume", PlayerPrefs.GetInt("Nadya.Sound", 3) * 25), 0, 100);

        public static void SetLevel(int volume)
        {
            if (current != null) current.target = Mathf.Clamp01(volume / 100f) * .17f;
        }

        private AudioSource Track(string id)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = 0;
            source.loop = true;
            source.clip = Resources.Load<AudioClip>("Foley/" + id);
            return source;
        }

        private void Update()
        {
            float dt = Mathf.Min(.08f, Time.unscaledDeltaTime);
            level = Mathf.MoveTowards(level, target, dt * .55f);
            mix = Mathf.MoveTowards(mix, remembering ? 1 : 0, dt / 1.45f);
            home.volume = level * Mathf.Cos(mix * Mathf.PI / 2);
            memory.volume = level * Mathf.Sin(mix * Mathf.PI / 2);
        }
    }
}
