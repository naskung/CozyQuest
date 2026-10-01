using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyQuest
{
    /// <summary>The light over the day. The sun rises in the east at six, climbs, and sets at six; mid-afternoon it
    /// stands where the golden-hour art was set. Dawn and dusk are warm; at night a pale blue moon lights the village,
    /// the lanterns and the cottage lamp burn brighter, the sky and the fog go deep blue and the grade cools. The
    /// seasons tint the meadow grass: fresh in spring, golden in autumn, pale in winter.</summary>
    public sealed class VillageDaylight : MonoBehaviour
    {
        public Light sun;
        public Camera view;
        [Tooltip("Lanterns and the cottage lamp: brighter after dark.")] public Light[] lamps = new Light[0];
        [Tooltip("The shafts of sun through the woods: only while the sun is up.")] public Renderer sunbeams;
        public Color dayBackground = new Color32(0xD9, 0xD0, 0xAE, 0xFF), duskBackground = new Color32(0xC9, 0x9A, 0x86, 0xFF), nightBackground = new Color32(0x26, 0x30, 0x4A, 0xFF);
        public Color moonColor = new Color32(0x9D, 0xB2, 0xE6, 0xFF);
        [Tooltip("Where the 15:00 sun shines toward, degrees from north (it turns 13° an hour): the art sets it so the sun stays "
            + "on the camera's side all day (the vale village: 340, the camera standing to the south-east).")] public float bearing = 76f;
        [Tooltip("A warm glow from the side away from the sun on what the sun does not reach, as a share of its light: the "
            + "storybook fill. It is in the ambient light, so every material takes it and it casts no shadow.")] public float fill = .3f;
        float[] lampBase;
        SphericalHarmonicsL2 dayAmbient;
        Color dayFog;
        Volume nightVolume;
        VolumeProfile nightProfile;
        MaterialPropertyBlock beams;
        float beamIntensity = .8f;
        bool captured;
        static readonly int SeasonTint = Shader.PropertyToID("_CozySeason");
        static readonly Vector4[] Seasons =
        {
            new Vector4(.8f, 1.3f, .62f, .25f),   // spring: a fresher green
            new Vector4(1f, 1f, 1f, 0f),          // summer: as painted
            new Vector4(1.5f, 1.12f, .45f, .48f), // autumn: ochre and gold
            new Vector4(1.3f, 1.36f, 1.52f, .72f), // winter: pale, frosted blue-grey
        };

        void OnEnable()
        {
            if (!sun) sun = RenderSettings.sun;
            if (!view) view = Camera.main;
            lampBase = new float[lamps.Length];
            for (int i = 0; i < lamps.Length; i++) lampBase[i] = lamps[i] ? lamps[i].intensity : 0f;
            dayAmbient = RenderSettings.ambientProbe; dayFog = RenderSettings.fogColor;
            if (sunbeams && sunbeams.sharedMaterial && sunbeams.sharedMaterial.HasProperty("_Intensity")) beamIntensity = sunbeams.sharedMaterial.GetFloat("_Intensity");
            nightProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var grade = nightProfile.Add<ColorAdjustments>(true);
            grade.postExposure.Override(-.25f); grade.saturation.Override(-18f); grade.colorFilter.Override(new Color(.8f, .88f, 1.08f));
            nightVolume = new GameObject("Night grade") { hideFlags = HideFlags.DontSave }.AddComponent<Volume>();
            nightVolume.transform.SetParent(transform, false);
            nightVolume.isGlobal = true; nightVolume.priority = 20f; nightVolume.sharedProfile = nightProfile; nightVolume.weight = 0f;
            captured = true;
        }
        void OnDisable()
        {
            if (!captured) return;
            // Put the scene back as it was built, so nothing is left dark in the editor.
            for (int i = 0; i < lamps.Length; i++) if (lamps[i]) lamps[i].intensity = lampBase[i];
            RenderSettings.ambientProbe = dayAmbient; RenderSettings.fogColor = dayFog;
            if (view) view.backgroundColor = dayBackground;
            Shader.SetGlobalVector(SeasonTint, Vector4.zero);
            if (nightVolume) Destroy(nightVolume.gameObject);
            if (nightProfile) Destroy(nightProfile);
            captured = false;
        }
        void LateUpdate()
        {
            VillageClock clock = VillageClock.Active;
            if (clock) Apply(clock.Hour, clock.Season, clock.Night);
        }
        /// <summary>Lights the village for an hour of the day (0–24) and a season.</summary>
        public void Apply(float hour, Season season, float night)
        {
            // The sun's height and bearing: up from 5:36 to 18:24, highest at noon; 15:00 is the golden-hour pose.
            float along = Mathf.Clamp01((hour - 5.6f) / 12.8f);
            float altitude = Mathf.Sin(along * Mathf.PI) * 62f;
            bool up = hour > 5.6f && hour < 18.4f;
            float strength = up ? Mathf.SmoothStep(0f, 1f, altitude / 14f) : 0f;
            if (sun)
            {
                if (up)
                {
                    sun.transform.rotation = Quaternion.Euler(Mathf.Max(altitude, 4f), bearing + (hour - 15f) * 13f, 0f);
                    Color low = new Color32(0xFF, 0x9E, 0x5E, 0xFF), golden = new Color32(0xFF, 0xD9, 0xA4, 0xFF), noon = new Color32(0xFF, 0xEE, 0xD6, 0xFF);
                    float warm = Mathf.InverseLerp(4f, 30f, altitude);
                    sun.color = altitude < 46f ? Color.Lerp(low, golden, warm) : Color.Lerp(golden, noon, Mathf.InverseLerp(46f, 62f, altitude));
                    sun.intensity = Mathf.Lerp(.05f, 2.05f, strength);
                }
                else
                {
                    // The moon, low in the south-west, with soft blue light and faint shadows.
                    float moonUp = Mathf.SmoothStep(0f, 1f, night);
                    sun.transform.rotation = Quaternion.Euler(38f, 210f, 0f);
                    sun.color = moonColor;
                    sun.intensity = Mathf.Lerp(.05f, .6f, moonUp);
                }
            }
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(night - .5f) * 2f);
            Color sky = Color.Lerp(Color.Lerp(dayBackground, nightBackground, night), duskBackground, dusk * .6f);
            if (view) view.backgroundColor = sky;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(dayFog, nightBackground, night), duskBackground, dusk * .5f);
            SphericalHarmonicsL2 ambient = dayAmbient;
            Color tint = Color.Lerp(Color.white, new Color(.46f, .52f, .74f), night) * Color.Lerp(Color.white, new Color(1.08f, .9f, .86f), dusk);
            for (int c = 0; c < 9; c++) { ambient[0, c] *= tint.r; ambient[1, c] *= tint.g; ambient[2, c] *= tint.b; }
            if (fill > 0f && sun && up)
            {
                // Lights what faces away from the sun (towards where its light goes), from a little above.
                Vector3 away = sun.transform.forward; away.y = 0f;
                if (away.sqrMagnitude > 1e-4f)
                    ambient.AddDirectionalLight((away.normalized + Vector3.up * .3f).normalized, new Color(1f, .78f, .55f), fill * strength * (1f - night));
            }
            RenderSettings.ambientProbe = ambient;
            if (nightVolume) nightVolume.weight = night;
            for (int i = 0; i < lamps.Length; i++) if (lamps[i]) lamps[i].intensity = lampBase[i] * (1f + 2.4f * night);
            if (sunbeams)
            {
                beams ??= new MaterialPropertyBlock();
                sunbeams.GetPropertyBlock(beams);
                beams.SetFloat("_Intensity", beamIntensity * strength * (1f - night));
                sunbeams.SetPropertyBlock(beams);
                sunbeams.enabled = strength > .01f;
            }
            Shader.SetGlobalVector(SeasonTint, Seasons[(int)season]);
        }
    }
}
