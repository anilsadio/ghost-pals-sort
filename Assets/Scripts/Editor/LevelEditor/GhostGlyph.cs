using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // A little ghost character for the level editor: a tinted silhouette (round head, wavy hem, side nubs) with a face.
    // Built once as alpha masks so every Pal in the editor is two draw calls.
    public static class GhostGlyph
    {
        private const int k_Size = 64;
        private const int k_Samples = 4;
        private const float k_DarkBodyLuminance = 0.35f;

        private static readonly Color s_Outline = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color s_DarkFace = new Color(0.1f, 0.08f, 0.14f);
        private static readonly Color s_LightFace = new Color(0.95f, 0.95f, 0.98f);
        private static readonly Color s_MysteryBody = new Color(0.42f, 0.42f, 0.48f);

        private const string k_HiddenIconPath = "Assets/Art/Pals/HiddenPal.png";

        private static Texture2D s_HiddenIcon;
        private static Texture2D s_Body;
        private static Texture2D s_Face;
        private static Texture2D s_Shine;

        // A Pal in `color`; a mystery Pal is drawn hidden, with a dot of its true color.
        public static void Draw(Rect rect, Color color, bool mystery, float alpha = 1f)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            EnsureTextures();
            if (mystery)
            {
                DrawMystery(rect, color, alpha);
            }
            else
            {
                DrawPal(rect, color, alpha);
            }
        }

        private static void DrawPal(Rect rect, Color body, float alpha)
        {
            DrawSilhouette(rect, body, alpha);
            Color face = Luminance(body) < k_DarkBodyLuminance ? s_LightFace : s_DarkFace;
            face.a *= alpha;
            GUI.DrawTexture(rect, s_Face, ScaleMode.ScaleToFit, true, 0f, face, 0f, 0f);
        }

        // A hidden Pal: grey ghost with a '?' and a dot of its true color.
        private static void DrawMystery(Rect rect, Color trueColor, float alpha)
        {
            Texture2D icon = HiddenIcon();
            if (icon != null)
            {
                GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true, 0f, new Color(1f, 1f, 1f, alpha), 0f, 0f);
            }
            else
            {
                DrawSilhouette(rect, s_MysteryBody, alpha);
                GUIStyle question = LevelEditorStyles.QuestionMark;
                question.fontSize = Mathf.Max(9, Mathf.RoundToInt(rect.height * 0.42f));
                GUI.Label(new Rect(rect.x, rect.y + rect.height * 0.04f, rect.width, rect.height * 0.7f), "?", question);
            }

            float dot = Mathf.Max(6f, rect.width * 0.3f);
            var badge = new Rect(rect.xMax - dot * 0.9f, rect.yMax - dot * 1.05f, dot, dot);
            GUI.DrawTexture(badge, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, 0.7f * alpha), 0f, dot * 0.5f);
            var inner = new Rect(badge.x + 1.5f, badge.y + 1.5f, badge.width - 3f, badge.height - 3f);
            Color tint = trueColor;
            tint.a *= alpha;
            GUI.DrawTexture(inner, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, tint, 0f, inner.width * 0.5f);
        }

        private static Texture2D HiddenIcon()
        {
            if (s_HiddenIcon == null)
            {
                s_HiddenIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(k_HiddenIconPath);
            }

            return s_HiddenIcon;
        }

        private static void DrawSilhouette(Rect rect, Color body, float alpha)
        {
            float grow = Mathf.Max(1.5f, rect.width * 0.05f);
            Color outline = s_Outline;
            outline.a *= alpha;
            var outer = new Rect(rect.x - grow, rect.y - grow, rect.width + grow * 2f, rect.height + grow * 2f);
            GUI.DrawTexture(outer, s_Body, ScaleMode.ScaleToFit, true, 0f, outline, 0f, 0f);
            body.a *= alpha;
            GUI.DrawTexture(rect, s_Body, ScaleMode.ScaleToFit, true, 0f, body, 0f, 0f);
            GUI.DrawTexture(rect, s_Shine, ScaleMode.ScaleToFit, true, 0f, new Color(1f, 1f, 1f, 0.35f * alpha), 0f, 0f);
        }

        private static float Luminance(Color color)
        {
            return color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
        }

        private static void EnsureTextures()
        {
            // Unity null check: the textures are destroyed on domain reload and scene changes.
            if (s_Body == null)
            {
                s_Body = Bake(InsideBody);
            }

            if (s_Face == null)
            {
                s_Face = Bake(InsideFace);
            }

            if (s_Shine == null)
            {
                s_Shine = Bake(InsideShine);
            }
        }

        private static Texture2D Bake(System.Func<float, float, bool> inside)
        {
            var texture = new Texture2D(k_Size, k_Size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[k_Size * k_Size];
            const float k_SampleCount = k_Samples * k_Samples;
            for (int row = 0; row < k_Size; row++)
            {
                for (int column = 0; column < k_Size; column++)
                {
                    int hits = 0;
                    for (int sampleY = 0; sampleY < k_Samples; sampleY++)
                    {
                        for (int sampleX = 0; sampleX < k_Samples; sampleX++)
                        {
                            float u = (column + (sampleX + 0.5f) / k_Samples) / k_Size;
                            // Texture rows start at the bottom; v runs top to bottom.
                            float v = 1f - (row + (sampleY + 0.5f) / k_Samples) / k_Size;
                            hits += inside(u, v) ? 1 : 0;
                        }
                    }

                    pixels[row * k_Size + column] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * hits / k_SampleCount));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static bool InsideBody(float u, float v)
        {
            const float k_CenterX = 0.5f;
            const float k_HeadY = 0.42f;
            const float k_HalfWidth = 0.34f;
            if (InEllipse(u, v, k_CenterX, k_HeadY, k_HalfWidth, k_HalfWidth))
            {
                return true;
            }

            if (InEllipse(u, v, 0.13f, 0.6f, 0.08f, 0.075f) || InEllipse(u, v, 0.87f, 0.6f, 0.08f, 0.075f))
            {
                return true;
            }

            if (Mathf.Abs(u - k_CenterX) > k_HalfWidth || v < k_HeadY)
            {
                return false;
            }

            // Three rounded flaps along the hem.
            float along = (u - (k_CenterX - k_HalfWidth)) / (k_HalfWidth * 2f);
            float hem = 0.82f + 0.1f * Mathf.Abs(Mathf.Sin(along * Mathf.PI * 3f));
            return v <= hem;
        }

        private static bool InsideFace(float u, float v)
        {
            return InEllipse(u, v, 0.39f, 0.45f, 0.055f, 0.085f)
                || InEllipse(u, v, 0.61f, 0.45f, 0.055f, 0.085f)
                || InEllipse(u, v, 0.5f, 0.6f, 0.05f, 0.032f);
        }

        private static bool InsideShine(float u, float v)
        {
            return InEllipse(u, v, 0.33f, 0.24f, 0.09f, 0.05f);
        }

        private static bool InEllipse(float u, float v, float centerX, float centerY, float radiusX, float radiusY)
        {
            float x = (u - centerX) / radiusX;
            float y = (v - centerY) / radiusY;
            return x * x + y * y <= 1f;
        }
    }
}
