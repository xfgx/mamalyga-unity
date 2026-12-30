#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Mamalyga.EditorTools
{
    /// <summary>Музыка читается с диска потоком (не ест память и не тормозит при смене трека), короткие звуки — сразу в памяти. Качество умеренное, чтобы APK не распух.</summary>
    public sealed class AudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool song = n.StartsWith("tr_", System.StringComparison.Ordinal) || n.StartsWith("music", System.StringComparison.Ordinal) || n == "dance"; var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = song ? 0.32f : 0.5f; s.loadType = song ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; a.defaultSampleSettings = s;
        }
    }
}
#endif
