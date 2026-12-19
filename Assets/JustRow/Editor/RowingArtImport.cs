using UnityEditor;
using UnityEngine;

namespace JustRow
{
    public class RowingArtImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if(assetPath.Contains("/ThumbBuddy/")){
                var buddy=(ModelImporter)assetImporter;
                buddy.importNormals=ModelImporterNormals.Calculate;
                buddy.normalSmoothingSource=ModelImporterNormalSmoothingSource.FromAngle;
                buddy.normalCalculationMode=ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                buddy.normalSmoothingAngle=145f;
                buddy.importAnimation=false;
                buddy.isReadable=true;
                buddy.animationType=ModelImporterAnimationType.Generic;
                buddy.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
                return;
            }
            if(!assetPath.Contains("/RowingArt/") && !assetPath.Contains("/Rowers/") && !assetPath.Contains("/CityRowers/"))return;
            var importer=(ModelImporter)assetImporter;
            importer.importAnimation=false;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.addCollider=false;
        }
        void OnPreprocessTexture()
        {
            if(!assetPath.Contains("/RowingArt/") && !assetPath.Contains("/Rowers/") && !assetPath.Contains("/CityRowers/"))return;
            var importer=(TextureImporter)assetImporter;
            importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=512;
        }
        [InitializeOnLoadMethod]
        static void Prepare(){EditorApplication.delayCall+=KeepShaders;}
        static void KeepShaders()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating){EditorApplication.delayCall+=KeepShaders;return;}
            const string folder="Assets/JustRow/Resources/RowingArt/";
            if(!AssetDatabase.IsValidFolder(folder.TrimEnd('/')))return;
            if(!AssetDatabase.LoadAssetAtPath<Material>(folder+"Palette.mat"))
            {
                var m=new Material(Shader.Find("Unlit/Texture"));
                m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"colormap.png");
                AssetDatabase.CreateAsset(m,folder+"Palette.mat");
            }
            if(!AssetDatabase.LoadAssetAtPath<Material>(folder+"Solid.mat"))
                AssetDatabase.CreateAsset(new Material(Shader.Find("Unlit/Color")),folder+"Solid.mat");
        }
    }
}
