using HowMuchIsLeft;
using MSCLoader;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UniversalShoppingSystem;
using static MSCLoader.SettingsButton;

namespace Expanded_Clothes
{
    public class Expanded_Clothes : Mod
    {
        private const string GlobalDirtinessRateId = "dirt_global_rate";
        private const float DefaultGlobalDirtinessRate = 100f / 1800f;

        private sealed class DirtinessSliderSetting
        {
            public SettingsSlider Slider;
            public SettingsText ValueText;
            public float MinValue;
            public float DefaultValue;
            public float MaxValue;
            public int DecimalPoints;
            public string Suffix;
            public bool ScalesWithGlobalRate;
            public float LastPosition;
            public bool HasLastPosition;
            public float LastDisplayedValue;
            public bool HasLastDisplayedValue;
        }

        public string Commit => BuildInfo.Commit;

        public override Game SupportedGames => Game.MyWinterCar;
        public override string ID => "Expanded_Clothes";
        public override string Name => "Expanded Clothes";
        public override string Author => "Morri";
        public override string Version => "0.3.9.1"; //public 0.3.9
        public override string Description =>
            "Small tweaks for improved logic clothes (early access)"
            + "\n\n"
            + "GitHub information"
            + $"\nBuild (commit): <color=cyan>{Commit}</color>";

        public SettingsHeader reset;
        public SettingsHeader dirtinessSettings;

        public SettingsCheckBox Shelfs;
        public SettingsCheckBox Racks;
        public SettingsCheckBox ClothesHands;
        public SettingsCheckBox DirtyСlothes;

        public static SettingsCheckBox Logs;
        public static Expanded_Clothes Instance;

        private readonly List<DirtinessSliderSetting> dirtinessSliderSettings = new List<DirtinessSliderSetting>();
        private readonly Dictionary<string, DirtinessSliderSetting> dirtinessSliderSettingsById = new Dictionary<string, DirtinessSliderSetting>();
        private DirtinessSliderSetting bodySweatMinRateSetting;
        private DirtinessSliderSetting bodySweatMaxRateSetting;
        private bool updatingDirtinessSettings;
        // MSCLoader resets its setting model without updating the private UI binding.
        private static readonly FieldInfo SettingsElementField = typeof(ModSetting).GetField("SettingsElement", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo SettingsSliderControlField = SettingsElementField != null
            ? SettingsElementField.FieldType.GetField("slider", BindingFlags.Instance | BindingFlags.Public)
            : null;
        private static readonly PropertyInfo SettingsSliderValueProperty = SettingsSliderControlField != null
            ? SettingsSliderControlField.FieldType.GetProperty("value", BindingFlags.Instance | BindingFlags.Public)
            : null;

        public SettingsCheckBox sHouse;
        public SettingsCheckBox sAparment;
        public SettingsCheckBox sCottage;

        public SettingsCheckBox rPSK;
        public SettingsCheckBox rPUB;
        public SettingsCheckBox rINSP;
        public SettingsCheckBox rWFAC;
        public SettingsCheckBox rKUN;
        public SettingsCheckBox rFLET;
        public SettingsCheckBox rCABIN;

        public SettingsCheckBox wAPART;
        public SettingsCheckBox wHOUSE;

        public SettingsHeader Locations;
        public SettingsHeader Locations2;
        public SettingsHeader wash;
        public SettingsHeader uss_install;

        public SettingsText m_uss_text;
        public SettingsText m_uss_text_2;
        public SettingsButton m_uss_butt;

        public SettingsText m_hmil_text;
        public SettingsText m_hmil_text_2;
        public SettingsButton m_hmil_butt;

        private Texture2D jttexture;
        private Texture2D cvtexture;

        private GameObject psell;

        public static GameObject WasherPrefab;
        public static GameObject Shelf;
        public static GameObject CoatRack;

        private Dirty dirty;
        private StateDirty statedirty;

        private bool NewGame;
        private bool USS;

        public bool Loaded;

        private bool W1;
        private bool W2;

        private bool houseBurnt;

        public override void ModSetup()
        {
            SetupFunction(Setup.OnMenuLoad, Mod_OnMenu);
            SetupFunction(Setup.OnLoad, Mod_OnLoad);
            SetupFunction(Setup.PreLoad, Mod_PreLoad);
            SetupFunction(Setup.PostLoad, Mod_PostLoad);
            SetupFunction(Setup.OnSave, Mod_OnSave);
            SetupFunction(Setup.OnNewGame, Mod_OnNewGame);
            SetupFunction(Setup.ModSettings, Mod_Settings);
            SetupFunction(Setup.Update, Mod_Update);
        }
        private void Mod_Settings()
        {
            Settings.AddHeader("Features");
            Shelfs = Settings.AddCheckBox("Shelfs", "Shelves for coat", true, s_locs_vis);
            Racks = Settings.AddCheckBox("Racks", "Racks for coat", true, r_locs_vis);
            DirtyСlothes = Settings.AddCheckBox("DirtyСlothes", "Clothes can get dirty, washing system (returns dirtiness)", true, wash_visible, false);
            ClothesHands = Settings.AddCheckBox("ClothesHands", "Clothes on hands", true);

            reset = Settings.AddHeader("Reset tool", true, false);
            Settings.AddText("This button remove save, and reset clothes position");
            Settings.AddButton("Reset clothes", ActivateItems, (ButtonIcon)13);

            dirtinessSettings = Settings.AddHeader("Dirtiness and Sweat", true, true);
            Settings.AddText("All sliders use a 0-100 position; 50 is the default.");
            Settings.AddText("Rate sliders set base rates; global speed scales them.");
            dirtinessSliderSettings.Clear();
            dirtinessSliderSettingsById.Clear();
            AddDirtinessSlider(GlobalDirtinessRateId, "Dirtiness speed", 0f, DefaultGlobalDirtinessRate, 2f * DefaultGlobalDirtinessRate, 6, " dirtiness units/s");
            AddDirtinessSlider("dirt_clothes_sweat_threshold", "Clothing sweat threshold", 0f, 20f, 100f, 1, " sweat units", " sweat units");
            AddDirtinessSlider("dirt_clothes_sweat_multiplier", "Sweat-to-clothing multiplier", 1f, 10f, 100f, 2, "x", "x");
            AddDirtinessSlider("dirt_body_sweat_threshold", "Body sweat threshold", 0f, 20f, 100f, 1, " sweat units", " sweat units");
            AddDirtinessSlider("dirt_clothes_from_body_rate", "Body -> clothes dirt/s", 0f, DefaultGlobalDirtinessRate, 200f / 1800f, 6, " dirtiness units/s", "", true);
            AddDirtinessSlider("dirt_body_from_clothes_rate", "Clothes -> body dirt/s", 0f, DefaultGlobalDirtinessRate, 200f / 1800f, 6, " dirtiness units/s", "", true);
            bodySweatMinRateSetting = AddDirtinessSlider("dirt_body_sweat_min_rate", "Body dirt from sweat min/s", 0f, 0.02f, 0.04f, 4, " dirtiness units/s", "", true);
            bodySweatMaxRateSetting = AddDirtinessSlider("dirt_body_sweat_max_rate", "Body dirt from sweat max/s", 0f, 0.08f, 0.16f, 4, " dirtiness units/s", "", true);
            AddDirtinessSlider("dirt_heat_jacket", "Jacket heat", 0f, 0.5f, 1f, 2, "");
            AddDirtinessSlider("dirt_heat_coverall", "Coverall heat", 0f, 1.8f, 3.6f, 3, "");
            AddDirtinessSlider("dirt_heat_no_clothes", "No-clothes heat", 0f, 0.025f, 0.05f, 4, "");
            AddDirtinessSlider("dirt_heat_dirty_multiplier", "Dirty clothing heat multiplier", 0f, 0.4f, 1f, 3, "x", "x");
            RefreshDirtinessSettingValues();

            var settingsToReset = new ModSetting[dirtinessSliderSettings.Count];
            for (int i = 0; i < dirtinessSliderSettings.Count; i++)
                settingsToReset[i] = dirtinessSliderSettings[i].Slider;
            Settings.AddResetButton("Reset to defaults", settingsToReset);

            Locations = Settings.AddHeader("Shelfs", true, false);
            Settings.AddText("When disabling locations, ensure that they do not contain any clothing, otherwise you will have to reset it");
            sHouse = Settings.AddCheckBox("sHouse", "Shelf in parrent house", true);
            sAparment = Settings.AddCheckBox("sAparment", "Shelf in apartment", true);
            sCottage = Settings.AddCheckBox("sCottage", "Shelf in cottage", true);

            Locations2 = Settings.AddHeader("Racks", true, false);
            Settings.AddText("When disabling locations, ensure that they do not contain any clothing, otherwise you will have to reset it");
            rPUB = Settings.AddCheckBox("rPUB", "Clothes rack in pub", true);
            rPSK = Settings.AddCheckBox("rPSK", "Clothes rack in PSK", true);
            rINSP = Settings.AddCheckBox("rINSP", "Clothes rack in Inspection center", true);
            rWFAC = Settings.AddCheckBox("rWFAC", "Clothes rack in waterfacility", true);
            rKUN = Settings.AddCheckBox("rKUN", "Clothes rack in nursing home (Kunnalliskoti)", true);
            rFLET = Settings.AddCheckBox("rFLET", "Clothes rack in repair shop (fleetari)", true);
            rCABIN = Settings.AddCheckBox("rCABIN", "Clothes rack in cabin (ventti)", true);

            wash = Settings.AddHeader("Washers", true, false);
            Settings.AddText("When disabling locations, ensure that they do not contain any clothing, otherwise you will have to reset it");
            wAPART = Settings.AddCheckBox("wAPART", "Washer in apartment", true);
            wHOUSE = Settings.AddCheckBox("wHOUSE", "Washer in parrent house", true);

            Settings.AddHeader("Misc", true);
            Logs = Settings.AddCheckBox("Logs", "Logging mod actions during loading", false);

            uss_install = Settings.AddHeader("Mods needed for systems", false);
            Settings.AddText("<b>Washing system</b>", TextAlignment.Center);
            m_uss_text = Settings.AddText("Download and put it in your MWC Mod folder under <b><color=yellow>References</color></b>", false);
            m_uss_butt = Settings.AddButton("Universal Shopping System ON <color=#FFA500>NEXUSMODS.COM</color>", USS_NEXUS, new Color(2f / 255f, 35f / 255f, 60f / 255f), Color.white, (ButtonIcon)1, false);
            m_uss_text_2 = Settings.AddText("", false);

            m_hmil_text = Settings.AddText("<b>Mod supports (not required for installation)</b>", TextAlignment.Center, false);
            m_hmil_text_2 = Settings.AddText("A mod that displays the contents of some items when you look at them", false);
            m_hmil_butt = Settings.AddButton("How Much Is Left ON <color=#FFA500>NEXUSMODS.COM</color>", HMIL_NEXUS, new Color(2f / 255f, 35f / 255f, 60f / 255f), Color.white, (ButtonIcon)1, false);

            Settings.AddHeader("Credits");
            Settings.AddText("<b>Huge thanks</b>", TextAlignment.Center);
            Settings.AddText("<b><color=green>honeycomb936</color></b>: idea with mod, help with code");
            Settings.AddText("<b><color=teal>DUBOVYK</color></b>: high-quality hand textures");
            Settings.AddText("<b><color=brown>traxr</color></b>: high-quality clothes");
            Settings.AddText("<b><color=orange>cinnerax</color></b>: high-quality 3d-models");
            Settings.AddText("<b><color=cyan>Talia Kuznetsova</color></b>: help with code (GifuPoop script)");
            Settings.AddText("");
            Settings.AddText("<b>Resources used</b>", TextAlignment.Center);
            Settings.AddText("<b><color=yellow>Universal Shopping System</color></b> by <b><color=teal>honeycomb936</color></b>");
            Settings.AddText("<b><color=yellow>HowMuchIsLeft</color></b> by <b><color=teal>casper-3</color></b>");
            Settings.AddText("<b>Script from GitHub, from <color=yellow>HowMuchIsLeft</color></b>: for cloth status <i>(ItemContentDescription.cs)</i>");
            Settings.AddText("");
            Settings.AddText("<b>GitHub repository (Source code + WIKI WITH API FOR MODDERS)</b>", TextAlignment.Center);
            Settings.AddButton("SHOW ON <color=#FFA500>GITHUB.COM</color>", GITHUB_REPO, Color.black, Color.white, (ButtonIcon)2);
        }

        private static float SliderPositionToValue(float position, float minValue, float defaultValue, float maxValue)
        {
            if (float.IsNaN(position) || float.IsInfinity(position))
                throw new ArgumentOutOfRangeException(nameof(position));
            if (float.IsNaN(minValue) || float.IsInfinity(minValue))
                throw new ArgumentOutOfRangeException(nameof(minValue));
            if (float.IsNaN(defaultValue) || float.IsInfinity(defaultValue))
                throw new ArgumentOutOfRangeException(nameof(defaultValue));
            if (float.IsNaN(maxValue) || float.IsInfinity(maxValue))
                throw new ArgumentOutOfRangeException(nameof(maxValue));
            if (minValue > defaultValue || defaultValue > maxValue)
                throw new ArgumentException("Slider values must satisfy minValue <= defaultValue <= maxValue.");

            position = Mathf.Clamp(position, 0f, 100f);
            if (position == 50f)
                return defaultValue;
            if (position < 50f)
                return Mathf.Lerp(minValue, defaultValue, position / 50f);

            return Mathf.Lerp(defaultValue, maxValue, (position - 50f) / 50f);
        }

        private static float SliderValueToPosition(float value, float minValue, float defaultValue, float maxValue)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (minValue > defaultValue || defaultValue > maxValue)
                throw new ArgumentException("Slider values must satisfy minValue <= defaultValue <= maxValue.");
            if (value < minValue || value > maxValue)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (value == defaultValue)
                return 50f;
            if (value < defaultValue)
                return 50f * (value - minValue) / (defaultValue - minValue);

            return 50f + 50f * (value - defaultValue) / (maxValue - defaultValue);
        }

        internal float GetDirtinessSettingValue(string id)
        {
            DirtinessSliderSetting setting;
            if (!dirtinessSliderSettingsById.TryGetValue(id, out setting) || setting.Slider == null)
                throw new InvalidOperationException("Dirtiness setting is not initialized: " + id);

            return SliderPositionToValue(setting.Slider.GetValue(), setting.MinValue, setting.DefaultValue, setting.MaxValue);
        }

        internal float ClothesSweatThreshold => GetDirtinessSettingValue("dirt_clothes_sweat_threshold");
        internal float ClothesSweatMultiplier => GetDirtinessSettingValue("dirt_clothes_sweat_multiplier");
        internal float BodySweatThreshold => GetDirtinessSettingValue("dirt_body_sweat_threshold");
        internal float GlobalDirtinessRateMultiplier => GetDirtinessSettingValue(GlobalDirtinessRateId) / DefaultGlobalDirtinessRate;
        internal float ClothesFromBodyRate => GetDirtinessSettingValue("dirt_clothes_from_body_rate") * GlobalDirtinessRateMultiplier;
        internal float BodyFromClothesRate => GetDirtinessSettingValue("dirt_body_from_clothes_rate") * GlobalDirtinessRateMultiplier;
        internal float BodySweatMinRate => GetDirtinessSettingValue("dirt_body_sweat_min_rate") * GlobalDirtinessRateMultiplier;
        internal float BodySweatMaxRate => GetDirtinessSettingValue("dirt_body_sweat_max_rate") * GlobalDirtinessRateMultiplier;
        internal float JacketHeatContribution => GetDirtinessSettingValue("dirt_heat_jacket");
        internal float CoverallHeatContribution => GetDirtinessSettingValue("dirt_heat_coverall");
        internal float NoClothesHeatContribution => GetDirtinessSettingValue("dirt_heat_no_clothes");
        internal float DirtyHeatMultiplier => GetDirtinessSettingValue("dirt_heat_dirty_multiplier");

        private DirtinessSliderSetting AddDirtinessSlider(string id, string name, float minValue, float defaultValue, float maxValue, int decimalPoints, string suffix, string rangeSuffix = "", bool scalesWithGlobalRate = false)
        {
            var setting = new DirtinessSliderSetting
            {
                MinValue = minValue,
                DefaultValue = defaultValue,
                MaxValue = maxValue,
                DecimalPoints = decimalPoints,
                Suffix = suffix,
                ScalesWithGlobalRate = scalesWithGlobalRate
            };
            dirtinessSliderSettings.Add(setting);
            dirtinessSliderSettingsById.Add(id, setting);

            string range = " [" + FormatDirtinessRangeValue(minValue, decimalPoints)
                + "-" + FormatDirtinessRangeValue(maxValue, decimalPoints)
                + "; default " + FormatDirtinessRangeValue(defaultValue, decimalPoints) + rangeSuffix + "]";
            setting.Slider = Settings.AddSlider(id, name + range,
                0f, 100f, 50f, RefreshDirtinessSettingValues, 0, true);
            setting.ValueText = Settings.AddText("");
            return setting;
        }

        private static string FormatDirtinessValue(float value, int decimalPoints)
        {
            return value.ToString("F" + decimalPoints);
        }

        private static string FormatDirtinessRangeValue(float value, int decimalPoints)
        {
            string format = decimalPoints > 0 ? "0." + new string('#', decimalPoints) : "0";
            return value.ToString(format);
        }

        private void RefreshDirtinessSettingValues()
        {
            if (updatingDirtinessSettings)
                return;

            updatingDirtinessSettings = true;
            try
            {
                SynchronizeSweatRateSliders();
                for (int i = 0; i < dirtinessSliderSettings.Count; i++)
                    UpdateDirtinessSettingValue(dirtinessSliderSettings[i]);
            }
            finally
            {
                updatingDirtinessSettings = false;
            }
        }

        private void SynchronizeSweatRateSliders()
        {
            if (bodySweatMinRateSetting == null || bodySweatMaxRateSetting == null)
                return;

            float minPosition = bodySweatMinRateSetting.Slider.GetValue();
            float maxPosition = bodySweatMaxRateSetting.Slider.GetValue();
            float minRate = SliderPositionToValue(minPosition, bodySweatMinRateSetting.MinValue, bodySweatMinRateSetting.DefaultValue, bodySweatMinRateSetting.MaxValue);
            float maxRate = SliderPositionToValue(maxPosition, bodySweatMaxRateSetting.MinValue, bodySweatMaxRateSetting.DefaultValue, bodySweatMaxRateSetting.MaxValue);

            if (minRate <= maxRate)
                return;

            bool minChanged = !bodySweatMinRateSetting.HasLastPosition || minPosition != bodySweatMinRateSetting.LastPosition;
            bool maxChanged = !bodySweatMaxRateSetting.HasLastPosition || maxPosition != bodySweatMaxRateSetting.LastPosition;
            if (minChanged && !maxChanged)
                SetSweatRateSliderValue(bodySweatMaxRateSetting, minRate, false);
            else
                SetSweatRateSliderValue(bodySweatMinRateSetting, maxRate, true);
        }

        private void SetSweatRateSliderValue(DirtinessSliderSetting setting, float gameValue, bool keepAtOrBelow)
        {
            float position = SliderValueToPosition(gameValue, setting.MinValue, setting.DefaultValue, setting.MaxValue);
            float mappedValue = SliderPositionToValue(position, setting.MinValue, setting.DefaultValue, setting.MaxValue);

            if (keepAtOrBelow && mappedValue > gameValue)
                position = Mathf.Max(0f, position - 0.0001f);
            else if (!keepAtOrBelow && mappedValue < gameValue)
                position = Mathf.Min(100f, position + 0.0001f);

            setting.Slider.SetValue(position);
        }

        private void UpdateDirtinessSettingValue(DirtinessSliderSetting setting)
        {
            if (setting.Slider == null || setting.ValueText == null)
                return;

            float position = setting.Slider.GetValue();
            bool positionChanged = !setting.HasLastPosition || position != setting.LastPosition;
            if (positionChanged)
            {
                setting.LastPosition = position;
                setting.HasLastPosition = true;
            }

            float gameValue = SliderPositionToValue(position, setting.MinValue, setting.DefaultValue, setting.MaxValue);
            if (setting.ScalesWithGlobalRate)
                gameValue *= GlobalDirtinessRateMultiplier;
            if (!setting.HasLastDisplayedValue || gameValue != setting.LastDisplayedValue)
            {
                setting.ValueText.SetValue("Game value: " + FormatDirtinessValue(gameValue, setting.DecimalPoints) + setting.Suffix);
                setting.LastDisplayedValue = gameValue;
                setting.HasLastDisplayedValue = true;
            }

            if (SettingsElementField == null)
                throw new InvalidOperationException("MSCLoader settings UI binding was not found.");
            object sliderElement = SettingsElementField.GetValue(setting.Slider);
            if (sliderElement == null || (UnityEngine.Object)sliderElement == null)
                return;
            if (SettingsSliderControlField == null || SettingsSliderValueProperty == null)
                throw new InvalidOperationException("MSCLoader slider UI control was not found.");

            object sliderControl = SettingsSliderControlField.GetValue(sliderElement);
            if (sliderControl == null || (UnityEngine.Object)sliderControl == null)
                return;

            float sliderPosition = (float)SettingsSliderValueProperty.GetValue(sliderControl, null);
            if (sliderPosition != position)
                SettingsSliderValueProperty.SetValue(sliderControl, position, null);
        }

        private void wash_visible() => wash.SetVisibility(DirtyСlothes.GetValue());
        private void s_locs_vis() => Locations.SetVisibility(Shelfs.GetValue());
        private void r_locs_vis() => Locations2.SetVisibility(Racks.GetValue());
        private void USS_NEXUS() => Application.OpenURL("https://www.nexusmods.com/mywintercar/mods/796");
        private void HMIL_NEXUS() => Application.OpenURL("https://www.nexusmods.com/mywintercar/mods/724");
        private void GITHUB_REPO() => Application.OpenURL("https://github.com/morrics/Expanded_Clothes");

        private void MODS_CHECK()
        {
            if (USS && ModLoader.IsModPresent("HowMuchIsLeft"))
            {
                uss_install.SetVisibility(false);
            }
            else
            {
                if (!USS)
                {
                    m_uss_text.SetVisibility(true);
                    m_uss_text_2.SetVisibility(true);
                    m_uss_butt.SetVisibility(true);
                }
                if (!ModLoader.IsModPresent("HowMuchIsLeft"))
                {
                    m_hmil_text.SetVisibility(true);
                    m_hmil_text_2.SetVisibility(true);
                    m_hmil_butt.SetVisibility(true);
                }
            }
        }

        private void Mod_OnMenu()
        {
            s_locs_vis();
            r_locs_vis();
            if (ModLoader.IsReferencePresent("UniversalShoppingSystem"))
            {
                USS = true;
                DirtyСlothes.SetVisibility(true);
                wash_visible();
            }
            MODS_CHECK();
            Loaded = false;
        }
        private void Mod_PreLoad()
        {
            Instance = this;
            AssetBundle ab = LoadAssets.LoadBundle("Expanded_Clothes.Assets.exclothes.unity3d");

            if (Shelfs.GetValue())
                Shelf = ab.LoadAsset<GameObject>("ExpandedClothes.prefab");

            if (Racks.GetValue())
                CoatRack = ab.LoadAsset<GameObject>("coat_rack.prefab");

            if (DirtyСlothes.GetValue() && USS)
                WasherPrefab = ab.LoadAsset<GameObject>("WASHMACHINE.prefab");

            if (File.Exists(ModLoader.GetModAssetsFolder(this) + "/clothes/jacket.png"))
            {
                jttexture = LoadAssets.LoadTexture(this, "clothes/jacket.png");
                Shelf.transform.Find("CLOTHES").transform.GetChild(0).GetComponent<MeshRenderer>().material.SetTexture("_MainTex", jttexture);
                CoatRack.transform.Find("CLOTHES").transform.GetChild(0).GetComponent<MeshRenderer>().material.SetTexture("_MainTex", jttexture);
            }
            if (File.Exists(ModLoader.GetModAssetsFolder(this) + "/clothes/coverall.png"))
            {
                cvtexture = LoadAssets.LoadTexture(this, "clothes/coverall.png");
                Shelf.transform.Find("CLOTHES").transform.GetChild(1).GetComponent<MeshRenderer>().material.SetTexture("_MainTex", cvtexture);
                CoatRack.transform.Find("CLOTHES").transform.GetChild(1).GetComponent<MeshRenderer>().material.SetTexture("_MainTex", cvtexture);
            }

            ab.Unload(false);
            reset.SetVisibility(true);
        }

        private void Mod_Update()
        {
            RefreshDirtinessSettingValues();

            if (Loaded && DirtyСlothes.GetValue() && USS)
            {
                var raycastHit = UnifiedRaycast.GetRaycastHit();

                if (raycastHit.collider == null || raycastHit.transform.gameObject.layer != 19)
                {
                    statedirty.ClearText();
                    return;
                }

                GameObject item = raycastHit.transform.gameObject;

                if (item == ClothesManager.Instance.jacketItem)
                {
                    statedirty.SetText(dirty.infoJacket);
                    return;
                }
                if (item == ClothesManager.Instance.coverallItem)
                {
                    statedirty.SetText(dirty.infoCoverall);
                    return;
                }
            }
        }
        public void CheckHouseBurnt()
        {
            Transform transform = GameObject.Find("YARD/Building/HOUSEFIRE").transform;
            if (((Component)transform.Find("Kitchen/1")).gameObject.activeSelf || ((Component)transform.Find("Livingroom/1")).gameObject.activeSelf || ((Component)transform.Find("Bedroom1/1")).gameObject.activeSelf || ((Component)transform.Find("Bedroom2/1")).gameObject.activeSelf)
                houseBurnt = true;
            else
                houseBurnt = false;
        }

        public void Load_Location()
        {
            if (Shelfs.GetValue())
            {
                if (sHouse.GetValue())
                {
                    CheckHouseBurnt();
                    if (houseBurnt)
                        ModConsole.Print("<b><color=teal>[Expanded Clothes]</color></b>: House shelf disabled, house is burnt");
                    else
                    {
                        API.Shelf("House", new Vector3(-10.94f, 1.359f, 10.666f), new Vector3(270f, 180f, 0f));
                        GameObject.Find("YARD/Building/LIVINGROOM/hat_shelf").SetActive(false);
                    }
                }

                if (sAparment.GetValue())
                {
                    API.Shelf("HOMENEW", new Vector3(-1285.335f, 2.068f, 1080.581f), new Vector3(270f, 121.7128f, 0f));
                    GameObject.Find("HOMENEW").transform.GetChild(3).GetChild(8).gameObject.SetActive(false);
                }

                if (sCottage.GetValue())
                {
                    API.Shelf("Cottage", new Vector3(-848.7f, -0.8f, 506.9f), new Vector3(270f, 73f, 0f));
                }
            }

            if (Racks.GetValue())
            {
                if (rPUB.GetValue())
                    API.CoatRack("PUB", new Vector3(-1543.4f, 4.23f, 1185.4f), new Vector3(0f, 285f, 0f), true);

                if (rPSK.GetValue())
                    API.CoatRack("PSK", new Vector3(-1735.249f, 3.75f, 934.5574f), new Vector3(0f, 255f, 0f), true);

                if (rINSP.GetValue())
                    API.CoatRack("INSPECTION", new Vector3(-1528.015f, 3.55f, 1257.432f), new Vector3(0f, 150f, 0f), false);

                if (rWFAC.GetValue())
                    API.CoatRack("WFAC", new Vector3(1517.547f, 5.75f, 1342.587f), new Vector3(0f, 75f, 0f), false);

                if (rKUN.GetValue())
                    API.CoatRack("Kunnalliskoti", new Vector3(-1479.352f, 3.95f, 1237.906f), new Vector3(0f, 150f, 0f), true);

                if (rFLET.GetValue())
                    API.CoatRack("Fleetari", new Vector3(1557.859f, 5.2f, 737.1321f), new Vector3(0f, 60f, 0f), true);

                if (rCABIN.GetValue())
                    API.CoatRack("CABIN", new Vector3(-163.3342f, -3.5f, 1019.265f), new Vector3(0f, 120f, 0f), false);
            }

            if (DirtyСlothes.GetValue())
            {
                if (wHOUSE.GetValue() && USS)
                {
                    GameObject.Find("YARD/Building/MIDDLEROOM/washingmachine").SetActive(false);
                    GameObject.Find("YARD/Building/MIDDLEROOM/LOD_middleroom/homo_004").SetActive(false);
                    API.Washer("House", new Vector3(-13.4f, 0f, 3.85f), new Vector3(0f, 0f, 0f));
                    W1 = true;
                }
                if (wAPART.GetValue() && USS)
                {
                    API.Washer("HOMENEW", new Vector3(-1287.4f, 0.7f, 1081.6f), new Vector3(0f, 302f, 0f));
                    W2 = true;
                }
            }
        }

        private void Mod_OnLoad()
        {
            new ClothesManager(this);


            if (jttexture != null)
            {
                ClothesManager.Instance.jacketItem.transform.Find("mesh").GetComponent<MeshRenderer>().material.SetTexture("_MainTex", jttexture);
            }
            if (cvtexture != null)
            {
                ClothesManager.Instance.coverallItem.transform.Find("mesh").GetComponent<MeshRenderer>().material.SetTexture("_MainTex", cvtexture);
            }

            if (ModLoader.IsReferencePresent("UniversalShoppingSystem") && DirtyСlothes.GetValue())
            {
                AssetBundle ab = LoadAssets.LoadBundle("Expanded_Clothes.Assets.exclothes.unity3d");
                psell = GameObject.Instantiate(ab.LoadAsset<GameObject>("powdersell.prefab"));
                // psell.transform.position = new Vector3(-1739.5f, 4.79f, 922.5587f);
                // psell.transform.eulerAngles = new Vector3(0f, 270f, 0f);
                ab.Unload(false);
            }

            GameObject.Find("JOBS").AddComponent<Futufon>();
            if (ClothesHands.GetValue() != false)
                GameObject.Find("PLAYER").AddComponent<NewHands>();
            if (DirtyСlothes.GetValue() && USS)
                GameObject.Find("PLAYER").AddComponent<Dirty>();
            Load_Location();
            
            if (W1 || W2)
                GameObject.Find("YARD").AddComponent<HouseElec>();
        }
        
        private void Mod_OnNewGame()
        {
            NewGame = true;
        }

        public void Save()
        {
            var shop = psell.GetComponent<ItemShop>();
            if (shop == null) return;
            if (shop.BoughtItems == null || shop.BoughtItems.Count == 0) return;
            if (!USS || !DirtyСlothes.GetValue()) return;

            var grams = new List<int>(shop.BoughtItems.Count);

            for (int i = 0; i < shop.BoughtItems.Count; i++)
            {
                var go = shop.BoughtItems[i];
                if (go == null)
                {
                    grams.Add(0);
                    continue;
                }

                var p = go.GetComponent<Powder>();
                grams.Add(p != null ? p.gram : 0);
            }

            SaveLoad.WriteValue(Instance, "pow_grams", grams);
        }


        public void Load()
        {
            var shop = psell.GetComponent<ItemShop>();
            if (shop == null || shop.BoughtItems == null) return;

            var grams = SaveLoad.ReadValueAsList<int>(Instance, "pow_grams");
            if (grams == null || grams.Count == 0) return;

            int count = Mathf.Min(shop.BoughtItems.Count, grams.Count);

            for (int i = 0; i < count; i++)
            {
                var go = shop.BoughtItems[i];
                if (go == null) continue;

                int g = grams[i];

                var p = go.GetComponent<Powder>();
                if (p != null) p.gram = g;

                go.SetActive(g > 0);
            }
        }

        private void Mod_PostLoad()
        {
            if (ModLoader.IsReferencePresent("UniversalShoppingSystem") && DirtyСlothes.GetValue())
            {
                USSAPI();
            }
            
            var USS_NEED = SaveLoad.ValueExists(Instance, "USS_NEED") && SaveLoad.ReadValue<bool>(Instance, "USS_NEED");

            if (USS_NEED == false && !USS)
            {
                string format;
                string title;
                title = "EXPANDED CLOTHES: DIRTINESS SYSTEM";
                format = "With the recent update, a new system has been added to the game\n\nFor it to work, you need <b><color=yellow>Universal Shopping System</color></b>\nIf you do not need this system, you can ignore the notification.\nit will appear only once";
                ModUI.ShowCustomMessage(format, title, new MsgBoxBtn[2]
                {
                ModUI.CreateMessageBoxBtn("OK"),
                ModUI.CreateMessageBoxBtn("GO TO NEXUSMODS", USS_NEXUS)
                }, new MsgBoxBtn[0]);
                SaveLoad.WriteValue(Instance, "USS_NEED", true);
            }

            if (ModLoader.IsModPresent("HowMuchIsLeft") && DirtyСlothes.GetValue())
            {
                HMILAPI();
            }
            Loaded = true;
        }
        private void USSAPI()
        {
            psell.GetComponent<ItemShop>().LoadShop(Instance);
            if (NewGame != true)
                Load();
            dirty = GameObject.Find("PLAYER").GetComponent<Dirty>();
            statedirty = GameObject.Find("GUI").AddComponent<StateDirty>();
        }
        private void HMILAPI()
        {
            HowMuchIsLeftAPI.RegisterItem("washing powder(Clone)", (item) =>
            {
                int gram = item.GetComponent<Powder>().gram;
                int max = 400;
                HowMuchIsLeftAPI.GenerateText(gram, max, "gram", false);
            });
        }

        public void SaveAllWashers()
        {
            var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();

            for (int i = 0; i < allObjects.Length; i++)
            {
                var go = allObjects[i];
                if (!go.name.StartsWith("ExpandedClothes_Washer_")) continue;
                var washer = go.GetComponent<WashingMachine>();

                try
                {
                    washer.Save();
                }
                catch (System.Exception)
                {
                    return;
                }
            }
        }

        public void Mod_OnSave()
        {
            ClothesManager.Instance.Save();
            reset.SetVisibility(false);

            if (ModLoader.IsReferencePresent("UniversalShoppingSystem") && DirtyСlothes.GetValue())
            {
                USS_SAVE();
            }
        }

        private void USS_SAVE()
        {
            psell.GetComponent<ItemShop>().SaveShop(Instance);
            Save();
            SaveAllWashers();
            var dirty = GameObject.Find("PLAYER").GetComponent<Dirty>();
            SaveLoad.WriteValue(Instance, $"EC_jacket_dirty", dirty.JacketDirty);
            SaveLoad.WriteValue(Instance, $"EC_coverall_dirty", dirty.CoverallDirty);
        }

        private void ActivateItems()
        {
            ClothesManager.Instance.SetItemLocation("None", ClothesKind.Jacket);
            ClothesManager.Instance.SetItemLocation("None", ClothesKind.Coverall);

            ClothesManager.Instance.FindItems();

            GameObject jacket = ClothesManager.Instance.jacketItem;
            GameObject coverall = ClothesManager.Instance.coverallItem;

            Vector3 spawnPos = new Vector3(-1284.823f, 0.3f, 1080.405f);

            if (jacket != null)
            {
                jacket.transform.position = spawnPos + Vector3.right;
                jacket.SetActive(true);
                ClothesManager.Instance.EnablePhysicalItem(jacket);
            }

            if (coverall != null)
            {
                coverall.transform.position = spawnPos + Vector3.left;
                coverall.SetActive(true);
                ClothesManager.Instance.EnablePhysicalItem(coverall);
            }

            ModConsole.Print("<b><color=teal>[Expanded Clothes]</color></b>: Save cleared and items reset");
        }
    }

    /// <summary>
    /// Expanded Clothes API
    /// </summary>
    public static class API
    {
        public static void Register(string shelfID, GameObject rootObj, GameObject visualJacket, GameObject visualCoverall)
        {
            if (Expanded_Clothes.Instance.Shelfs.GetValue())
            {
                var shelf = rootObj.AddComponent<ClothesShelf>();
                shelf.Init(shelfID, visualJacket, visualCoverall);

                if (Expanded_Clothes.Logs.GetValue())
                    ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: {shelfID} registered");
            }
            else
            {
                if (Expanded_Clothes.Logs.GetValue())
                    ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: {shelfID} not registred, shelves disabled");
            }
        }
        /// <summary> 
        /// Create default shelf || ModID, pos(Vector3), ros(Vector3)
        /// </summary>
        public static void Shelf(string shelfID, Vector3 position, Vector3 rotation)
        {
            if (Expanded_Clothes.Instance.Shelfs.GetValue())
            {
                GameObject shelf = GameObject.Instantiate(Expanded_Clothes.Shelf);

                shelf.name = $"ExpandedClothes_{shelfID}";
                shelf.transform.position = position;
                shelf.transform.eulerAngles = rotation;

                Transform clothes = shelf.transform.GetChild(1);
                GameObject visualJacket = clothes.Find("jacket")?.gameObject;
                GameObject visualCoverall = clothes.Find("coverall")?.gameObject;

                var script = shelf.AddComponent<ClothesShelf>();
                script.Init(shelfID, visualJacket, visualCoverall);

                if (Expanded_Clothes.Logs.GetValue())
                    ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: {shelfID} created");
            }
            else
            {
                if (Expanded_Clothes.Logs.GetValue())
                    ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: {shelfID} not registred, shelves disabled");
            }

        }
        /// <summary> 
        /// Create coat rack || ModID, pos(Vector3), ros(Vector3), enable random hats
        /// </summary>
        public static void CoatRack(string shelfID, Vector3 position, Vector3 rotation, bool hats = false)
        {
            if (Expanded_Clothes.Instance.Racks.GetValue())
            {
                GameObject shelf = GameObject.Instantiate(Expanded_Clothes.CoatRack);

                shelfID = "rack_" + shelfID;

                shelf.name = $"ExpandedClothes_{shelfID}";
                shelf.transform.position = position;
                shelf.transform.eulerAngles = rotation;

                Transform clothes = shelf.transform.GetChild(1);
                GameObject visualJacket = clothes.Find("jacket")?.gameObject;
                GameObject visualCoverall = clothes.Find("coverall")?.gameObject;

                if (hats)
                {
                    Transform vhats = shelf.transform.GetChild(0);

                    for (int i = 0; i < 5; i++)
                        vhats.GetChild(i).gameObject.SetActive(false);

                    for (int i = 0; i < 3; i++)
                        vhats.GetChild(i).gameObject.SetActive(UnityEngine.Random.value < 0.5f);

                    if (UnityEngine.Random.value < 0.5f)
                        vhats.GetChild(3).gameObject.SetActive(true);
                    else
                        vhats.GetChild(4).gameObject.SetActive(true);
                }
                else
                {
                    shelf.transform.GetChild(0).gameObject.SetActive(false);
                }

                var script = shelf.AddComponent<ClothesShelf>();
                script.Init(shelfID, visualJacket, visualCoverall);

                var script2 = shelf.AddComponent<HatRack>();
                script2.Init(shelf);

                if (Expanded_Clothes.Logs.GetValue())
                    ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: {shelfID} created");
            }
            else
            {
                if (Expanded_Clothes.Logs.GetValue())
                    ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: {shelfID} not registred, racks disabled");
            }

        }
        /// <summary> 
        /// Create washer || ModID, pos(Vector3), ros(Vector3)
        /// </summary>
        public static void Washer(string washerID, Vector3 position, Vector3 rotation)
        {
            GameObject washer = GameObject.Instantiate(Expanded_Clothes.WasherPrefab);

            if (ModLoader.IsReferencePresent("UniversalShoppingSystem"))
            {
                if (Expanded_Clothes.Instance.DirtyСlothes.GetValue())
                {
                    washer.name = $"ExpandedClothes_Washer_{washerID}";
                    washer.transform.position = position;
                    washer.transform.eulerAngles = rotation;

                    if (Expanded_Clothes.Logs != null && Expanded_Clothes.Logs.GetValue())
                        ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: washer_{washerID} created");
                }
                else
                {
                    if (Expanded_Clothes.Logs.GetValue())
                        ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: {washerID} not registred, dirtness disabled");
                }

            }
            else
            {
                if (Expanded_Clothes.Logs.GetValue())
                    ModConsole.Print($"<b><color=teal>[Expanded Clothes API]</color></b>: ({washerID}) Washer not working, USS not installed - check settings");
            }
        }
    }
}