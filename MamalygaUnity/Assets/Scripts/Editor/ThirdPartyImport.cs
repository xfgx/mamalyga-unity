using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mamalyga.EditorTools
{
    /// <summary>Настройки импорта сторонних ассетов (Assets/Resources/TP, скачиваются ci/fetch-assets.sh):
    /// персонажи и анимации Mixamo — Humanoid (анимации пакета Stickman подходят всем 100 Avatars), анимации на месте,
    /// модели окружения — без анимаций и с доступом к сетке для статического батчинга; текстуры — в разумном размере для телефона.</summary>
    public sealed class ThirdPartyImport : AssetPostprocessor
    {
        const string TP = "Assets/Resources/TP/";
        static readonly string[] Loops = { "Idle", "Idle2", "Walking", "Run", "Dance1", "Wave", "Cheers", "Clap", "Sad", "Sitting", "Pushing", "Boxing", "Floating" };

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(TP)) return;
            var mi = (ModelImporter)assetImporter;
            bool anim = assetPath.StartsWith(TP + "Anim/");
            bool human = anim || assetPath.StartsWith(TP + "Hero/") || assetPath.StartsWith(TP + "Chars/");
            mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = false; mi.addCollider = false;
            mi.isReadable = !human; // окружение объединяется статическим батчингом во время игры
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (human)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.optimizeGameObjects = false;
                mi.importAnimation = anim;
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(TP + "Anim/")) return;
            var mi = (ModelImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath);
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = n; c.loopTime = Loops.Contains(n);
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TP)) return;
            var ti = (TextureImporter)assetImporter;
            ti.mipmapEnabled = true; ti.isReadable = false;
            ti.maxTextureSize = assetPath.Contains("/Hero/Tex/") ? 128 : assetPath.Contains("II-68") ? 1024 : 512;
            ti.textureCompression = TextureImporterCompression.Compressed;
            if (assetPath.Contains("/Tex/panelka/")) ti.wrapMode = TextureWrapMode.Repeat;
        }
    }
}
