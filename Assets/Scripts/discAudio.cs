using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(AudioSource))]
public class discAudio : MonoBehaviour
{
    [Header("Recorded Audio")]
    public AudioClip[] recordings;

    [Header("Volume")]
    [Range(0f, 1f)]
    public float effectsVolume = 0.8f;

    [Header("Collision Audio")]
    public float minimumImpactSpeed = 1.2f;
    public float impactCooldown = 0.15f;

    private AudioSource audioSource;
    private float lastImpactTime = -100f;

    private Dictionary<string, List<AudioClip>> audioGroups =
        new Dictionary<string, List<AudioClip>>();

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        // Organize recordings based on their filenames
        foreach (AudioClip clip in recordings)
        {
            if (clip == null)
                continue;

            string category = clip.name;

            // Remove numbers from the end of the filename
            while (category.Length > 0 &&
                   char.IsDigit(category[category.Length - 1]))
            {
                category = category.Substring(
                    0, category.Length - 1
                );
            }

            category = category.Trim();

            if (!audioGroups.ContainsKey(category))
                audioGroups[category] = new List<AudioClip>();

            audioGroups[category].Add(clip);
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Load Audio From Assets/Audio")]
    void LoadAudioFromFolder()
    {
        List<AudioClip> clips = new List<AudioClip>();

        string[] guids = AssetDatabase.FindAssets(
            "t:AudioClip",
            new[] { "Assets/Audio" }
        );

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            AudioClip clip =
                AssetDatabase.LoadAssetAtPath<AudioClip>(path);

            if (clip != null)
                clips.Add(clip);
        }

        clips.Sort((a, b) =>
            string.CompareOrdinal(a.name, b.name));

        Undo.RecordObject(this, "Load Disc Audio");
        recordings = clips.ToArray();
        EditorUtility.SetDirty(this);

        Debug.Log(
            "Loaded " + recordings.Length +
            " recordings from Assets/Audio"
        );
    }
#endif

    void PlayCategory(string category, float volume = 1f)
    {
        if (!audioGroups.TryGetValue(
            category, out List<AudioClip> options))
            return;

        if (options.Count == 0)
            return;

        AudioClip selectedClip =
            options[Random.Range(0, options.Count)];

        audioSource.PlayOneShot(
            selectedClip,
            effectsVolume * volume
        );
    }

    // Disc release
    public void PlayThrow()
    {
        PlayCategory("Throwing");
    }

    // Successful hole completion
    public void PlayBasketCatch()
    {
        PlayCategory("Chains", 0.85f);
    }

    // Disc entering leaves
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<leafSlowdown>() != null)
        {
            PlayCategory("Leaves", 0.65f);
        }
    }

    // Physical collisions
    void OnCollisionEnter(Collision collision)
    {
        float impactSpeed =
            collision.relativeVelocity.magnitude;

        if (impactSpeed < minimumImpactSpeed)
            return;

        if (Time.time - lastImpactTime < impactCooldown)
            return;

        string objectName = "";

        // Check collider and parent names
        Transform current = collision.collider.transform;

        while (current != null)
        {
            objectName += " " + current.name.ToLowerInvariant();
            current = current.parent;
        }

        bool playedSound = false;

        if (objectName.Contains("rock"))
        {
            PlayCategory("Rock");
            playedSound = true;
        }
        else if (objectName.Contains("band"))
        {
            PlayCategory("Band");
            playedSound = true;
        }
        else if (objectName.Contains("pole"))
        {
            PlayCategory("Pole");
            playedSound = true;
        }
        else if (objectName.Contains("chain"))
        {
            PlayCategory("Chains");
            playedSound = true;
        }
        else if (objectName.Contains("basket"))
        {
            PlayCategory("Basket");
            playedSound = true;
        }
        else if (objectName.Contains("spruce") ||
                 objectName.Contains("tree") ||
                 objectName.Contains("stump") ||
                 objectName.Contains("trunk"))
        {
            PlayCategory("Tree");
            playedSound = true;
        }
        else if (objectName.Contains("ground") ||
                 objectName.Contains("plane") ||
                 objectName.Contains("terrain") ||
                 objectName.Contains("grass") ||
                 objectName.Contains("floor"))
        {
            Rigidbody rb = GetComponent<Rigidbody>();

            float horizontalSpeed = new Vector3(
                rb.linearVelocity.x,
                0f,
                rb.linearVelocity.z
            ).magnitude;

            if (horizontalSpeed > 7f)
                PlayCategory("Skip");
            else if (horizontalSpeed > 3f)
                PlayCategory("Ground");
            else if (horizontalSpeed > 1f)
                PlayCategory("Rollout");
            else
                PlayCategory("Ground");

            playedSound = true;
        }

        if (playedSound)
            lastImpactTime = Time.time;
    }
}