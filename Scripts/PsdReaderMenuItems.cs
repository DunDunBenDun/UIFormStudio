/*
 * Copyright (c) 2023-2026 Beijing Yiqu Technology Co., Ltd.
 *
 * All Rights Reserved.
 *
 * The software and associated documentation (including but not limited to source code,
 * object code, documents, images, audio, and video files) are the intellectual property
 * of Beijing Yiqu Technology Co., Ltd.
 *
 * For commercial use or licensing inquiries, please contact:
 * Email: efunstudio@gmail.com
 * Website: https://efunstudio.cn
 */

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace UIFormStudio.Editor
{
    internal static class PsdReaderMenuItems
    {
        [MenuItem("Tools/UIForm Studio/读取器/关于独立读取器")]
        private static void ShowReaderInfo()
        {
            EditorUtility.DisplayDialog("UIForm Studio 独立读取器",
                "使用 Ntreev PSD Parser 的 MIT 许可源码和 UIForm Studio 合成器，无需原版插件激活。第三方许可随包提供。", "确定");
        }

        [MenuItem("Tools/UIForm Studio/读取器/GitHub 仓库")]
        private static void OpenRepository() => Application.OpenURL("https://github.com/DunDunBenDun/UIFormStudio");
    }
}
#endif
