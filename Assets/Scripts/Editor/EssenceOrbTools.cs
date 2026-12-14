#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using CoChanNhan.Aperture;
using CoChanNhan.UI;

namespace CoChanNhan.EditorTools
{
    /// <summary>Tự đặt import setting pixel art cho mọi ảnh trong Sprite/UI/EssenceOrb.</summary>
    public class EssenceOrbSpriteImporter : AssetPostprocessor
    {
        const string Folder = "Assets/Sprite/UI/EssenceOrb/";

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
        }
    }

    public static class EssenceOrbBuilder
    {
        const string Root = "Assets/Sprite/UI/EssenceOrb";

        [MenuItem("Tools/Co Chan Nhan/Tao Orb Chan Nguyen (chon o tron HUD truoc)")]
        static void Build()
        {
            var parent = Selection.activeTransform as RectTransform;
            if (parent == null || parent.GetComponentInParent<Canvas>() == null)
            {
                EditorUtility.DisplayDialog("Orb Chân Nguyên",
                    "Hãy chọn một object UI nằm trong Canvas (vd: ô tròn của HUD) rồi chạy lại.", "OK");
                return;
            }

            var orb = NewUI("EssenceOrb", parent);
            orb.anchorMin = orb.anchorMax = new Vector2(0.5f, 0.5f);
            orb.sizeDelta = new Vector2(192, 192);

            var back = NewUI("Back", orb); Stretch(back);
            AddImage(back, AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/essence_orb_back.png"));

            var liquid = NewUI("Liquid", orb); Stretch(liquid);
            var raw = liquid.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            raw.raycastTarget = false;

            var gloss = NewUI("Gloss", orb); Stretch(gloss);
            AddImage(gloss, AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/essence_orb_gloss.png"));

            var view = orb.gameObject.AddComponent<PrimevalEssenceOrb>();
            view.liquidImage = raw;
            view.essence = Object.FindFirstObjectByType<PrimevalEssence>();

            Undo.RegisterCreatedObjectUndo(orb.gameObject, "Create Essence Orb");
            Selection.activeGameObject = orb.gameObject;
            if (view.essence == null)
                Debug.LogWarning("Chưa có PrimevalEssence trong scene – hãy Add Component 'PrimevalEssence' vào Player.");
        }

        static RectTransform NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void AddImage(RectTransform rt, Sprite s)
        {
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = s;
            img.raycastTarget = false;
        }
    }
}
#endif
