using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    public static class IdleRestClipBuilder
    {
        private const string k_ControllerPath = "Assets/Art/Pals/Placeholder/PalPlaceholder.controller";
        private const string k_ClipPath = "Assets/Art/Pals/Placeholder/IdleRest.anim";

        [MenuItem("GhostPalsSort/Build Idle Rest Clip")]
        public static void Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(k_ControllerPath);
            if (controller == null)
            {
                Debug.LogError("IdleRestClipBuilder: controller not found.");
                return;
            }

            AnimationClip idle = null;
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                if (child.state.name == "Idle")
                {
                    idle = child.state.motion as AnimationClip;
                }
            }

            if (idle == null)
            {
                Debug.LogError("IdleRestClipBuilder: Idle state has no clip.");
                return;
            }

            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(k_ClipPath);
            bool isNew = clip == null;
            if (isNew)
            {
                clip = new AnimationClip();
            }

            clip.ClearCurves();
            clip.frameRate = idle.frameRate;
            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(idle))
            {
                AnimationCurve source = AnimationUtility.GetEditorCurve(idle, binding);
                float value = source.Evaluate(0f);
                var curve = new AnimationCurve(new Keyframe(0f, value), new Keyframe(1f, value));
                for (int keyIndex = 0; keyIndex < curve.length; keyIndex++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, keyIndex, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetKeyRightTangentMode(curve, keyIndex, AnimationUtility.TangentMode.Constant);
                }

                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, k_ClipPath);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("IdleRestClipBuilder: built " + k_ClipPath + " from " + idle.name + " (" + idle.length + " s, " + AnimationUtility.GetCurveBindings(idle).Length + " curves)");
        }
    }
}
