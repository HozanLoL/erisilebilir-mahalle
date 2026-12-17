using UnityEngine;

public sealed class NeighborhoodStopSignal : MonoBehaviour
{
    private AudioSource speaker;
    private AudioClip chime;
    private CharacterController player;
    private float nextNotice;

    private void OnEnable()
    {
        if (speaker == null)
        {
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 1f;
            speaker.minDistance = 1.2f;
            speaker.maxDistance = 12f;
            speaker.volume = .27f;
            const int rate = 16000;
            var samples = new float[rate / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate;
                float part = time < .23f ? time : time - .23f;
                float tone = time < .23f ? 520f : 690f;
                samples[i] = Mathf.Sin(part * tone * 2f * Mathf.PI) *
                    Mathf.Clamp01(part * 130f) * Mathf.Max(0f, 1f - part * 4.7f) * .27f;
            }
            chime = AudioClip.Create("Durak bilgi uyarısı", samples.Length, 1, rate, false);
            chime.SetData(samples, 0);
        }
        player = FindAnyObjectByType<CharacterController>();
        nextNotice = Time.time + 1.1f;
    }

    private void Update()
    {
        if (player != null && Time.time >= nextNotice && (player.transform.position - transform.position).sqrMagnitude < 75f)
        {
            nextNotice = Time.time + 9f;
            speaker.PlayOneShot(chime);
        }
    }

    private void OnDestroy()
    {
        if (chime != null)
            Destroy(chime);
    }
}
