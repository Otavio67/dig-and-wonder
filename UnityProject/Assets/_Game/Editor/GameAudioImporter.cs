using UnityEditor;
using UnityEngine;

namespace DigAndWonder.Editor
{
    /// <summary>Efeitos curtos: mono, prontos na memória e com compressão leve. O laço do motor fica sem compressão para não abrir falha na emenda.</summary>
    public sealed class GameAudioImporter : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Game/Resources/Audio/")) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = assetPath.Contains("/motor_") ? AudioCompressionFormat.PCM : AudioCompressionFormat.ADPCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
        }
    }
}
