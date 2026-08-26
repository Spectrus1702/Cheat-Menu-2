using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public static class TextureDumper
    {
        private static bool _done;

        public static void DumpToFile(string path)
        {
            if (_done) return;
            _done = true;

            var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
            if (sprites.Length == 0) return;

            var sb = new StringBuilder();

            // Collect unique textures referenced by sprites
            var texNames = new HashSet<string>();
            foreach (var s in sprites)
            {
                if (s?.texture != null) texNames.Add(s.texture.name);
            }

            // Build texture lookup
            var allTex = Resources.FindObjectsOfTypeAll<Texture2D>();
            var texMeta = new Dictionary<string, (int w, int h, string format)>();
            foreach (var t in allTex)
            {
                if (t != null && texNames.Contains(t.name) && !texMeta.ContainsKey(t.name))
                    texMeta[t.name] = (t.width, t.height, t.format.ToString());
            }

            // ---- Sprites ----
            sb.AppendLine("{");
            sb.AppendLine("  \"sprites\": [");
            bool first = true;
            foreach (var s in sprites)
            {
                if (s?.texture == null) continue;
                if (!first) sb.AppendLine(",");
                first = false;
                sb.Append("    {");
                sb.Append($"\"name\": \"{Escape(s.name)}\", ");
                sb.Append($"\"texture\": \"{Escape(s.texture.name)}\", ");
                sb.Append($"\"x\": {s.rect.x:F1}, ");
                sb.Append($"\"y\": {s.rect.y:F1}, ");
                sb.Append($"\"w\": {s.rect.width:F1}, ");
                sb.Append($"\"h\": {s.rect.height:F1}");
                sb.Append("}");
            }
            sb.AppendLine();
            sb.AppendLine("  ],");

            // ---- Textures ----
            sb.AppendLine("  \"textures\": [");
            first = true;
            foreach (var kv in texMeta)
            {
                if (!first) sb.AppendLine(",");
                first = false;
                sb.Append("    {");
                sb.Append($"\"name\": \"{Escape(kv.Key)}\", ");
                sb.Append($"\"w\": {kv.Value.w}, ");
                sb.Append($"\"h\": {kv.Value.h}, ");
                sb.Append($"\"format\": \"{kv.Value.format}\"");
                sb.Append("}");
            }
            sb.AppendLine();
            sb.AppendLine("  ]");
            sb.AppendLine("}");

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static Dictionary<string, Sprite> _spriteCache;

        public static Sprite FindSprite(string name)
        {
            if (_spriteCache == null) BuildSpriteCache();
            _spriteCache.TryGetValue(name, out var sprite);
            return sprite;
        }

        private static void BuildSpriteCache()
        {
            _spriteCache = new Dictionary<string, Sprite>();
            var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
            foreach (var s in sprites)
            {
                if (s != null && !_spriteCache.ContainsKey(s.name))
                    _spriteCache[s.name] = s;
            }
        }

        private static Dictionary<string, Texture2D> _textureCache;

        public static Texture2D FindTexture(string name)
        {
            if (_textureCache == null) BuildTextureCache();
            _textureCache.TryGetValue(name, out var tex);
            return tex;
        }

        private static void BuildTextureCache()
        {
            _textureCache = new Dictionary<string, Texture2D>();
            var textures = Resources.FindObjectsOfTypeAll<Texture2D>();
            foreach (var t in textures)
            {
                if (t != null && !_textureCache.ContainsKey(t.name))
                    _textureCache[t.name] = t;
            }
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
