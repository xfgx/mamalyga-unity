using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public sealed class JsonUtilitySerializer : ISaveSerializer
    {
        public string ToJson(SaveData d) => JsonUtility.ToJson(d);
        public SaveData FromJson(string json) => JsonUtility.FromJson<SaveData>(json);
    }

    public enum Screen2 { Menu, Skins, Shop, Settings, Profile, Run, Pause, Results }

    /// <summary>Точка входа. Создаётся автоматически в любой (даже пустой) сцене, поэтому проекту не нужны ассеты сцены.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot I;
        public SaveService saves; public IStorefront store; public CameraRig camRig; public RunDirector run; public MenuStage menu; public UiRoot ui;
        public Screen2 screen = Screen2.Menu;
        public RoundResult lastResult; public string lastExplain; public Flight.Outcome lastOutcome;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            foreach (var c in Object.FindObjectsOfType<Camera>()) Destroy(c.gameObject); // камера шаблонной сцены не нужна
            foreach (var l in Object.FindObjectsOfType<Light>()) Destroy(l.gameObject);
            new GameObject("GameRoot").AddComponent<GameRoot>();
        }

        void Awake()
        {
            I = this; DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;
            saves = new SaveService(System.IO.Path.Combine(Application.persistentDataPath, "mamalyga_save.json"), new JsonUtilitySerializer());
            store = new TestStorefront(() => saves.Data.purchasedLots); // до подключения каталога платежей — тестовая витрина без списаний
            camRig = CameraRig.Create(); camRig.transform.SetParent(transform, false);
            SetupLight();
            Sfx.Ensure(transform); ApplySettings();
            gameObject.AddComponent<GestureInput>();
            ui = gameObject.AddComponent<UiRoot>(); ui.game = this;
            menu = new GameObject("MenuStage").AddComponent<MenuStage>(); menu.transform.SetParent(transform, false); menu.Init(this);
            ShowMenu();
            if (AutoTest.Requested) gameObject.AddComponent<AutoTest>();
        }

        /// <summary>Общий мягкий направленный свет с тенями; заполнение и туман задаёт шейдер/мир.</summary>
        void SetupLight()
        {
            var go = new GameObject("Sun"); go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.color = new Color(1f, 0.98f, 0.95f); l.intensity = 1.05f;
            l.shadows = LightShadows.Soft; l.shadowStrength = 0.55f; l.shadowBias = 0.04f; l.shadowNormalBias = 0.35f;
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowDistance = 42f; QualitySettings.shadowCascades = 1;
            QualitySettings.shadowResolution = ShadowResolution.Medium; QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.antiAliasing = 2;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.82f, 0.9f, 1f); RenderSettings.ambientEquatorColor = new Color(0.75f, 0.82f, 0.9f); RenderSettings.ambientGroundColor = new Color(0.6f, 0.66f, 0.76f);
        }

        public void ApplySettings()
        {
            Sfx.Volume = saves.Data.volume; Sfx.Quiet = saves.Data.quietMode; Speech.QuietChatter = saves.Data.quietMode;
            if (camRig) camRig.quiet = saves.Data.quietMode;
            if (run && run.hero) run.hero.autorun = saves.Data.autorun;
        }

        public void ShowMenu()
        {
            if (run) { run.Teardown(); run = null; }
            screen = Screen2.Menu; menu.Show(saves.Data.equippedSkin);
            GestureInput.I.Enabled = false;
        }

        public void StartRun(RunDirector.Options opt = null)
        {
            if (run) { run.Teardown(); run = null; }
            menu.Hide();
            run = new GameObject("Run").AddComponent<RunDirector>(); run.transform.SetParent(transform, false);
            run.Begin(this, saves, store, opt);
            screen = Screen2.Run; GestureInput.I.Enabled = true; Time.timeScale = 1f;
        }

        public void Pause(bool on)
        {
            if (run == null) return;
            screen = on ? Screen2.Pause : Screen2.Run; Time.timeScale = on ? 0f : 1f; GestureInput.I.Enabled = !on;
        }

        public void ShowResults(RoundResult r, string explain, Flight.Outcome o)
        {
            lastResult = r; lastExplain = explain; lastOutcome = o; screen = Screen2.Results; GestureInput.I.Enabled = false;
        }

        void OnApplicationPause(bool paused) { if (paused) saves.Save(); }
        void OnApplicationQuit() { saves.Save(); }
    }
}
