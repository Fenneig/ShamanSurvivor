#if UNITY_EDITOR
using System.Collections.Generic;
using ShamanSurvivor.Configs;
using UnityEditor;
using UnityEngine;

namespace ShamanSurvivor.Presentation
{
    internal static class EnemyProjectileResourceBaker
    {
        internal static bool TryBake(EnemyProjectileVisualConfig config, SpriteRenderer source,
            out EnemyProjectileRenderResources resources)
        {
            resources = null;
            var sprite = source.sprite;
            if (sprite == null || sprite.texture == null || sprite.packed || sprite.pixelsPerUnit <= 0f)
            {
                Debug.LogError("Use an unpacked projectile sprite with valid pixels per unit.", source);
                return false;
            }
            Rect rect = sprite.rect;
            Texture2D texture = sprite.texture;
            if (rect.width < 1f || rect.height < 1f || rect.xMin < 0f || rect.yMin < 0f ||
                rect.xMax > texture.width || rect.yMax > texture.height)
            {
                Debug.LogError("Invalid projectile sprite texture rectangle.", source);
                return false;
            }

            string path = EditorUtility.SaveFilePanelInProject("Save projectile render resources",
                config.name + "_" + sprite.name + "_Resources", "asset", "Choose a folder for shared projectile meshes and materials.");
            if (string.IsNullOrEmpty(path)) return false;
            path = AssetDatabase.GenerateUniqueAssetPath(path);

            resources = ScriptableObject.CreateInstance<EnemyProjectileRenderResources>();
            AssetDatabase.CreateAsset(resources, path);
            var meshes = new Dictionary<float, Mesh>();
            var profile = BakeBody(resources, config, source, EnemyProjectileEffectMode.Profile, meshes);
            var bodyOnly = BakeBody(resources, config, source, EnemyProjectileEffectMode.BodyOnly, meshes);
            var outlineOnly = BakeBody(resources, config, source, EnemyProjectileEffectMode.OutlineOnly, meshes);
            var trailMaterial = new Material(config.SpriteShader) { name = config.name + " Trail" };
            trailMaterial.SetFloat("_TrailMode", 1f);
            trailMaterial.SetColor("_Color", config.TrailColor);
            AssetDatabase.AddObjectToAsset(trailMaterial, resources);
            resources.Initialize(config, source, profile, bodyOnly, outlineOnly, trailMaterial);
            EditorUtility.SetDirty(resources);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);
            resources = AssetDatabase.LoadAssetAtPath<EnemyProjectileRenderResources>(path);
            return resources != null;
        }

        private static EnemyProjectileRenderResources.BodyResource BakeBody(EnemyProjectileRenderResources resources,
            EnemyProjectileVisualConfig config, SpriteRenderer source, EnemyProjectileEffectMode mode,
            Dictionary<float, Mesh> meshes)
        {
            Sprite sprite = source.sprite;
            Rect rect = sprite.rect;
            Texture2D texture = sprite.texture;
            float outlineWidth = mode != EnemyProjectileEffectMode.BodyOnly && config.OutlineEnabled
                ? Mathf.Clamp(config.OutlineWidthPixels, 0f, 4f) : 0f;
            float glowWidth = mode == EnemyProjectileEffectMode.Profile && config.GlowEnabled
                ? Mathf.Clamp(config.GlowRadiusPixels, 0f, 8f) : 0f;
            if (glowWidth > 0f) glowWidth = Mathf.Max(outlineWidth, glowWidth);
            float maxWidth = Mathf.Max(outlineWidth, glowWidth);
            float padding = maxWidth > 0f ? Mathf.Ceil(maxWidth) + 1f : 0f;
            if (!meshes.TryGetValue(padding, out var mesh))
            {
                Vector2 min = (-sprite.pivot - Vector2.one * padding) / sprite.pixelsPerUnit;
                Vector2 max = (rect.size - sprite.pivot + Vector2.one * padding) / sprite.pixelsPerUnit;
                Vector2 uvMin = new Vector2((rect.xMin - padding) / texture.width, (rect.yMin - padding) / texture.height);
                Vector2 uvMax = new Vector2((rect.xMax + padding) / texture.width, (rect.yMax + padding) / texture.height);
                mesh = CreateQuad(sprite.name + " Quad " + padding, min, max, uvMin, uvMax, source.flipX, source.flipY);
                AssetDatabase.AddObjectToAsset(mesh, resources);
                meshes.Add(padding, mesh);
            }
            var material = new Material(config.SpriteShader) { name = config.name + " " + mode };
            material.SetTexture("_MainTex", texture);
            material.SetColor("_Color", source.color);
            material.SetFloat("_Brightness", Mathf.Clamp(config.Brightness, 0f, 3f));
            material.SetColor("_OutlineColor", config.OutlineColor);
            material.SetColor("_GlowColor", config.GlowColor);
            material.SetFloat("_OutlineWidth", outlineWidth);
            material.SetFloat("_GlowWidth", glowWidth);
            material.SetVector("_TexelSizeXY", new Vector4(1f / texture.width, 1f / texture.height, 0f, 0f));
            material.SetVector("_SpriteUVRect", new Vector4(rect.xMin / texture.width, rect.yMin / texture.height,
                rect.xMax / texture.width, rect.yMax / texture.height));
            material.SetFloat("_TrailMode", 0f);
            AssetDatabase.AddObjectToAsset(material, resources);
            return new EnemyProjectileRenderResources.BodyResource { Mesh = mesh, Material = material };
        }

        private static Mesh CreateQuad(string name, Vector2 min, Vector2 max, Vector2 uvMin, Vector2 uvMax, bool flipX, bool flipY)
        {
            float sx = flipX ? -1f : 1f;
            float sy = flipY ? -1f : 1f;
            var mesh = new Mesh { name = name };
            mesh.vertices = new[] { new Vector3(min.x * sx, min.y * sy, 0f), new Vector3(min.x * sx, max.y * sy, 0f),
                new Vector3(max.x * sx, max.y * sy, 0f), new Vector3(max.x * sx, min.y * sy, 0f) };
            mesh.uv = new[] { uvMin, new Vector2(uvMin.x, uvMax.y), uvMax, new Vector2(uvMax.x, uvMin.y) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
