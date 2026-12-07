using UnityEditor;
using UnityEngine;

// ToonCube inspector: draws the shader's own properties (headers, toggles and all) but hides the
// ones that have no effect with the material's current settings, e.g. the Surprise block while
// Surprise is off, or the LUT fields while Base Color is on. Nothing is changed on the material.
public class ToonCubeGUI : ShaderGUI
{
    public override void OnGUI(MaterialEditor editor, MaterialProperty[] props)
    {
        var mat = (Material)editor.target;
        bool On(string name) => mat.HasProperty(name) && mat.GetFloat(name) > 0.5f;
        bool Zero(string name) => mat.HasProperty(name) && mat.GetFloat(name) <= 0f;
        bool Kw(string keyword) => mat.IsKeywordEnabled(keyword);

        bool baseColor = Kw("_BASECOLOR");
        if (baseColor) EditorGUILayout.LabelField("Color", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        foreach (var p in props)
        {
            if ((p.propertyFlags & UnityEngine.Rendering.ShaderPropertyFlags.HideInInspector) != 0) continue;
            if (!Visible(p.name)) continue;
            editor.ShaderProperty(p, p.displayName);
        }
        if (EditorGUI.EndChangeCheck())
            foreach (var t in editor.targets) ApplyGlassShellBlend((Material)t);

        EditorGUILayout.Space();
        editor.RenderQueueField();
        editor.EnableInstancingField();
        editor.DoubleSidedGIField();

        bool Visible(string n)
        {
            switch (n)
            {
                case "_Gradient": case "_LutU": case "_ID": case "_IdFromMaterial":
                    return !baseColor;
                case "_BaseColor":
                    return baseColor;
                case "_ColorTex": case "_ColorTexStrength": case "_ColorTexKeepPaint":
                case "_ColorTexDarkSaturate": case "_ColorTexDarkHueShift":
                    return On("_UseColorTex");
                case "_GlassMask": case "_GlassLighten": case "_GlassTint": case "_GlassTintStrength":
                case "_GlassLineWhiteness": case "_GlassRimStrength": case "_GlassStreakStrength":
                    return On("_UseGlass");
                case "_GlassShellAlpha": case "_GlassShellRimColor": case "_GlassShellRimWidth":
                case "_GlassShellRimSoftness": case "_GlassShellRimOpacity": case "_GlassShellLineWidth":
                case "_GlassShellLineColor": case "_GlassShellBaseColor": case "_GlassShellBaseHeight":
                case "_GlassShellInnerLineColor": case "_GlassShellInnerLineWidth": case "_GlassShellBaseLineWidth":
                case "_GlassShellSoftRimColor": case "_GlassShellSoftRimPower": case "_GlassShellSoftRimIntensity":
                case "_GlassShellStreakColor": case "_GlassShellStreakPos": case "_GlassShellStreakWidth":
                case "_GlassShellStreakIntensity": case "_GlassShellStreakMirror": case "_GlassShellSpotDir": case "_GlassShellSpotPower":
                case "_GlassShellSpotIntensity":
                case "_GlassShellArcPos": case "_GlassShellArcWidth": case "_GlassShellArcLength": case "_GlassShellArcIntensity":
                case "_GlassShellArcBend":
                    return Kw("_GLASSSHELL");
                case "_BumpMap": case "_BumpScale":
                    return Kw("_NORMALMAP");
                case "_BottomGradientHeight": case "_BottomGradientFalloff": case "_BottomGradientDarken":
                    return !Zero("_BottomGradientStrength");
                case "_LengthGradientAxis": case "_LengthGradientStart": case "_LengthGradientEnd":
                case "_LengthGradientFalloff": case "_LengthGradientUpOnly": case "_LengthGradientDarken":
                case "_LengthGradientSaturate": case "_LengthGradientHueShift":
                    return !Zero("_LengthGradientStrength");
                case "_OcclusionStrength":
                    return mat.GetTexture("_OcclusionMap") != null;
                case "_SideShadeFalloff":
                    return !Zero("_SideShadeStrength");
                case "_HighlightWhiteness": case "_HighlightYaw": case "_HighlightPitch":
                case "_HighlightThickness": case "_HighlightLength": case "_HighlightSoftness":
                    return !Zero("_HighlightStrength");
                case "_OutlineColor":
                    return On("_UseOutline") && !On("_OutlineFromColor");
                case "_OutlineTone":
                    return On("_UseOutline") && On("_OutlineFromColor") && !baseColor;
                case "_OutlineDarken":
                    return On("_UseOutline") && On("_OutlineFromColor");
                case "_OutlineInsideHalfSize":
                    return On("_UseOutline") && On("_OutlineInside");
                case "_OutlineFromColor": case "_OutlineWidth": case "_OutlineGroup": case "_OutlineInside":
                case "_OutlineSmoothNormals": case "_OutlineCull": case "_OutlineRadial": case "_OutlineDepthBias":
                    return On("_UseOutline");
                case "_QuestionTex": case "_QuestionTiling": case "_QuestionScroll": case "_QuestionIntensity":
                case "_QuestionContinuous": case "_QuestionWipe":
                    return Kw("_QUESTION_ON");
                case "_QuestionContinuousSize":
                    return Kw("_QUESTION_ON") && Kw("_QUESTION_CONTINUOUS");
                case "_QuestionWipeEdgeColor": case "_QuestionWipeEdgeWidth": case "_QuestionWipeSoftness":
                case "_QuestionWipeWave": case "_QuestionWipeWaveCount": case "_QuestionWipeWaveSpeed":
                case "_QuestionWipeAngle": case "_BoxCenter": case "_BoxExtents":
                    return Kw("_QUESTION_ON") && Kw("_QUESTION_WIPE");
                default:
                    return true;
            }
        }
    }

    // Glass Shell on: alpha blend, no depth write, Transparent queue, no shadow; off: the opaque defaults.
    public static void ApplyGlassShellBlend(Material mat)
    {
        bool glass = mat.IsKeywordEnabled("_GLASSSHELL");
        mat.SetFloat("_SrcBlend", glass ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_DstBlend", glass ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : (float)UnityEngine.Rendering.BlendMode.Zero);
        mat.SetFloat("_ZWrite", glass ? 0f : 1f);
        mat.SetOverrideTag("RenderType", glass ? "Transparent" : "");
        mat.renderQueue = glass ? (int)UnityEngine.Rendering.RenderQueue.Transparent : -1;
        mat.SetShaderPassEnabled("ShadowCaster", !glass);   // glass casts no shadow
    }
}
