using UnityEditor;

namespace MacKiem.EditorTools
{
    /// <summary>Mảnh tranh nhân vật: giữ mipmap để thu nhỏ vẫn mịn, nén chất lượng cao, không lặp mép.</summary>
    public class NhapManhNhanVat : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/NhanVat/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.filterMode = UnityEngine.FilterMode.Trilinear;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 1024;
        }
    }
}
