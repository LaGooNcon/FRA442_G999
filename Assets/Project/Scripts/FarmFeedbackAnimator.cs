using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class FarmFeedbackAnimator : MonoBehaviour
{
    public static FarmFeedbackAnimator Instance { get; private set; }

    [Header("Collectible & Particle Sprites")]
    public Sprite eggIconSprite;
    public Sprite milkIconSprite;
    public Sprite riceIconSprite;
    public Sprite cornIconSprite;
    public Sprite durianIconSprite;
    public Sprite sparkleSprite;

    [Header("Text & Sorting")]
    public TMP_FontAsset worldFont;
    public string sortingLayerName = "Objects";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        if (worldFont == null) worldFont = TMP_Settings.defaultFontAsset;
    }

    private Vector3 GetHudStockWorldTarget()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 wp = cam.ViewportToWorldPoint(new Vector3(0.38f, 0.94f, Mathf.Abs(cam.transform.position.z)));
            wp.z = 0f;
            return wp;
        }
        return new Vector3(-4f, 13.5f, 0f);
    }

    public void PlayCollectEggs(Vector3 origin, int count, IList<Transform> chickenTransforms = null)
    {
        if (count <= 0) return;

        // 1. Joyful staggered hop on every active chicken
        if (chickenTransforms != null)
        {
            for (int i = 0; i < chickenTransforms.Count; i++)
            {
                if (chickenTransforms[i] != null && chickenTransforms[i].gameObject.activeInHierarchy)
                {
                    TriggerHopBounce(chickenTransforms[i], hopHeight: 0.72f, duration: 0.42f, delay: i * 0.06f, tiltDeg: 10f);
                }
            }
        }

        // 2. Pop & swoop Egg icons toward Stock HUD
        int iconCount = Mathf.Clamp(count, 1, 6);
        Vector3 hudTarget = GetHudStockWorldTarget();
        for (int i = 0; i < iconCount; i++)
        {
            Vector3 startPos = origin + new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(-0.8f, 1.2f), 0f);
            SpawnFlyingIcon(eggIconSprite, startPos, hudTarget, baseScale: 1.55f, delay: i * 0.055f, tint: Color.white);
        }

        // 3. Warm golden sparkle burst
        SpawnSparkleBurst(origin + Vector3.up * 0.8f, 10, new Color(1f, 0.92f, 0.48f), new Color(1f, 0.98f, 0.85f), 3.6f);

        // 4. Floating pop text
        string label = count == 1 ? "+1 Egg!" : $"+{count} Eggs!";
        SpawnFloatingText(origin + new Vector3(0f, 2.2f, 0f), label, new Color(1f, 0.92f, 0.45f));
    }

    public void PlayCollectMilk(Vector3 origin, int count, IList<Transform> cowVisualTransforms = null)
    {
        if (count <= 0) return;

        // 1. Happy bounce + wiggle on every active cow visual (child transform, safe with PastureCowRoamer!)
        if (cowVisualTransforms != null)
        {
            for (int i = 0; i < cowVisualTransforms.Count; i++)
            {
                if (cowVisualTransforms[i] != null && cowVisualTransforms[i].gameObject.activeInHierarchy)
                {
                    TriggerHopBounce(cowVisualTransforms[i], hopHeight: 0.55f, duration: 0.46f, delay: i * 0.08f, tiltDeg: 8f);
                }
            }
        }

        // 2. Pop & swoop Milk Bottle icons toward Stock HUD
        int iconCount = Mathf.Clamp(count, 1, 6);
        Vector3 hudTarget = GetHudStockWorldTarget();
        for (int i = 0; i < iconCount; i++)
        {
            Vector3 startPos = origin + new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(-0.6f, 1.0f), 0f);
            SpawnFlyingIcon(milkIconSprite, startPos, hudTarget, baseScale: 1.65f, delay: i * 0.06f, tint: Color.white);
        }

        // 3. Fresh milk splash + sky-blue sparkle burst
        SpawnSparkleBurst(origin + Vector3.up * 0.6f, 12, new Color(0.95f, 0.99f, 1f), new Color(0.45f, 0.84f, 1f), 3.8f);

        // 4. Floating pop text
        SpawnFloatingText(origin + new Vector3(0f, 2.1f, 0f), $"+{count} Milk!", new Color(0.62f, 0.92f, 1f));
    }

    public void PlayHarvestCrop(Vector3 origin, CropType cropType, int yieldAmount, Transform plotBedTransform = null)
    {
        if (yieldAmount <= 0) return;

        // 1. Plot spring pulse
        if (plotBedTransform != null)
        {
            TriggerScalePulse(plotBedTransform, punchFactor: 1.07f, duration: 0.32f);
        }

        Sprite icon = GetCropIcon(cropType);
        Color c1, c2, textCol;
        switch (cropType)
        {
            case CropType.Corn:
                c1 = new Color(1f, 0.88f, 0.25f);
                c2 = new Color(0.48f, 0.92f, 0.36f);
                textCol = new Color(1f, 0.94f, 0.38f);
                break;
            case CropType.Durian:
                c1 = new Color(0.88f, 0.90f, 0.24f);
                c2 = new Color(0.32f, 0.85f, 0.42f);
                textCol = new Color(0.96f, 0.95f, 0.35f);
                break;
            default:
                c1 = new Color(1f, 0.84f, 0.32f);
                c2 = new Color(0.98f, 0.95f, 0.65f);
                textCol = new Color(1f, 0.92f, 0.50f);
                break;
        }

        // 2. Pop & swoop crop icons toward Stock HUD (balanced sizes per sprite PPU)
        int iconCount = Mathf.Clamp(yieldAmount + 1, 2, 5);
        Vector3 hudTarget = GetHudStockWorldTarget();
        float iconScale = cropType switch
        {
            CropType.Corn => 0.78f,
            CropType.Durian => 1.85f,
            _ => 0.95f
        };
        for (int i = 0; i < iconCount; i++)
        {
            Vector3 startPos = origin + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-0.8f, 0.6f), 0f);
            SpawnFlyingIcon(icon, startPos, hudTarget, baseScale: iconScale, delay: i * 0.06f, tint: Color.white);
        }

        // 3. Harvest sparkle / leaf burst
        SpawnSparkleBurst(origin, 12, c1, c2, 3.4f);

        // 4. Floating pop text
        string cropName = FarmManager.GetCropDisplayName(cropType);
        SpawnFloatingText(origin + new Vector3(0f, 1.4f, 0f), $"+{yieldAmount} {cropName}!", textCol);
    }

    public void PlayPlantCrop(Vector3 origin, Transform plotBedTransform = null)
    {
        if (plotBedTransform != null)
        {
            TriggerScalePulse(plotBedTransform, punchFactor: 0.94f, duration: 0.22f);
        }
        SpawnSparkleBurst(origin + Vector3.down * 0.5f, 6, new Color(0.55f, 0.92f, 0.45f), new Color(0.82f, 0.66f, 0.42f), 2.2f);
    }

    public void PlayFeedAnimals(Vector3 origin, CropType feedCrop, IList<Transform> animalTransforms = null)
    {
        if (animalTransforms != null)
        {
            for (int i = 0; i < animalTransforms.Count; i++)
            {
                if (animalTransforms[i] != null && animalTransforms[i].gameObject.activeInHierarchy)
                {
                    TriggerHopBounce(animalTransforms[i], hopHeight: 0.42f, duration: 0.35f, delay: i * 0.05f, tiltDeg: 6f);
                }
            }
        }

        Sprite foodIcon = GetCropIcon(feedCrop);
        Vector3 dropStart = origin + new Vector3(0f, 2.8f, 0f);
        SpawnFlyingIcon(foodIcon, dropStart, origin, baseScale: 1.4f, delay: 0f, tint: Color.white);
        SpawnSparkleBurst(origin + Vector3.up * 0.6f, 8, new Color(0.45f, 1f, 0.60f), new Color(1f, 0.95f, 0.55f), 2.8f);
        SpawnFloatingText(origin + new Vector3(0f, 2.0f, 0f), "Fed +90s!", new Color(0.48f, 1f, 0.62f));
    }

    private Sprite GetCropIcon(CropType type) => type switch
    {
        CropType.Corn => cornIconSprite != null ? cornIconSprite : riceIconSprite,
        CropType.Durian => durianIconSprite != null ? durianIconSprite : riceIconSprite,
        _ => riceIconSprite
    };

    private void SpawnFlyingIcon(Sprite sprite, Vector3 startPos, Vector3 endPos, float baseScale, float delay, Color tint)
    {
        if (sprite == null) return;
        var go = new GameObject("FX_FlyingIcon", typeof(SpriteRenderer), typeof(FlyingCollectibleFX));
        go.transform.position = startPos;

        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = tint;
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = 68;

        var fx = go.GetComponent<FlyingCollectibleFX>();
        fx.Init(startPos, endPos, baseScale, delay, sr);
    }

    private void SpawnSparkleBurst(Vector3 center, int count, Color colorA, Color colorB, float speed)
    {
        if (sparkleSprite == null) return;
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("FX_Sparkle", typeof(SpriteRenderer), typeof(SparkleParticleFX));
            go.transform.position = center;

            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sparkleSprite;
            sr.color = Color.Lerp(colorA, colorB, Random.value);
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = 66;

            float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.28f, 0.28f);
            float spd = speed * Random.Range(0.55f, 1.25f);
            Vector2 vel = new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + 1.2f);

            var fx = go.GetComponent<SparkleParticleFX>();
            fx.Init(vel, Random.Range(0.45f, 0.70f), Random.Range(1.15f, 1.85f), sr);
        }
    }

    private void SpawnFloatingText(Vector3 pos, string message, Color color)
    {
        var go = new GameObject("FX_FloatText", typeof(RectTransform), typeof(MeshRenderer), typeof(TextMeshPro), typeof(FloatingPopTextFX));
        go.transform.position = pos;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(8f, 2f);

        var mr = go.GetComponent<MeshRenderer>();
        mr.sortingLayerName = sortingLayerName;

        var tmp = go.GetComponent<TextMeshPro>();
        tmp.font = worldFont != null ? worldFont : TMP_Settings.defaultFontAsset;
        tmp.text = message;
        tmp.fontSize = 7.8f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = new Color32(14, 18, 28, 240);
        tmp.sortingOrder = 72;

        go.GetComponent<FloatingPopTextFX>().Init(pos, color, tmp);
    }

    private static void TriggerHopBounce(Transform target, float hopHeight, float duration, float delay, float tiltDeg)
    {
        var comp = target.GetComponent<TransformBounceFX>();
        if (comp == null) comp = target.gameObject.AddComponent<TransformBounceFX>();
        comp.PlayHop(hopHeight, duration, delay, tiltDeg);
    }

    private static void TriggerScalePulse(Transform target, float punchFactor, float duration)
    {
        var comp = target.GetComponent<TransformBounceFX>();
        if (comp == null) comp = target.gameObject.AddComponent<TransformBounceFX>();
        comp.PlayScalePulse(punchFactor, duration);
    }
}

public class FlyingCollectibleFX : MonoBehaviour
{
    private Vector3 startPos;
    private Vector3 peakPos;
    private Vector3 endPos;
    private float baseScale;
    private float delay;
    private float elapsed;
    private float spinSpeed;
    private SpriteRenderer sr;

    private const float PopPhaseDuration = 0.36f;
    private const float SwoopPhaseDuration = 0.46f;

    public void Init(Vector3 start, Vector3 end, float scale, float startDelay, SpriteRenderer renderer)
    {
        startPos = start;
        endPos = end;
        peakPos = start + new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(2.0f, 3.0f), 0f);
        baseScale = scale;
        delay = startDelay;
        sr = renderer;
        spinSpeed = Random.Range(-220f, 220f);
        elapsed = 0f;
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        if (delay > 0f)
        {
            delay -= Time.deltaTime;
            return;
        }

        elapsed += Time.deltaTime;

        if (elapsed <= PopPhaseDuration)
        {
            float t = Mathf.Clamp01(elapsed / PopPhaseDuration);
            float easeOut = 1f - (1f - t) * (1f - t);
            Vector3 pos = Vector3.Lerp(startPos, peakPos, easeOut);
            pos.y += Mathf.Sin(t * Mathf.PI) * 0.6f;
            transform.position = pos;

            // Elastic pop scale
            float sc = baseScale * (t < 0.65f
                ? Mathf.Lerp(0.15f, 1.22f, t / 0.65f)
                : Mathf.Lerp(1.22f, 1.0f, (t - 0.65f) / 0.35f));
            transform.localScale = new Vector3(sc, sc, 1f);
            transform.Rotate(0f, 0f, spinSpeed * 0.35f * Time.deltaTime);
        }
        else
        {
            float t = Mathf.Clamp01((elapsed - PopPhaseDuration) / SwoopPhaseDuration);
            float easeIn = t * t;
            Vector3 mid = (peakPos + endPos) * 0.5f + new Vector3(0f, 2.2f, 0f);
            Vector3 p0 = Vector3.Lerp(peakPos, mid, easeIn);
            Vector3 p1 = Vector3.Lerp(mid, endPos, easeIn);
            transform.position = Vector3.Lerp(p0, p1, easeIn);

            float sc = Mathf.Lerp(baseScale, baseScale * 0.35f, easeIn);
            transform.localScale = new Vector3(sc, sc, 1f);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

            if (sr != null && t > 0.7f)
            {
                Color c = sr.color;
                c.a = Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f);
                sr.color = c;
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}

public class SparkleParticleFX : MonoBehaviour
{
    private Vector2 velocity;
    private float lifetime;
    private float elapsed;
    private float startScale;
    private SpriteRenderer sr;
    private Color startColor;

    public void Init(Vector2 vel, float life, float scale, SpriteRenderer renderer)
    {
        velocity = vel;
        lifetime = life;
        startScale = scale;
        sr = renderer;
        startColor = renderer.color;
        transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);

        velocity.y -= 5.5f * Time.deltaTime;
        velocity *= (1f - 1.8f * Time.deltaTime);
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, 260f * Time.deltaTime);

        float sc = startScale * (1f - t * 0.85f);
        transform.localScale = new Vector3(sc, sc, 1f);

        if (sr != null)
        {
            Color c = startColor;
            c.a = 1f - t * t;
            sr.color = c;
        }

        if (t >= 1f) Destroy(gameObject);
    }
}

public class FloatingPopTextFX : MonoBehaviour
{
    private Vector3 startPos;
    private Color baseColor;
    private TMP_Text tmp;
    private float elapsed;
    private const float Duration = 0.95f;

    public void Init(Vector3 pos, Color color, TMP_Text textComp)
    {
        startPos = pos;
        baseColor = color;
        tmp = textComp;
        elapsed = 0f;
        transform.localScale = new Vector3(0.4f, 0.4f, 1f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Duration);

        float yOff = Mathf.Lerp(0f, 2.4f, 1f - (1f - t) * (1f - t));
        transform.position = startPos + new Vector3(0f, yOff, 0f);

        float sc = t < 0.22f
            ? Mathf.Lerp(0.4f, 1.22f, t / 0.22f)
            : (t < 0.38f ? Mathf.Lerp(1.22f, 1.0f, (t - 0.22f) / 0.16f) : 1.0f);
        transform.localScale = new Vector3(sc, sc, 1f);

        if (tmp != null && t > 0.62f)
        {
            Color c = baseColor;
            c.a = Mathf.Lerp(1f, 0f, (t - 0.62f) / 0.38f);
            tmp.color = c;
        }

        if (t >= 1f) Destroy(gameObject);
    }
}

public class TransformBounceFX : MonoBehaviour
{
    private bool hasBaseTransform = false;
    private Vector3 baseLocalPos;
    private Vector3 baseLocalScale;
    private Quaternion baseLocalRot;

    private bool isPlaying = false;
    private bool isHopMode = true;
    private float hopHeight;
    private float punchFactor;
    private float duration;
    private float delay;
    private float tiltDeg;
    private float elapsed;

    private void CacheBaseIfIdle()
    {
        if (!hasBaseTransform)
        {
            baseLocalPos = transform.localPosition;
            baseLocalScale = transform.localScale;
            baseLocalRot = transform.localRotation;
            hasBaseTransform = true;
        }
    }

    public void PlayHop(float height, float dur, float startDelay, float tilt)
    {
        if (!isPlaying) CacheBaseIfIdle();
        isHopMode = true;
        hopHeight = height;
        duration = Mathf.Max(0.15f, dur);
        delay = Mathf.Max(0f, startDelay);
        tiltDeg = tilt;
        elapsed = 0f;
        isPlaying = true;
    }

    public void PlayScalePulse(float factor, float dur)
    {
        if (!isPlaying) CacheBaseIfIdle();
        isHopMode = false;
        punchFactor = factor;
        duration = Mathf.Max(0.12f, dur);
        delay = 0f;
        elapsed = 0f;
        isPlaying = true;
    }

    private void Update()
    {
        if (!isPlaying) return;
        if (delay > 0f)
        {
            delay -= Time.deltaTime;
            return;
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        if (isHopMode)
        {
            float arc = Mathf.Sin(t * Mathf.PI);
            transform.localPosition = baseLocalPos + new Vector3(0f, arc * hopHeight, 0f);

            // Squash at launch/land, stretch at peak
            float stretch = 1f + Mathf.Sin(t * Mathf.PI * 2f) * 0.14f;
            float invStretch = 1f / Mathf.Sqrt(stretch);
            transform.localScale = new Vector3(baseLocalScale.x * invStretch, baseLocalScale.y * stretch, baseLocalScale.z);

            float zTilt = Mathf.Sin(t * Mathf.PI * 2f) * tiltDeg;
            transform.localRotation = baseLocalRot * Quaternion.Euler(0f, 0f, zTilt);
        }
        else
        {
            float wave = Mathf.Sin(t * Mathf.PI);
            float s = Mathf.Lerp(1f, punchFactor, wave);
            transform.localScale = new Vector3(baseLocalScale.x * s, baseLocalScale.y * s, baseLocalScale.z);
        }

        if (t >= 1f)
        {
            transform.localPosition = baseLocalPos;
            transform.localScale = baseLocalScale;
            transform.localRotation = baseLocalRot;
            isPlaying = false;
            hasBaseTransform = false;
        }
    }
}
