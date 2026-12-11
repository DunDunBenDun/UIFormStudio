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

/*
插件获取:
https://efunstudio.cn
https://shop106471535.taobao.com
*/

#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UIFormStudio.Editor
{
    [DisallowMultipleComponent]
    [System.Reflection.Obfuscation(Feature = "renaming", Exclude = true, ApplyToMembers = false)]
    public sealed class TMPTextHelper : UIHelperBase
    {
        [System.Reflection.Obfuscation(Feature = "renaming", Exclude = true)]
        [SerializeField] PsdLayerNode text;

        internal override PsdLayerNode[] GetDependencies()
        {
            return CalculateDependencies(text);
        }

        internal override void ParseAndAttachUIElements()
        {
            if (LayerNode.ParseTextLayerInfo(out var _))
            {
                text = LayerNode;
            }
            else
            {
                if (LayerNode.IsAiAuthoritative) throw new System.InvalidOperationException("AI 声明与 Helper 输入不匹配；保留类型和素材绑定。");
                if (ParsingFromOnEnable)
                {
                    DeferTypeFallback(StudioUGUIParser.Instance.DefaultImage);
                    return;
                }
                LayerNode.SetUIType(StudioUGUIParser.Instance.DefaultImage);
            }
        }

        protected override void InitUIElements(GameObject uiRoot)
        {
            var textCom = uiRoot.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            StudioUGUIParser.SetTextStyle(text, textCom);
            StudioUGUIParser.SetTextRectTransform(text, textCom);
            StudioUGUIParser.SetTextRotation(text, textCom);
        }
    }
}
#endif
