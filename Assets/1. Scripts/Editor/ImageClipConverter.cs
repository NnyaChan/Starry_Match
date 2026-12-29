using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SpriteRenderer용으로 만든 스프라이트 애니메이션 클립을 UI Image용으로 바꾼다. 그림과 시간은 그대로 옮긴다.
/// Project 창에서 클립을 고르고 우클릭 메뉴로 실행한다. 다른 코드와 연결되어 있지 않아 필요 없으면 이 파일만 지우면 된다.
/// </summary>
public static class ImageClipConverter
{
    private const string MenuPath = "Assets/클립을 UI Image용으로 바꾸기";
    private const string SpriteProperty = "m_Sprite";

    [MenuItem(MenuPath, true)]
    private static bool CanConvert()
    {
        return Selection.GetFiltered<AnimationClip>(SelectionMode.Assets).Length > 0;
    }

    [MenuItem(MenuPath)]
    private static void ConvertSelected()
    {
        foreach (AnimationClip clip in Selection.GetFiltered<AnimationClip>(SelectionMode.Assets))
        {
            Convert(clip);
        }

        AssetDatabase.SaveAssets();
    }

    private static void Convert(AnimationClip clip)
    {
        int count = 0;
        Undo.RegisterCompleteObjectUndo(clip, "클립을 UI Image용으로 바꾸기");

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            if (binding.type != typeof(SpriteRenderer) || binding.propertyName != SpriteProperty)
            {
                continue;
            }

            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            EditorCurveBinding imageBinding = EditorCurveBinding.PPtrCurve(binding.path, typeof(Image), SpriteProperty);
            AnimationUtility.SetObjectReferenceCurve(clip, binding, null);
            AnimationUtility.SetObjectReferenceCurve(clip, imageBinding, keys);
            count += keys.Length;
        }

        if (count == 0)
        {
            Debug.LogWarning($"[클립 변환] {clip.name}: SpriteRenderer용 그림이 없어 바꾸지 않았습니다.", clip);
            return;
        }

        EditorUtility.SetDirty(clip);
        Debug.Log($"[클립 변환] {clip.name}: 그림 {count}장을 UI Image용으로 바꿨습니다.", clip);
    }
}
