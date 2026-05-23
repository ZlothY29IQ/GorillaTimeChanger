using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace GorillaTimeChanger
{
    [BepInPlugin(Constants.Guid, Constants.Name, Constants.Version)]
    public class Plugin : BaseUnityPlugin
    {
        private const int DayTime = 3, EveningTime = 7, NightTime = 0, MorningTime = 1;

        private GameObject canvasObj;

        private GameObject dayObj, eveningObj, nightObj, morningObj, rainObj;

        private bool isOpen;

        private bool isRaining;

        private bool wasLeftPrimaryPressed, wasRightPrimaryPressed;

        private Vector3 originalScale;

        private bool IsRaining
        {
            get => isRaining;

            set
            {
                if (isRaining == value)
                    return;

                isRaining = value;

                if (BetterDayNightManager.instance.weatherCycle != null)
                    for (int i = 0; i < BetterDayNightManager.instance.weatherCycle.Length; i++)
                        BetterDayNightManager.instance.weatherCycle[i] = value
                                                                                 ? BetterDayNightManager.WeatherType
                                                                                        .Raining
                                                                                 : BetterDayNightManager.WeatherType
                                                                                        .None;

                rainObj.transform.GetChild(1).gameObject.SetActive(value);
            }
        }

        private bool IsOpen
        {
            get => isOpen;

            set
            {
                if (isOpen == value)
                    return;

                isOpen = value;

                if (value)
                {
                    canvasObj.transform.position = GorillaTagger.Instance.mainCamera.transform.position +
                                                   GorillaTagger.Instance.mainCamera.transform.forward * 0.5f;

                    canvasObj.transform.rotation =
                            Quaternion.LookRotation(GorillaTagger.Instance.mainCamera.transform.forward);

                    StartCoroutine(GrowCoroutine(canvasObj));
                }
                else
                {
                    StartCoroutine(ShrinkCoroutine(canvasObj));
                }
            }
        }

        private void Start() => GorillaTagger.OnPlayerSpawned(OnGameInitialized);

        private void Update()
        {
            switch (ControllerInputPoller.instance.leftControllerPrimaryButton)
            {
                case true when ControllerInputPoller.instance.rightControllerPrimaryButton && !wasLeftPrimaryPressed &&
                               !wasRightPrimaryPressed:
                    wasLeftPrimaryPressed  = true;
                    wasRightPrimaryPressed = true;
                    IsOpen                 = !IsOpen;

                    break;

                case false when !ControllerInputPoller.instance.rightControllerPrimaryButton:
                    wasLeftPrimaryPressed  = false;
                    wasRightPrimaryPressed = false;

                    break;
            }
        }

        private void OnGameInitialized()
        {
            Stream bundleStream = Assembly.GetExecutingAssembly()
                                          .GetManifestResourceStream("GorillaTimeChanger.Resources.gtc");

            AssetBundle assetBundle = AssetBundle.LoadFromStream(bundleStream);

            canvasObj = Instantiate(assetBundle.LoadAsset<GameObject>("GTCWorldCanvas"));
            originalScale = canvasObj.transform.localScale;

            dayObj     = canvasObj.transform.GetChild(4).gameObject;
            eveningObj = canvasObj.transform.GetChild(3).gameObject;
            nightObj   = canvasObj.transform.GetChild(1).gameObject;
            morningObj = canvasObj.transform.GetChild(2).gameObject;
            rainObj    = canvasObj.transform.GetChild(5).gameObject;

            dayObj.AddComponent<PressableButton>().OnPress = () => BetterDayNightManager.instance.SetTimeOfDay(DayTime);
            eveningObj.AddComponent<PressableButton>().OnPress =
                    () => BetterDayNightManager.instance.SetTimeOfDay(EveningTime);

            nightObj.AddComponent<PressableButton>().OnPress =
                    () => BetterDayNightManager.instance.SetTimeOfDay(NightTime);

            morningObj.AddComponent<PressableButton>().OnPress =
                    () => BetterDayNightManager.instance.SetTimeOfDay(MorningTime);

            rainObj.AddComponent<PressableButton>().OnPress =
                    () => IsRaining = !IsRaining;
        }

        private IEnumerator ShrinkCoroutine(GameObject obj)
        {
            const float Duration = 0.1f;
            float       elapsed  = 0f;

            Vector3 initialScale = obj.transform.localScale;
            Vector3 targetScale  = Vector3.zero;

            while (elapsed < Duration)
            {
                obj.transform.localScale =  Vector3.Lerp(initialScale, targetScale, elapsed / Duration);
                elapsed                  += Time.fixedDeltaTime;

                yield return new WaitForFixedUpdate();
            }

            obj.transform.localScale = targetScale;
            obj.SetActive(false);
        }

        private IEnumerator GrowCoroutine(GameObject obj)
        {
            obj.SetActive(true);

            float duration = 0.1f;
            float elapsed  = 0f;

            Vector3 initialScale = obj.transform.localScale;
            Vector3 targetScale  = originalScale;

            while (elapsed < duration)
            {
                obj.transform.localScale =  Vector3.Lerp(initialScale, targetScale, elapsed / duration);
                elapsed                  += Time.fixedDeltaTime;

                yield return new WaitForFixedUpdate();
            }

            obj.transform.localScale = targetScale;
        }
    }

    public class PressableButton : MonoBehaviour
    {
        private const float  DebounceTime = 0.2f;
        public        Action OnPress;
        private       float  touchTime;

        private void Awake() => gameObject.SetLayer(UnityLayer.GorillaInteractable);

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time - touchTime < DebounceTime)
                return;

            GorillaTriggerColliderHandIndicator
                    hand = other.GetComponentInParent<GorillaTriggerColliderHandIndicator>();

            if (hand == null)
                return;

            touchTime = Time.time;

            OnPress.Invoke();

            GorillaTagger.Instance.StartVibration(hand.isLeftHand, 0.2f, 0.2f);
        }
    }
}