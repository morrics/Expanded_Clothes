using HutongGames.PlayMaker;
using MSCLoader;
using System.Collections;
using UnityEngine;

namespace Expanded_Clothes
{
    internal class Dirty : MonoBehaviour
    {
        private const float MaxDirtness = 100f;

        public float JacketDirty;
        public float CoverallDirty;

        public FsmFloat playerDirtness;
        public FsmInt clothingType;

        private FsmFloat playerSweat;
        private float previousPlayerDirtiness;
        private bool hasPreviousPlayerDirtiness;

        private PlayMakerFSM bodyTempFsm;
        private FsmFloat bodyheatAdd;

        private GameObject PLAYER;

        public string infoJacket;
        public string infoCoverall;

        private void Start()
        {
            var hud = GameObject.Find("GUI/HUD").transform.GetChild(8);
            hud.gameObject.SetActive(true);
            hud.localPosition = new Vector3(-11.5f, 6f, 0f);

            var jail = GameObject.Find("GUI/HUD").transform.GetChild(12);
            jail.localPosition = new Vector3(-11.5f, 5.6f, 0f);

            PLAYER = GameObject.Find("PLAYER");

            playerDirtness = FsmVariables.GlobalVariables.GetFsmFloat("PlayerDirtiness");
            previousPlayerDirtiness = Mathf.Clamp(playerDirtness.Value, 0f, MaxDirtness);
            hasPreviousPlayerDirtiness = true;
            playerSweat = FsmVariables.GlobalVariables.GetFsmFloat("PlayerSweat");

            var clothingFsm = GameObject.Find("PLAYER/Pivot/AnimPivot/Camera/FPSCamera/FPSCamera/Clothing").GetComponent<PlayMakerFSM>();
            clothingType = clothingFsm != null ? clothingFsm.FsmVariables.GetFsmInt("Type") : null;

            bodyTempFsm = GameObject.Find("PLAYER/BodyTemp").GetComponent<PlayMakerFSM>();
            bodyheatAdd = bodyTempFsm.FsmVariables.GetFsmFloat("BodyheatAdd");

            if (SaveLoad.ValueExists(Expanded_Clothes.Instance, "EC_jacket_dirty"))
            {
                JacketDirty = SaveLoad.ReadValue<float>(Expanded_Clothes.Instance, $"EC_jacket_dirty");
                CoverallDirty = SaveLoad.ReadValue<float>(Expanded_Clothes.Instance, $"EC_coverall_dirty");
            }    

            StartCoroutine(DirtyPlayerTick());

            var Gifu = GameObject.Find("GIFU(750/450psi)");
            var GifuPoopTrigger = new GameObject("GifuPoopTrigger");
            BoxCollider col = GifuPoopTrigger.AddComponent<BoxCollider>();
            col.isTrigger = true;
            GifuPoopTrigger.transform.SetParent(Gifu.transform.Find("LOD"));
            GifuPoopTrigger.transform.localPosition = new Vector3(-0.09006908f, 0.6110867f, -5.554031f);
            GifuPoopTrigger.transform.localEulerAngles = new Vector3(0f, 90f, 0f);
            GifuPoopTrigger.transform.localScale = new Vector3(2f, 1.5f, 1.6f);
            GifuPoopTrigger.AddComponent<GifuPoop>();
        }

        private void Update()
        {
            JacketDirty = Mathf.Clamp(JacketDirty, 0f, MaxDirtness);
            CoverallDirty = Mathf.Clamp(CoverallDirty, 0f, MaxDirtness);
            playerDirtness.Value = Mathf.Clamp(playerDirtness.Value, 0f, MaxDirtness);

            if (JacketDirty <= 50)
                infoJacket = "clean";
            if (JacketDirty >= 50 && JacketDirty <= 70)
                infoJacket = "slightly stained";
            if (JacketDirty >= 70)
                infoJacket = "extremely dirty";

            if (CoverallDirty <= 50)
                infoCoverall = "clean";
            if (CoverallDirty >= 50 && CoverallDirty <= 70)
                infoCoverall = "slightly stained";
            if (CoverallDirty >= 70)
                infoCoverall = "extremely dirty";

            int type = clothingType.Value;
            float sweat = playerSweat != null ? Mathf.Clamp(playerSweat.Value, 0f, 100f) : 0f;
            Expanded_Clothes settings = Expanded_Clothes.Instance;

            if (type == 1)
                ApplyDirtyExchange(ref JacketDirty, sweat, settings);
            else if (type == 2)
                ApplyDirtyExchange(ref CoverallDirty, sweat, settings);

            ApplySweatToPlayerDirtiness(sweat, settings);
            ApplyHeat(type, settings);
        }

        // Run after game Update methods so vanilla dirtiness gains can be scaled.
        private void LateUpdate()
        {
            Expanded_Clothes settings = Expanded_Clothes.Instance;
            if (playerDirtness == null || settings == null || !hasPreviousPlayerDirtiness)
                return;

            float currentPlayerDirtiness = playerDirtness.Value;
            if (currentPlayerDirtiness > previousPlayerDirtiness)
            {
                float increase = currentPlayerDirtiness - previousPlayerDirtiness;
                currentPlayerDirtiness = Mathf.Clamp(
                    previousPlayerDirtiness + increase * settings.GlobalDirtinessRateMultiplier,
                    0f,
                    MaxDirtness);
                playerDirtness.Value = currentPlayerDirtiness;
            }

            previousPlayerDirtiness = currentPlayerDirtiness;
        }

        private void ApplyDirtyExchange(ref float clothesDirty, float sweat, Expanded_Clothes settings)
        {
            float delta = Time.deltaTime;

            float p = Mathf.Clamp(playerDirtness.Value, 0f, MaxDirtness);
            float c = Mathf.Clamp(clothesDirty, 0f, MaxDirtness);

            float clothesFromPlayerRate = settings.ClothesFromBodyRate;
            if (sweat > settings.ClothesSweatThreshold)
                clothesFromPlayerRate *= settings.ClothesSweatMultiplier;

            if (p > c)
            {
                c = Mathf.MoveTowards(c, p, clothesFromPlayerRate * delta);
            }

            if (c > p)
            {
                p = Mathf.MoveTowards(p, c, settings.BodyFromClothesRate * delta);
            }

            playerDirtness.Value = p;
            clothesDirty = c;
        }
        private void ApplyHeat(int type, Expanded_Clothes settings)
        {
            float baseHeat = type == 1 ? settings.JacketHeatContribution
                : type == 2 ? settings.CoverallHeatContribution
                : settings.NoClothesHeatContribution;
            float dirt = type == 1 ? JacketDirty : type == 2 ? CoverallDirty : 0f;

            dirt = Mathf.Clamp(dirt, 0f, 100f);

            float heatMult = Mathf.Lerp(1f, settings.DirtyHeatMultiplier, dirt / 100f);
            bodyheatAdd.Value = baseHeat * heatMult;

            /*if (type == 1 || type == 2)
            {
                if (dirt >= 70f)
                {
                    float t = Mathf.InverseLerp(70f, 100f, dirt);
                    float sweat = Mathf.Lerp(0f, 30f, t);

                    playerSweat.Value = sweat; 
                }
            }*/ //TODO: reworking sweat system
        }

        private void ApplySweatToPlayerDirtiness(float sweat, Expanded_Clothes settings)
        {
            float sweatThreshold = settings.BodySweatThreshold;
            if (sweat > sweatThreshold)
            {
                float addPerSec = Mathf.Lerp(
                    settings.BodySweatMinRate,
                    settings.BodySweatMaxRate,
                    Mathf.InverseLerp(sweatThreshold, 100f, sweat));
                playerDirtness.Value = Mathf.Clamp(playerDirtness.Value + addPerSec * Time.deltaTime, 0f, MaxDirtness);
            }
        }

        private IEnumerator DirtyPlayerTick()
        {
            var wait = new WaitForSeconds(180f);

            while (true)
            {
                yield return wait;
                if (playerDirtness.Value >= 70f)
                {
                    string variant = (Random.value < 0.5f) ? "shit02" : "shit03";
                    MasterAudio.PlaySound3DAndForget("Shit", PLAYER.transform, false, 1f, null, 0f, variant);
                }
            }
        }
    }
}
