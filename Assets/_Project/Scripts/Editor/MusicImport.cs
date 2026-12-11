using UnityEditor;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Anything under Audio/Music is imported as Vorbis. Long loops stream from the APK instead of sitting in memory;
    /// the short result stingers are decompressed on load so they start on the exact frame.
    /// </summary>
    class MusicImport : AssetPostprocessor
    {
        const string Folder = "Assets/_Project/Audio/Music/";
        const float Quality = 0.4f;

        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (AudioImporter)assetImporter;
            // By name: the length is not known yet, and settings changed after the import make it non-deterministic.
            bool stinger = assetPath.EndsWith("Win.ogg") || assetPath.EndsWith("Lose.ogg");
            var settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = Quality;
            settings.loadType = stinger ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
        }
    }
}
