using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Shared = CruzaYAprende.EditorTools.Tarea4Setup;
using Ui = CruzaYAprende.EditorTools.Tarea16Setup;

namespace CruzaYAprende.EditorTools
{
    // Sonido y música: sonidos sintetizados, datos, Game y portada. Se puede ejecutar de nuevo.
    // Va después de los menús 12 a 15; repetirlo si se regenera Game o MainMenu.
    public static class Tarea20Setup
    {
        private const string MenuScene = "Assets/Scenes/MainMenu.unity";
        private const string DataFolder = "Assets/Data/Audio";
        private const string LibraryPath = DataFolder + "/SoundLibrary_Default.asset";
        private const string SynthFolder = "Assets/Audio/SFX";
        private const string MusicFolder = "Assets/Audio/Music";
        private const string InterfaceFolder = "Assets/Audio/kenney_interface-sounds/Audio";
        private const string ImpactFolder = "Assets/Audio/kenney_impact-sounds/Audio";
        // Boogie Party no se usa: al no referenciarla, no entra en el build.
        private static readonly string[] Playlist = { "Morning", "Evening" };

        private static readonly string[,] Texts =
        {
            { "audio.music", "Música" },
            { "audio.sfx", "Efectos" },
            { "audio.mute.off", "Sonido: activado" },
            { "audio.mute.on", "Sonido: silenciado" }
        };

        private const float PauseCardHeight = 646f;
        private const int SliderSteps = 10;

        [MenuItem("Tools/CruzaYAprende/16. Armar tarea 20")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Sal de Play Mode antes de armar la tarea 20.");
                return;
            }
            if (!File.Exists(Shared.GameScene) || !File.Exists(MenuScene))
            {
                Debug.LogError("Ejecuta primero 'Armar tarea 4'.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            AddTexts();
            Synthesize();
            ImportMusic();
            BuildLibrary();

            // Cada escena se abre antes de cargar assets: abrirla puede descargar los que no estén en uso.
            Scene game = EditorSceneManager.OpenScene(Shared.GameScene, OpenSceneMode.Single);
            BuildGame(game);
            Save(game);

            Scene menu = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            BuildCommon(menu);
            Save(menu);

            AssetDatabase.SaveAssets();
            Debug.Log("Tarea 20 armada: música, sonidos y controles de volumen en Game y MainMenu.");
        }

        private static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("No se pudo guardar " + scene.path);
        }

        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("No se encontró " + path);
            return asset;
        }

        private static void AddTexts()
        {
            StringTable table = Tarea12Setup.GetTable(out var collection);
            // Una redacción editada a mano se respeta.
            for (int i = 0; i < Texts.GetLength(0); i++)
                if (table.GetEntry(Texts[i, 0]) == null) table.AddEntry(Texts[i, 0], Texts[i, 1]);
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        // ---------- Sonidos sintetizados (lo que no traen los paquetes Kenney) ----------

        private const int Rate = 44100;

        private static void Synthesize()
        {
            Directory.CreateDirectory(SynthFolder);

            WriteWav("walk_beep", 0.22f, t => Sine(880f, t) * Envelope(t, 0.22f, 0.01f, 0.05f) * 0.6f);
            WriteWav("blink_beep", 0.07f, t => Sine(1175f, t) * Envelope(t, 0.07f, 0.005f, 0.02f) * 0.6f);

            // Campana: «din» agudo y «don» grave, con armónicos que se apagan.
            WriteWav("crossing_bell", 0.52f, t => t < 0.26f ? Bell(988f, t) : Bell(740f, t - 0.26f));

            WriteWav("train_whistle", 1.1f, t =>
            {
                float vibrato = 1f + 0.004f * Sine(6f, t);
                float tone = Sine(466f * vibrato, t) + Sine(587f * vibrato, t) + 0.35f * Sine(932f * vibrato, t);
                return tone * 0.3f * Envelope(t, 1.1f, 0.08f, 0.3f);
            });

            WriteWav("car_horn", 0.45f, t =>
                (Soft(Sine(415f, t)) + Soft(Sine(523f, t))) * 0.3f * Envelope(t, 0.45f, 0.015f, 0.06f));

            WriteWav("train_rumble", 1.2f, Rumble(1.2f));

            AssetDatabase.Refresh();
        }

        private static float Sine(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);

        // Recorta la onda para que suene más áspera, como una bocina.
        private static float Soft(float value) => Mathf.Clamp(value * 2.5f, -1f, 1f);

        private static float Envelope(float t, float length, float attack, float release) =>
            Mathf.Clamp01(t / attack) * Mathf.Clamp01((length - t) / release);

        private static float Bell(float frequency, float t)
        {
            float tone = Sine(frequency, t) + 0.5f * Sine(frequency * 2.76f, t) * Mathf.Exp(-t * 18f);
            return tone * 0.45f * Mathf.Exp(-t * 9f) * Envelope(t, 0.26f, 0.003f, 0.02f);
        }

        // Ruido grave con golpes de las ruedas. Se repite sin corte: el final se funde con el inicio.
        private static Func<float, float> Rumble(float length)
        {
            var random = new System.Random(20);
            int count = Mathf.RoundToInt(length * Rate);
            int blend = Rate / 10;
            var noise = new float[count + blend];
            float low = 0f;
            for (int i = 0; i < noise.Length; i++)
            {
                low += ((float)random.NextDouble() * 2f - 1f - low) * 0.04f;
                noise[i] = low;
            }
            for (int i = 0; i < blend; i++)
                noise[i] = Mathf.Lerp(noise[count + i], noise[i], i / (float)blend);

            float[] clacks = { 0f, 0.13f, 0.6f, 0.73f };
            return t =>
            {
                float value = noise[Mathf.Min((int)(t * Rate), count - 1)] * 2.2f;
                foreach (float start in clacks)
                {
                    float since = t - start;
                    if (since >= 0f && since < 0.1f)
                        value += Sine(150f, since) * Mathf.Exp(-since * 45f) * 0.5f *
                            Mathf.Clamp01(since / 0.003f);
                }
                return value * 0.6f;
            };
        }

        // WAV mono de 16 bits.
        internal static void WriteWav(string name, float length, Func<float, float> wave)
        {
            int count = Mathf.RoundToInt(length * Rate);
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + count * 2);
                writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(Rate);
                writer.Write(Rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(count * 2);
                for (int i = 0; i < count; i++)
                    writer.Write((short)(Mathf.Clamp(wave(i / (float)Rate), -1f, 1f) * short.MaxValue));
                writer.Flush();
                File.WriteAllBytes(SynthPath(name), stream.ToArray());
            }
        }

        internal static string SynthPath(string name) => SynthFolder + "/" + name + ".wav";

        // ---------- Música y datos ----------

        private static void ImportMusic()
        {
            foreach (string name in Playlist)
            {
                string path = MusicFolder + "/" + name + ".mp3";
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) throw new InvalidOperationException("No se encontró " + path);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.loadType == AudioClipLoadType.Streaming &&
                    settings.compressionFormat == AudioCompressionFormat.Vorbis &&
                    Mathf.Approximately(settings.quality, 0.6f)) continue;
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        private static AudioClip[] Kenney(string folder, params string[] names)
        {
            var clips = new AudioClip[names.Length];
            for (int i = 0; i < names.Length; i++) clips[i] = Load<AudioClip>(folder + "/" + names[i] + ".ogg");
            return clips;
        }

        // Las cinco variantes numeradas de un sonido de impacto.
        private static AudioClip[] Variants(string prefix)
        {
            var names = new string[5];
            for (int i = 0; i < names.Length; i++) names[i] = prefix + "_00" + i;
            return Kenney(ImpactFolder, names);
        }

        private static AudioClip[] Synth(string name) => new[] { Load<AudioClip>(SynthPath(name)) };

        // Solo agrega lo que falte: los valores ajustados a mano se respetan.
        private static void BuildLibrary()
        {
            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder("Assets/Data", "Audio");
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrarySO>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SoundLibrarySO>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            var serialized = new SerializedObject(library);
            SerializedProperty sounds = serialized.FindProperty("_sounds");

            void Add(SoundId id, AudioClip[] clips, float volume, float cooldown = 0f, float variation = 0f,
                float pitch = 1f, float delay = 0f)
            {
                for (int i = 0; i < sounds.arraySize; i++)
                    if (sounds.GetArrayElementAtIndex(i).FindPropertyRelative("Id").intValue == (int)id) return;
                sounds.arraySize++;
                SerializedProperty entry = sounds.GetArrayElementAtIndex(sounds.arraySize - 1);
                entry.FindPropertyRelative("Id").intValue = (int)id;
                SetClips(entry.FindPropertyRelative("Clips"), clips);
                entry.FindPropertyRelative("Volume").floatValue = volume;
                entry.FindPropertyRelative("Pitch").floatValue = pitch;
                entry.FindPropertyRelative("PitchVariation").floatValue = variation;
                entry.FindPropertyRelative("Cooldown").floatValue = cooldown;
                entry.FindPropertyRelative("Delay").floatValue = delay;
            }

            Add(SoundId.ButtonHover, Kenney(InterfaceFolder, "select_001"), 0.4f, 0.05f);
            Add(SoundId.ButtonClick, Kenney(InterfaceFolder, "click_001"), 0.7f);
            Add(SoundId.ButtonBack, Kenney(InterfaceFolder, "back_001"), 0.7f);
            Add(SoundId.PauseOpen, Kenney(InterfaceFolder, "maximize_003"), 0.6f);
            Add(SoundId.PauseClose, Kenney(InterfaceFolder, "minimize_003"), 0.6f);
            Add(SoundId.FootGrass, Variants("footstep_grass"), 0.55f, 0.05f, 0.08f);
            Add(SoundId.FootConcrete, Variants("footstep_concrete"), 0.55f, 0.05f, 0.08f);
            Add(SoundId.FootBridge, Variants("footstep_wood"), 0.6f, 0.05f, 0.08f);
            Add(SoundId.CrashImpact, Variants("impactPunch_heavy"), 1f, 0.3f, 0.05f);
            Add(SoundId.CrashHorn, Synth("car_horn"), 0.5f, 0.5f);
            Add(SoundId.TrainImpact, Variants("impactMetal_heavy"), 1f, 0.3f, 0.05f);
            Add(SoundId.NearHorn, Synth("car_horn"), 0.25f, 6f, 0.1f);
            Add(SoundId.Infraction, Kenney(InterfaceFolder, "error_004"), 0.8f);
            // Con un golpe, espera un momento para no taparse con el impacto.
            Add(SoundId.GameOver, Kenney(InterfaceFolder, "minimize_006"), 0.9f, 0f, 0f, 0.65f, 0.35f);
            Add(SoundId.NewZone, Kenney(InterfaceFolder, "confirmation_001"), 0.8f);
            Add(SoundId.WalkStartBeep, Synth("walk_beep"), 0.4f);
            Add(SoundId.WalkBlinkBeep, Synth("blink_beep"), 0.3f);
            // El tiempo mínimo es el ritmo con el que se repite el «din-don».
            Add(SoundId.BarrierBell, Synth("crossing_bell"), 0.5f, 0.55f);
            Add(SoundId.TrainWhistle, Synth("train_whistle"), 0.7f, 1f);
            Add(SoundId.TrainRumble, Synth("train_rumble"), 0.7f);

            SerializedProperty playlist = serialized.FindProperty("_playlist");
            if (playlist.arraySize == 0)
            {
                var tracks = new AudioClip[Playlist.Length];
                for (int i = 0; i < tracks.Length; i++)
                    tracks[i] = Load<AudioClip>(MusicFolder + "/" + Playlist[i] + ".mp3");
                SetClips(playlist, tracks);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        private static void SetClips(SerializedProperty array, AudioClip[] clips)
        {
            array.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }

        // ---------- Escenas ----------

        // Servicio persistente, oyente y sonidos de botones: igual en las dos escenas.
        private static void BuildCommon(Scene scene)
        {
            // Debe ser un objeto raíz propio para poder conservarse entre escenas.
            AudioService service = Root<AudioService>(scene, "Audio");
            Shared.Set(service, "_library", Load<SoundLibrarySO>(LibraryPath));

            var buttons = new List<Button>();
            bool hasListener = false;
            Camera camera = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                buttons.AddRange(root.GetComponentsInChildren<Button>(true));
                if (root.GetComponentInChildren<AudioListener>(true) != null) hasListener = true;
                if (camera == null) camera = root.GetComponentInChildren<Camera>(true);
            }
            if (!hasListener)
            {
                if (camera == null) throw new InvalidOperationException(scene.name + " sin cámara");
                camera.gameObject.AddComponent<AudioListener>();
            }

            foreach (Button button in buttons)
            {
                UIButtonSound sound = button.GetComponent<UIButtonSound>();
                if (sound == null) sound = button.gameObject.AddComponent<UIButtonSound>();
                bool back = button.name == "PauseMenuButton" || button.name == "ResultMenuButton" ||
                    button.name == "QuitButton";
                var serialized = new SerializedObject(sound);
                serialized.FindProperty("_click").intValue =
                    (int)(back ? SoundId.ButtonBack : SoundId.ButtonClick);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Shared.Record(sound);
            }
        }

        private static T Root<T>(Scene scene, string name) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponent<T>();
                if (found != null) return found;
            }
            var created = new GameObject(name);
            SceneManager.MoveGameObjectToScene(created, scene);
            return created.AddComponent<T>();
        }

        private static void BuildGame(Scene scene)
        {
            BuildPauseControls(scene);
            BuildCommon(scene);

            GameAudio audio = Root<GameAudio>(scene, "GameAudio");
            Shared.Set(audio, "_library", Load<SoundLibrarySO>(LibraryPath));
            Shared.Set(audio, "_session", Shared.Find<GameSession>(scene));
            Shared.Set(audio, "_events", Shared.Find<EventBus>(scene));
            Shared.Set(audio, "_player", Shared.Find<GridMovement>(scene));
            Shared.Set(audio, "_lanes", Shared.Find<LaneGenerator>(scene));
            Shared.Set(audio, "_zones", Shared.Find<ZoneNotice>(scene));
        }

        private static void BuildPauseControls(Scene scene)
        {
            Ui.Look look = Ui.LoadLook();
            PauseController pause = Shared.Find<PauseController>(scene);
            GameObject root = Shared.Get<GameObject>(pause, "_root");
            var card = (RectTransform)Shared.Child(root.transform, "ResultCard");
            card.sizeDelta = new Vector2(card.sizeDelta.x, PauseCardHeight);
            Shared.Record(card);
            // Vuelve a ajustar la sombra al nuevo alto.
            Ui.StylePanel(card, look, true);

            Button resume = Shared.Get<Button>(pause, "_resume");
            LocalizeStringEvent label = resume.GetComponentInChildren<LocalizeStringEvent>(true);
            if (label == null) throw new InvalidOperationException("El botón Reanudar no tiene texto");

            Label(card, "MusicLabel", label, "audio.music", -436f);
            Slider music = BuildSlider(card, "MusicSlider", look, -436f);
            Label(card, "SfxLabel", label, "audio.sfx", -500f);
            Slider sfx = BuildSlider(card, "SfxSlider", look, -500f);

            Transform existing = card.Find("MuteButton");
            Button mute = existing != null ? existing.GetComponent<Button>() : Object.Instantiate(resume, card, false);
            mute.name = "MuteButton";
            var muteRect = (RectTransform)mute.transform;
            muteRect.anchoredPosition = new Vector2(430f, -582f);
            Shared.Record(muteRect);
            LocalizeStringEvent muteLabel = mute.GetComponentInChildren<LocalizeStringEvent>(true);
            Shared.SetKey(muteLabel.gameObject, "audio.mute.off");

            AudioSettingsPanel panel = root.GetComponent<AudioSettingsPanel>();
            if (panel == null) panel = root.AddComponent<AudioSettingsPanel>();
            Shared.Set(panel, "_music", music);
            Shared.Set(panel, "_sfx", sfx);
            Shared.Set(panel, "_mute", mute);
            Shared.Set(panel, "_muteLabel", muteLabel);
        }

        private static void Label(RectTransform card, string name, LocalizeStringEvent source, string key, float y)
        {
            Transform existing = card.Find(name);
            GameObject label = existing != null
                ? existing.gameObject : Object.Instantiate(source.gameObject, card, false);
            label.name = name;
            Place((RectTransform)label.transform, new Vector2(60f, y), new Vector2(240f, 48f),
                new Vector2(0f, 0.5f));
            var text = label.GetComponent<TMP_Text>();
            text.alignment = TextAlignmentOptions.MidlineLeft;
            EditorUtility.SetDirty(text);
            Shared.SetKey(label, key);
        }

        private static Slider BuildSlider(RectTransform card, string name, Ui.Look look, float y)
        {
            RectTransform root = Child(card, name);
            Place(root, new Vector2(560f, y), new Vector2(480f, 44f), new Vector2(0.5f, 0.5f));

            Image background = Ui.Layer(root, "Background", look.Panel, new Color(0f, 0f, 0f, 0.55f));
            background.pixelsPerUnitMultiplier = 5f;
            // La zona ancha permite hacer clic en la barra.
            background.raycastTarget = true;
            Band(background.rectTransform, 16f, 0f);

            RectTransform fillArea = Child(root, "Fill Area");
            Band(fillArea, 16f, 0f);
            Image fill = Ui.Layer(fillArea, "Fill", look.Panel, look.Style.ButtonHighlighted);
            fill.pixelsPerUnitMultiplier = 5f;
            fill.rectTransform.sizeDelta = Vector2.zero;

            RectTransform handleArea = Child(root, "Handle Slide Area");
            Band(handleArea, 36f, 18f);
            Image handle = Ui.Layer(handleArea, "Handle", look.Panel, Color.white);
            handle.pixelsPerUnitMultiplier = 1.8f;
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(36f, 0f);

            Slider slider = root.GetComponent<Slider>();
            if (slider == null) slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            // Con pasos enteros, cada flecha del teclado cambia un 10 %.
            slider.minValue = 0f;
            slider.maxValue = SliderSteps;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(SliderSteps);

            ColorBlock colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = look.Style.FocusRing;
            colors.selectedColor = look.Style.FocusRing;
            colors.pressedColor = look.Style.FocusRing;
            colors.colorMultiplier = 1f;
            slider.colors = colors;
            EditorUtility.SetDirty(slider);
            return slider;
        }

        private static RectTransform Child(RectTransform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return (RectTransform)existing;
            var created = new GameObject(name, typeof(RectTransform));
            created.layer = parent.gameObject.layer;
            created.transform.SetParent(parent, false);
            return (RectTransform)created.transform;
        }

        // Posición medida desde la esquina superior izquierda de la tarjeta.
        private static void Place(RectTransform rect, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            Shared.Record(rect);
        }

        // Franja centrada en vertical que ocupa el ancho, con margen a los lados.
        private static void Band(RectTransform rect, float height, float margin)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(-margin * 2f, height);
            rect.anchoredPosition = Vector2.zero;
        }
    }
}
