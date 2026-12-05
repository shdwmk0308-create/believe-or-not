using System;
using System.Collections.Generic;
using System.IO;
using LieGame.Game;
using UnityEditor;
using UnityEngine;

namespace LieGame.EditorTools
{
    public static class AssetTool
    {
        private const int SamplesPerSide = 4;

        public static void Apply()
        {
            EnsureFolder("Assets/Шрифты");
            EnsureFolder(ToolPaths.InterfaceSprites);
            EnsureFolder(ToolPaths.BackgroundSprites);
            EnsureFolder(ToolPaths.TableSprites);
            EnsureSprites();
            RoomTool.EnsureRoomSprites();
            FontTool.EnsureFont();
            GameLanguage language = EnsureAsset<GameLanguage>(ToolPaths.Language);
            GirlDifficulty difficulty = EnsureAsset<GirlDifficulty>(ToolPaths.Difficulty);
            GirlTells tells = EnsureTells();
            RuleVariant rules = EnsureAsset<RuleVariant>(ToolPaths.Rules);
            PaletteTool.EnsurePalette();
            GameSettings settings = SceneEdit.Asset<GameSettings>(ToolPaths.Settings);
            if (settings != null)
            {
                SceneEdit.Ref(settings, "difficulty", difficulty);
                SceneEdit.Ref(settings, "tells", tells);
                SceneEdit.Ref(settings, "rules", rules);
            }
            CardArtTool.Apply();
            FaceTool.Apply();
            EnsureSounds();
            EnsureScenario();
            FillEmptyData();
            TextMigration.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"AssetTool: language '{language.name}', difficulty '{difficulty.name}', tells '{tells.name}', rules '{rules.name}' ready");
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static GirlTells EnsureTells()
        {
            GirlTells tells = EnsureAsset<GirlTells>(ToolPaths.Tells);
            if (tells.Entries.Count > 0)
            {
                return tells;
            }
            Undo.RecordObject(tells, "Tells defaults");
            tells.SetEntries(new List<GirlTellEntry>
            {
                new GirlTellEntry("look_away", "Отводит взгляд", LieGame.Core.TellKind.LookAway, new[] { 0.8f, 0.3f, 0.1f }, new[] { 0.1f, 0.3f, 0.35f }),
                new GirlTellEntry("pause_before_line", "Пауза перед репликой", LieGame.Core.TellKind.PauseBeforeLine, new[] { 0f, 0.6f, 0.5f }, new[] { 0f, 0.2f, 0.3f }),
                new GirlTellEntry("rapid_blink", "Частое моргание", LieGame.Core.TellKind.RapidBlink, new[] { 0f, 0f, 0.5f }, new[] { 0f, 0f, 0.3f }),
                new GirlTellEntry("touch_ribbon", "Трогает ленту", LieGame.Core.TellKind.TouchRibbon, new[] { 0f }, new[] { 0f }),
                new GirlTellEntry("fast_line", "Слишком быстрая реплика", LieGame.Core.TellKind.FastLine, new[] { 0f }, new[] { 0f }),
                new GirlTellEntry("slight_smile", "Лёгкая улыбка", LieGame.Core.TellKind.SlightSmile, new[] { 0f }, new[] { 0f })
            });
            EditorUtility.SetDirty(tells);
            Debug.Log("AssetTool: default tells written");
            return tells;
        }

        private static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log("Created " + path);
            return asset;
        }

        private static void FillEmptyData()
        {
            GirlCharacter character = AssetDatabase.LoadAssetAtPath<GirlCharacter>(ToolPaths.Character);
            if (character != null && character.HasEmptySituations && character.SourceJson != null)
            {
                Undo.RecordObject(character, "Lines");
                character.FillFromJson(character.SourceJson.text, true);
                EditorUtility.SetDirty(character);
                Debug.Log("AssetTool: empty line groups filled from JSON");
            }
            PlayerQuestionBank players = AssetDatabase.LoadAssetAtPath<PlayerQuestionBank>(ToolPaths.PlayerQuestions);
            if (players != null && players.Count == 0 && players.SourceJson != null)
            {
                players.FillFromSource();
            }
            GirlQuestionBank girls = AssetDatabase.LoadAssetAtPath<GirlQuestionBank>(ToolPaths.GirlQuestions);
            if (girls != null && girls.Count == 0 && girls.SourceJson != null)
            {
                girls.FillFromSource();
            }
            StoryFragments story = AssetDatabase.LoadAssetAtPath<StoryFragments>(ToolPaths.Story);
            if (story != null && story.Count == 0 && story.SourceJson != null)
            {
                story.FillFromSource();
            }
            UiTexts texts = AssetDatabase.LoadAssetAtPath<UiTexts>(ToolPaths.Texts);
            if (texts != null && texts.Count == 0 && texts.SourceJson != null)
            {
                texts.FillFromSource();
            }
            Scenario scenario = AssetDatabase.LoadAssetAtPath<Scenario>(ToolPaths.Scenario);
            if (scenario != null && scenario.Intro.Count + scenario.Remarks.Count + scenario.LateRemarks.Count + scenario.Finale.Count == 0 && scenario.SourceJson != null)
            {
                scenario.FillFromSource();
                EditorUtility.SetDirty(scenario);
            }
        }

        private static void EnsureSounds()
        {
            SoundLibrary sounds = SceneEdit.Asset<SoundLibrary>(ToolPaths.Sounds);
            AudioClip music = AssetDatabase.LoadAssetAtPath<AudioClip>(ToolPaths.Music);
            if (sounds == null || music == null)
            {
                Debug.LogError("AssetTool: sound library or music not found");
                return;
            }
            AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(ToolPaths.Music);
            AudioImporterSampleSettings sample = importer.defaultSampleSettings;
            if (sample.loadType != AudioClipLoadType.Streaming || sample.compressionFormat != AudioCompressionFormat.Vorbis)
            {
                sample.loadType = AudioClipLoadType.Streaming;
                sample.compressionFormat = AudioCompressionFormat.Vorbis;
                sample.quality = 0.7f;
                importer.defaultSampleSettings = sample;
                importer.SaveAndReimport();
                music = AssetDatabase.LoadAssetAtPath<AudioClip>(ToolPaths.Music);
            }
            SceneEdit.Ref(sounds, "music", music);
            SceneEdit.Ref(sounds, "menuMusic", music);
            List<UnityEngine.Object> cardClips = new List<UnityEngine.Object>();
            for (int i = 1; AssetDatabase.LoadAssetAtPath<AudioClip>(ToolPaths.CardSoundPrefix + i + ".wav") is AudioClip clip; i++)
            {
                cardClips.Add(clip);
            }
            SceneEdit.Refs(sounds, "place.clips", cardClips);
        }

        private static void EnsureScenario()
        {
            Scenario scenario = EnsureAsset<Scenario>(ToolPaths.Scenario);
            TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(ToolPaths.ScenarioJson);
            if (json == null)
            {
                Debug.LogError("Scenario JSON not found: " + ToolPaths.ScenarioJson);
                return;
            }
            SceneEdit.Ref(scenario, "sourceJson", json);
        }

        private static void EnsureSprites()
        {
            WriteSprite(ToolPaths.TrustIcon, 128, 128, 100f, PaintHeart);
            WriteSprite(ToolPaths.ContinueArrow, 64, 64, 100f, PaintArrow);
        }

        private static Color PaintArrow(float u, float v)
        {
            float half = 0.42f * (v - 0.2f) / 0.6f;
            bool isInside = v > 0.2f && v < 0.8f && Mathf.Abs(u - 0.5f) < half;
            return isInside ? Color.white : Color.clear;
        }

        private static void WriteSprite(string path, int width, int height, float pixelsPerUnit, Func<float, float, Color> paint)
        {
            if (File.Exists(path))
            {
                return;
            }
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(PaintPixels(width, height, paint));
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            Debug.Log("Created sprite " + path);
        }

        private static Color[] PaintPixels(int width, int height, Func<float, float, Color> paint)
        {
            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = PaintPixel(x, y, width, height, paint);
                }
            }
            return pixels;
        }

        private static Color PaintPixel(int x, int y, int width, int height, Func<float, float, Color> paint)
        {
            Color sum = Color.clear;
            for (int sampleY = 0; sampleY < SamplesPerSide; sampleY++)
            {
                for (int sampleX = 0; sampleX < SamplesPerSide; sampleX++)
                {
                    float u = (x + (sampleX + 0.5f) / SamplesPerSide) / width;
                    float v = (y + (sampleY + 0.5f) / SamplesPerSide) / height;
                    Color color = paint(u, v);
                    sum += new Color(color.r * color.a, color.g * color.a, color.b * color.a, color.a);
                }
            }
            sum /= SamplesPerSide * SamplesPerSide;
            return sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : Color.clear;
        }

        private static Color PaintHeart(float u, float v)
        {
            float x = (u - 0.5f) * 2.6f;
            float y = (v - 0.45f) * 2.6f;
            float circle = x * x + y * y - 1f;
            float value = circle * circle * circle - x * x * y * y * y;
            return value <= 0f ? Color.white : Color.clear;
        }
    }
}
