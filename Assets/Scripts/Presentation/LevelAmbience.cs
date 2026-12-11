using System;
using System.Collections.Generic;
using TheRPS.Audio;
using TheRPS.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace TheRPS.Presentation
{
    public class LevelAmbience : MonoBehaviour
    {
        public enum ParticleKind
        {
            Dust,
            Gold,
            Embers,
        }

        [Serializable]
        public class Mood
        {
            [Header("Key light and lamps")]
            public Color keyColor = Color.white;
            public float keyIntensity = 1f;
            public Color spotColor = Color.white;
            public float spotIntensity = 1f;
            public float spotAngle = 78f;
            [Tooltip("Spots over the other tables.")]
            public float sideSpots = 1f;
            [Tooltip("0..1 slow breathing of the table spot.")]
            public float spotShimmer;

            [Header("Coloured glows (neon, slots, lounge)")]
            public Color glowTint = Color.white;
            [Range(0f, 1f)] public float glowTintAmount;
            public float glowIntensity = 1f;
            [Range(0f, 1f)] public float glowFlicker;

            [Header("Ambient and fog")]
            public Color ambientSky = new Color(0.24f, 0.19f, 0.26f);
            public Color ambientEquator = new Color(0.14f, 0.11f, 0.12f);
            public Color ambientGround = new Color(0.06f, 0.045f, 0.045f);
            public Color fogColor = new Color(0.05f, 0.035f, 0.06f);
            public float fogDensity = 0.012f;

            [Header("Screen")]
            [Tooltip("Colour and strength (alpha) of the dark edges of the screen.")]
            public Color vignette = new Color(0f, 0f, 0f, 0.45f);
            public float fieldOfView = 60f;
            [Tooltip("Colour of the level in the UI (banner, LEVEL text).")]
            public Color uiColor = new Color(0.918f, 0.345f, 0.047f);

            [Header("Particles over the table")]
            public ParticleKind particles = ParticleKind.Dust;

            [Header("Sound")]
            public float musicPitch = 1f;
            [Tooltip("Low-pass cutoff of the music in Hz (22000 = clear).")]
            public float musicCutoff = 22000f;
            [Tooltip("Heartbeats per minute at full HP (0 = no heartbeat).")]
            public float heartbeatBpm;
            [Tooltip("Heartbeats per minute when the local player is almost dead.")]
            public float heartbeatBpmLowHp;
        }

        [SerializeField] private float fadeSpeed = 1.2f;
        [Tooltip("Soft round dot used by the particles (additive). Set by Tools / RPS / Style Game Scene.")]
        [SerializeField] private Material particleMaterial;
        [Tooltip("Centre of the match table, at the cloth.")]
        [SerializeField] private Vector3 tableCentre = new Vector3(14.8f, 2.1f, -7.8f);

        [SerializeField] private Mood[] moods =
        {
            new Mood(),

            new Mood
            {
                keyColor = new Color(1f, 0.8f, 0.45f), keyIntensity = 1.3f,
                spotColor = new Color(1f, 0.82f, 0.48f), spotIntensity = 1.5f, spotAngle = 72f, sideSpots = 1.1f, spotShimmer = 0.12f,
                glowTint = new Color(1f, 0.72f, 0.2f), glowTintAmount = 0.65f, glowIntensity = 1.25f,
                ambientSky = new Color(0.32f, 0.23f, 0.1f), ambientEquator = new Color(0.19f, 0.13f, 0.05f), ambientGround = new Color(0.07f, 0.05f, 0.02f),
                fogColor = new Color(0.1f, 0.066f, 0.02f), fogDensity = 0.014f,
                vignette = new Color(0.16f, 0.09f, 0f, 0.55f), fieldOfView = 60f,
                uiColor = new Color(1f, 0.78f, 0.25f),
                particles = ParticleKind.Gold,
                musicPitch = 1.04f,
            },

            new Mood
            {
                keyColor = new Color(1f, 0.25f, 0.2f), keyIntensity = 0.55f,
                spotColor = new Color(1f, 0.45f, 0.38f), spotIntensity = 1.35f, spotAngle = 56f, sideSpots = 0f,
                glowTint = new Color(1f, 0.06f, 0.04f), glowTintAmount = 0.9f, glowIntensity = 0.5f, glowFlicker = 1f,
                ambientSky = new Color(0.09f, 0.018f, 0.018f), ambientEquator = new Color(0.045f, 0.008f, 0.008f), ambientGround = new Color(0.015f, 0.002f, 0.002f),
                fogColor = new Color(0.035f, 0f, 0.004f), fogDensity = 0.045f,
                vignette = new Color(0.09f, 0f, 0f, 0.85f), fieldOfView = 55f,
                uiColor = new Color(1f, 0.16f, 0.12f),
                particles = ParticleKind.Embers,
                musicPitch = 0.94f, musicCutoff = 1600f,
                heartbeatBpm = 62f, heartbeatBpmLowHp = 118f,
            },
        };

        private struct LightInfo
        {
            public Light Light;
            public Color Color;
            public float Intensity;
            public float Seed;
        }

        private readonly List<LightInfo> keys = new List<LightInfo>();
        private readonly List<LightInfo> sideSpots = new List<LightInfo>();
        private readonly List<LightInfo> glows = new List<LightInfo>();
        private LightInfo matchSpot;
        private float matchSpotAngle;

        private readonly Mood current = new Mood();
        private readonly float[] particleWeights = new float[3];
        private readonly ParticleSystem[] particleSystems = new ParticleSystem[3];

        private readonly float[] particleRates = { 18f, 26f, 40f };
        private int levelShown = -1;

        private Image vignetteImage;
        private Camera viewCamera;

        private AudioSource heartSource;
        private AudioClip heartClip;
        private float nextBeat;
        private float beatStarted = -10f;

        private void Start()
        {
            FindLights();
            CreateVignette();
            CreateParticles();
            CreateHeartbeat();
            TheRPS.UI.LevelBanner.Attach(this);
        }

        private void OnDestroy()
        {
            GameAudio.SetMusicMood(1f, 22000f);
        }

        public Mood MoodOf(int levelIndex) => moods[LevelDatabase.Wrap(levelIndex) % moods.Length];

#if UNITY_EDITOR

        public static int PreviewLevel = -1;
#endif

        public static int LevelOf(GameManager game)
        {
#if UNITY_EDITOR
            if (PreviewLevel >= 0) return PreviewLevel;
#endif
            return game.LevelIndex;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || !game.IsSpawned) return;

            int level = LevelOf(game);
            Mood target = MoodOf(level);

            bool first = levelShown < 0;
            float t = first ? 1f : 1f - Mathf.Exp(-fadeSpeed * Time.deltaTime);
            levelShown = level;
            Blend(current, target, t);
            for (int i = 0; i < particleWeights.Length; i++)
            {
                particleWeights[i] = Mathf.Lerp(particleWeights[i], (int)target.particles == i ? 1f : 0f, t);
            }

            float pulse = Heartbeat(game, target);
            Apply(pulse);
            if (first) FillParticles();
        }

        private void FillParticles()
        {
            for (int i = 0; i < particleSystems.Length; i++)
            {
                if (particleSystems[i] == null || particleWeights[i] < 0.5f) continue;
                particleSystems[i].Simulate(12f, true, true);
                particleSystems[i].Play();
            }
        }

        private static void Blend(Mood m, Mood to, float t)
        {
            m.keyColor = Color.Lerp(m.keyColor, to.keyColor, t);
            m.keyIntensity = Mathf.Lerp(m.keyIntensity, to.keyIntensity, t);
            m.spotColor = Color.Lerp(m.spotColor, to.spotColor, t);
            m.spotIntensity = Mathf.Lerp(m.spotIntensity, to.spotIntensity, t);
            m.spotAngle = Mathf.Lerp(m.spotAngle, to.spotAngle, t);
            m.sideSpots = Mathf.Lerp(m.sideSpots, to.sideSpots, t);
            m.spotShimmer = Mathf.Lerp(m.spotShimmer, to.spotShimmer, t);
            m.glowTint = Color.Lerp(m.glowTint, to.glowTint, t);
            m.glowTintAmount = Mathf.Lerp(m.glowTintAmount, to.glowTintAmount, t);
            m.glowIntensity = Mathf.Lerp(m.glowIntensity, to.glowIntensity, t);
            m.glowFlicker = Mathf.Lerp(m.glowFlicker, to.glowFlicker, t);
            m.ambientSky = Color.Lerp(m.ambientSky, to.ambientSky, t);
            m.ambientEquator = Color.Lerp(m.ambientEquator, to.ambientEquator, t);
            m.ambientGround = Color.Lerp(m.ambientGround, to.ambientGround, t);
            m.fogColor = Color.Lerp(m.fogColor, to.fogColor, t);
            m.fogDensity = Mathf.Lerp(m.fogDensity, to.fogDensity, t);
            m.vignette = Color.Lerp(m.vignette, to.vignette, t);
            m.fieldOfView = Mathf.Lerp(m.fieldOfView, to.fieldOfView, t);
            m.uiColor = Color.Lerp(m.uiColor, to.uiColor, t);
            m.musicPitch = Mathf.Lerp(m.musicPitch, to.musicPitch, t);

            m.musicCutoff = Mathf.Exp(Mathf.Lerp(Mathf.Log(m.musicCutoff), Mathf.Log(to.musicCutoff), t));
        }

        private void Apply(float pulse)
        {
            Mood m = current;
            float time = Time.time;

            foreach (LightInfo key in keys)
            {
                if (key.Light == null) continue;
                key.Light.color = key.Color * m.keyColor;
                key.Light.intensity = key.Intensity * m.keyIntensity;
            }

            if (matchSpot.Light != null)
            {
                float shimmer = 1f + m.spotShimmer * Mathf.Sin(time * 1.7f) * 0.6f + m.spotShimmer * Mathf.Sin(time * 4.3f) * 0.4f;
                matchSpot.Light.color = matchSpot.Color * m.spotColor;
                matchSpot.Light.intensity = matchSpot.Intensity * m.spotIntensity * shimmer * (1f + 0.35f * pulse);
                matchSpot.Light.spotAngle = m.spotAngle;
                matchSpot.Light.innerSpotAngle = m.spotAngle * 0.5f;
            }

            foreach (LightInfo spot in sideSpots)
            {
                if (spot.Light == null) continue;
                spot.Light.color = spot.Color * m.spotColor;
                spot.Light.intensity = spot.Intensity * m.sideSpots;
                spot.Light.enabled = m.sideSpots > 0.02f;
            }

            foreach (LightInfo glow in glows)
            {
                if (glow.Light == null) continue;
                glow.Light.color = Color.Lerp(glow.Color, m.glowTint, m.glowTintAmount);
                glow.Light.intensity = glow.Intensity * m.glowIntensity * Flicker(glow.Seed, m.glowFlicker);
            }

            RenderSettings.ambientSkyColor = m.ambientSky;
            RenderSettings.ambientEquatorColor = m.ambientEquator;
            RenderSettings.ambientGroundColor = m.ambientGround;
            RenderSettings.fogColor = m.fogColor;
            RenderSettings.fogDensity = m.fogDensity;

            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null)
            {
                viewCamera.backgroundColor = m.fogColor;
                viewCamera.fieldOfView = m.fieldOfView;
            }

            if (vignetteImage != null)
            {
                Color v = m.vignette;
                v.a = Mathf.Clamp01(v.a * (1f + 0.45f * pulse));
                vignetteImage.color = v;
            }

            for (int i = 0; i < particleSystems.Length; i++)
            {
                if (particleSystems[i] == null) continue;
                ParticleSystem.EmissionModule emission = particleSystems[i].emission;
                emission.rateOverTime = particleRates[i] * particleWeights[i];
            }

            GameAudio.SetMusicMood(m.musicPitch, m.musicCutoff);
        }

        private static float Flicker(float seed, float amount)
        {
            if (amount < 0.01f) return 1f;
            float n = Mathf.PerlinNoise(seed, Time.time * 2.2f);
            float drop = n < 0.32f ? Mathf.PerlinNoise(seed + 5f, Time.time * 30f) : 1f;
            float value = Mathf.Lerp(0.55f, 1.1f, n) * drop;
            return Mathf.Lerp(1f, value, amount);
        }

        private float Heartbeat(GameManager game, Mood target)
        {
            if (target.heartbeatBpm <= 0f || game.Phase == GamePhase.WaitingForPlayers || game.Phase == GamePhase.GameOver)
            {
                nextBeat = 0f;
                return BeatEnvelope();
            }

            float danger = 0f;
            int me = game.LocalSlot;
            if (me >= 0)
            {
                PlayerPublicState mine = game.GetPlayer(me);
                if (mine.MaxHp > 0) danger = 1f - Mathf.Clamp01((float)mine.Hp / mine.MaxHp);
            }

            float bpm = Mathf.Lerp(target.heartbeatBpm, target.heartbeatBpmLowHp, danger);
            if (nextBeat <= 0f) nextBeat = Time.time + 0.5f;
            if (Time.time >= nextBeat)
            {
                nextBeat = Time.time + 60f / bpm;
                beatStarted = Time.time;
                if (heartSource != null && heartClip != null)
                {
                    heartSource.PlayOneShot(heartClip, Mathf.Lerp(0.55f, 0.95f, danger) * GameAudio.EffectsVolume);
                }
            }

            return BeatEnvelope();
        }

        private float BeatEnvelope()
        {
            float s = Time.time - beatStarted;
            if (s < 0f || s > 0.8f) return 0f;
            float lub = Mathf.Exp(-s * 14f);
            float dub = s > 0.26f ? 0.7f * Mathf.Exp(-(s - 0.26f) * 14f) : 0f;
            return Mathf.Clamp01(lub + dub);
        }

        private void CreateHeartbeat()
        {
            heartSource = gameObject.AddComponent<AudioSource>();
            heartSource.playOnAwake = false;
            heartSource.spatialBlend = 0f;
            heartSource.priority = 64;

            const int rate = 44100;
            const float length = 0.62f;
            int frames = Mathf.CeilToInt(rate * length);
            var data = new float[frames];
            AddThump(data, rate, 0f, 1f);
            AddThump(data, rate, 0.26f, 0.75f);
            heartClip = AudioClip.Create("Heartbeat", frames, 1, rate, false);
            heartClip.SetData(data, 0);
        }

        private static void AddThump(float[] data, int rate, float at, float gain)
        {
            int start = Mathf.RoundToInt(at * rate);
            float phase = 0f;
            for (int i = start; i < data.Length; i++)
            {
                float s = (float)(i - start) / rate;
                if (s > 0.3f) break;
                float frequency = Mathf.Lerp(62f, 38f, s / 0.3f);
                phase += 2f * Mathf.PI * frequency / rate;
                float attack = Mathf.Clamp01(s / 0.006f);
                float envelope = attack * Mathf.Exp(-s * 17f);
                float body = Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f);
                data[i] += Mathf.Clamp(body * envelope * gain * 0.85f, -1f, 1f);
            }
        }

        private void FindLights()
        {
            Light bestSpot = null;
            float bestDistance = float.MaxValue;
            var spots = new List<Light>();

            foreach (Light light in FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (light.gameObject.scene != gameObject.scene) continue;
                var info = new LightInfo { Light = light, Color = light.color, Intensity = light.intensity, Seed = UnityEngine.Random.value * 100f };
                switch (light.type)
                {
                    case LightType.Directional:
                        keys.Add(info);
                        break;
                    case LightType.Spot:
                        spots.Add(light);
                        float d = Vector2.Distance(new Vector2(light.transform.position.x, light.transform.position.z), new Vector2(tableCentre.x, tableCentre.z));
                        if (d < bestDistance)
                        {
                            bestDistance = d;
                            bestSpot = light;
                        }
                        break;
                    case LightType.Point:
                        glows.Add(info);
                        break;
                }
            }

            foreach (Light spot in spots)
            {
                var info = new LightInfo { Light = spot, Color = spot.color, Intensity = spot.intensity };
                if (spot == bestSpot)
                {
                    matchSpot = info;
                    matchSpotAngle = spot.spotAngle;
                }
                else
                {
                    sideSpots.Add(info);
                }
            }

            current.spotAngle = matchSpotAngle > 0f ? matchSpotAngle : current.spotAngle;
        }

        private void CreateVignette()
        {
            Canvas canvas = FindGameCanvas();
            if (canvas == null) return;

            var go = new GameObject("Level Vignette", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetSiblingIndex(0);

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.Alpha8, false) { wrapMode = TextureWrapMode.Clamp, name = "Level Vignette" };
            var pixels = new byte[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u * 0.85f + v * v);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, r));
                    pixels[y * size + x] = (byte)(a * 255f);
                }
            }

            texture.SetPixelData(pixels, 0);
            texture.Apply(false, true);

            vignetteImage = go.GetComponent<Image>();
            vignetteImage.sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            vignetteImage.raycastTarget = false;
            vignetteImage.color = Color.clear;
        }

        public static Canvas FindGameCanvas()
        {
            TheRPS.UI.GameHud hud = FindAnyObjectByType<TheRPS.UI.GameHud>();
            return hud != null ? hud.GetComponentInParent<Canvas>() : null;
        }

        private void CreateParticles()
        {
            if (particleMaterial == null)
            {
                Debug.LogWarning("[LevelAmbience] No particle material: no particles over the table.", this);
                return;
            }

            particleSystems[(int)ParticleKind.Dust] = MakeParticles("Dust", new Color(1f, 0.9f, 0.75f, 0.35f), new Color(1f, 0.85f, 0.7f, 0.2f),
                new Vector3(0f, 2f, -1.7f), new Vector3(22f, 6f, 18f), new Vector2(8f, 12f), new Vector2(0.03f, 0.06f), Vector3.zero, 0.05f, false);
            particleSystems[(int)ParticleKind.Gold] = MakeParticles("Gold Glitter", new Color(1f, 0.85f, 0.35f, 1f), new Color(1f, 0.65f, 0.15f, 0.9f),
                new Vector3(0f, 5.8f, -1.7f), new Vector3(22f, 1f, 18f), new Vector2(10f, 14f), new Vector2(0.06f, 0.12f), new Vector3(0f, -0.5f, 0f), 0.12f, true);
            particleSystems[(int)ParticleKind.Embers] = MakeParticles("Embers", new Color(1f, 0.45f, 0.12f, 1f), new Color(1f, 0.12f, 0.05f, 0.9f),
                new Vector3(0f, -1.9f, -1.7f), new Vector3(22f, 0.4f, 18f), new Vector2(5f, 8f), new Vector2(0.03f, 0.07f), new Vector3(0f, 0.75f, 0f), 0.35f, true);
        }

        private ParticleSystem MakeParticles(string name, Color colorA, Color colorB, Vector3 offset, Vector3 box,
            Vector2 lifetime, Vector2 size, Vector3 velocity, float noise, bool twinkle)
        {
            var go = new GameObject("Level Particles - " + name);
            go.transform.SetParent(transform, false);
            go.transform.position = tableCentre + offset;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.playOnAwake = false;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(velocity.x, velocity.x);
            vel.y = new ParticleSystem.MinMaxCurve(velocity.y * 0.7f, velocity.y * 1.3f);
            vel.z = new ParticleSystem.MinMaxCurve(velocity.z, velocity.z);

            ParticleSystem.NoiseModule n = ps.noise;
            n.enabled = noise > 0f;
            n.strength = noise;
            n.frequency = 0.4f;
            n.scrollSpeed = 0.3f;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;

            if (twinkle)
            {
                ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
                sol.enabled = true;
                var curve = new AnimationCurve();
                for (int k = 0; k <= 12; k++) curve.AddKey(k / 12f, k % 2 == 0 ? 1f : 0.45f);
                sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Play();
            return ps;
        }
    }
}
