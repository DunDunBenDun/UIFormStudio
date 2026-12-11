// ============================================
// PSD优化导出脚本 v3.0
// 功能：自动优化PSD文件结构，便于交付和插件解析
// 作者：sunsvip
// 更新日期：2026-11-13
// ============================================

#target photoshop

// ========== 配置选项 ==========
var CONFIG = {
    // 调试模式：true = 只处理不导出不还原，false = 完整流程（处理->导出->还原）
    DEBUG_MODE: false,
    
    // 是否跳过隐藏图层
    SKIP_HIDDEN_LAYERS: false,
    // 兼容旧版 PSDReader，将导出副本中的全部智能对象栅格化
    RASTERIZE_SMART_OBJECTS: true,
    // 导出文件名后缀
    EXPORT_SUFFIX: "_UGUI",
    // 当PSD因2GB限制保存失败时，是否自动回退导出为PSB
    AUTO_FALLBACK_TO_PSB: true
};


var GROUP_FX_MODE_KEEP_STRUCTURE = "keepStructure";
var GROUP_FX_MODE_MERGE = "merge";

var EXPORT_SETTINGS_KEY_NAME = "UIFormStudio.ExportPSD.Settings";
var EXPORT_SETTINGS_FIELD_LAST_DIR = "lastExportDir";

// <PSD2UIForm:TAG_CONFIG>
var TAG_CONFIG = {
    canonicalOrder: ["export", "main", "textBackend", "imageType", "role"],
    reuseMarkers: [
        { "id": "ref", "prefix": "ref ", "label": "ref 复用共享图片资源" },
        { "id": "refp", "prefix": "refp ", "label": "refp 复用共享预制体" }
    ],
    familyLabels: {
        "export": "导出标签",
        "main": "结构标签",
        "textBackend": "文本后端",
        "imageType": "Image Type",
        "role": "角色标签"
    },
    families: {
        "export": [
            { "id": "img", "suffix": ".img", "label": "Image 图片" }
        ],
        "main": [
            { "id": "rimg", "suffix": ".rimg", "label": "RawImage 原始贴图" },
            { "id": "txt", "suffix": ".txt", "label": "Text 文本" },
            { "id": "msk", "suffix": ".msk", "label": "Mask 遮罩" },
            { "id": "col", "suffix": ".col", "label": "FillColor 纯色矩形" },
            { "id": "bt", "suffix": ".bt", "label": "Button 按钮" },
            { "id": "dpd", "suffix": ".dpd", "label": "Dropdown 下拉框" },
            { "id": "ipt", "suffix": ".ipt", "label": "InputField 输入框" },
            { "id": "tg", "suffix": ".tg", "label": "Toggle 勾选/单选框" },
            { "id": "panel", "suffix": ".panel", "label": "Panel 普通容器" },
            { "id": "tgg", "suffix": ".tgg", "label": "ToggleGroup 单选组容器" },
            { "id": "sld", "suffix": ".sld", "label": "Slider 滑动条/进度条" },
            { "id": "sv", "suffix": ".sv", "label": "ScrollView 滚动视图/列表" }
        ],
        "textBackend": [
            { "id": "tmp", "suffix": ".tmp", "label": "TMP文本后端" },
            { "id": "ugui", "suffix": ".ugui", "label": "原生文本后端" }
        ],
        "imageType": [
            { "id": "simple", "suffix": ".simple", "label": "普通" },
            { "id": "sliced", "suffix": ".sliced", "label": "九宫格" },
            { "id": "tiled", "suffix": ".tiled", "label": "平铺" },
            { "id": "filled", "suffix": ".filled", "label": "填充" }
        ],
        "role": [
            { "id": "bg", "suffix": ".bg", "label": "Background 控件背景" },
            { "id": "onover", "suffix": ".onover", "label": "Button_Highlight 按钮高亮图" },
            { "id": "press", "suffix": ".press", "label": "Button_Press 按钮按下图" },
            { "id": "select", "suffix": ".select", "label": "Button_Select 按钮选中图" },
            { "id": "disable", "suffix": ".disable", "label": "Button_Disable 按钮禁用图" },
            { "id": "bttxt", "suffix": ".bttxt", "label": "Button_Text 按钮文字" },
            { "id": "dpdlb", "suffix": ".dpdlb", "label": "Dropdown_Label 下拉框显示文字" },
            { "id": "dpdicon", "suffix": ".dpdicon", "label": "Dropdown_Arrow 下拉框箭头" },
            { "id": "placeholder", "suffix": ".placeholder", "label": "InputField_Placeholder 输入框占位文本" },
            { "id": "ipttxt", "suffix": ".ipttxt", "label": "InputField_Text 输入框内容文本" },
            { "id": "mark", "suffix": ".mark", "label": "Toggle_Checkmark 勾选标记" },
            { "id": "tglb", "suffix": ".tglb", "label": "Toggle_Label 勾选框文字" },
            { "id": "fill", "suffix": ".fill", "label": "Slider_Fill 滑动条填充" },
            { "id": "handle", "suffix": ".handle", "label": "Slider_Handle 滑动条手柄" },
            { "id": "vpt", "suffix": ".vpt", "label": "ScrollView_Viewport 滚动视图视口" },
            { "id": "hbarbg", "suffix": ".hbarbg", "label": "ScrollView_HorizontalBarBG 水平滚动条背景" },
            { "id": "hbar", "suffix": ".hbar", "label": "ScrollView_HorizontalBar 水平滚动条滑块" },
            { "id": "vbarbg", "suffix": ".vbarbg", "label": "ScrollView_VerticalBarBG 垂直滚动条背景" },
            { "id": "vbar", "suffix": ".vbar", "label": "ScrollView_VerticalBar 垂直滚动条滑块" }
        ]
    },
    rasterizeAsImage: {
        "main": {
            "rimg": true
        },
        "export": {
            "img": true
        },
        "role": {
            "bg": true,
            "disable": true,
            "dpdicon": true,
            "fill": true,
            "handle": true,
            "hbar": true,
            "hbarbg": true,
            "mark": true,
            "onover": true,
            "press": true,
            "select": true,
            "vbar": true,
            "vbarbg": true
        }
    },
    aliasMap: {
        "arrow": {"role": "dpdicon" },
        "background": {"role": "bg" },
        "bg": {"role": "bg" },
        "bt": {"main": "bt" },
        "btlabel": {"role": "bttxt" },
        "btlb": {"role": "bttxt" },
        "btn": {"main": "bt" },
        "bttext": {"role": "bttxt" },
        "bttxt": {"role": "bttxt" },
        "button": {"main": "bt" },
        "buttonlabel": {"role": "bttxt" },
        "buttontext": {"role": "bttxt" },
        "checkbox": {"main": "tg" },
        "click": {"role": "press" },
        "col": {"main": "col" },
        "color": {"main": "col" },
        "disable": {"role": "disable" },
        "dpd": {"main": "dpd" },
        "dpdarrow": {"role": "dpdicon" },
        "dpdicon": {"role": "dpdicon" },
        "dpdlabel": {"role": "dpdlb" },
        "dpdlb": {"role": "dpdlb" },
        "dpdtext": {"role": "dpdlb" },
        "dpdtxt": {"role": "dpdlb" },
        "dropdown": {"main": "dpd" },
        "dropdownarrow": {"role": "dpdicon" },
        "dropdownlabel": {"role": "dpdlb" },
        "dropdownlb": {"role": "dpdlb" },
        "dropdowntext": {"role": "dpdlb" },
        "dropdowntxt": {"role": "dpdlb" },
        "fill": {"role": "fill" },
        "fillcolor": {"main": "col" },
        "filled": {"imageType": "filled" },
        "focus": {"role": "select" },
        "forbid": {"role": "disable" },
        "handle": {"role": "handle" },
        "hbar": {"role": "hbar" },
        "hbarbackground": {"role": "hbarbg" },
        "hbarbg": {"role": "hbarbg" },
        "hbarpanel": {"role": "hbarbg" },
        "highlight": {"role": "onover" },
        "image": {"export": "img" },
        "img": {"export": "img" },
        "input": {"main": "ipt" },
        "inputbox": {"main": "ipt" },
        "inputfield": {"main": "ipt" },
        "inputlabel": {"role": "ipttxt" },
        "inputtext": {"role": "ipttxt" },
        "inputtips": {"role": "placeholder" },
        "ipt": {"main": "ipt" },
        "iptlabel": {"role": "ipttxt" },
        "iptlb": {"role": "ipttxt" },
        "ipttext": {"role": "ipttxt" },
        "ipttips": {"role": "placeholder" },
        "ipttxt": {"role": "ipttxt" },
        "label": {"main": "txt" },
        "light": {"role": "onover" },
        "listview": {"main": "sv" },
        "listviewport": {"role": "vpt" },
        "lst": {"main": "sv" },
        "lsthbar": {"role": "hbar" },
        "lstmask": {"role": "vpt" },
        "lstvbar": {"role": "vbar" },
        "mark": {"role": "mark" },
        "mask": {"main": "msk" },
        "msk": {"main": "msk" },
        "onover": {"role": "onover" },
        "panel": {"main": "panel" },
        "placeholder": {"role": "placeholder" },
        "press": {"role": "press" },
        "radiogroup": {"main": "tgg" },
        "rawimage": {"main": "rimg" },
        "rawimg": {"main": "rimg" },
        "rimg": {"main": "rimg" },
        "scrollview": {"main": "sv" },
        "scrollviewport": {"role": "vpt" },
        "select": {"role": "select" },
        "simple": {"imageType": "simple" },
        "sld": {"main": "sld" },
        "sldfill": {"role": "fill" },
        "sldhandle": {"role": "handle" },
        "sliced": {"imageType": "sliced" },
        "slider": {"main": "sld" },
        "sliderfill": {"role": "fill" },
        "sliderhandle": {"role": "handle" },
        "sv": {"main": "sv" },
        "svhbar": {"role": "hbar" },
        "svmask": {"role": "vpt" },
        "svvbar": {"role": "vbar" },
        "tex": {"main": "rimg" },
        "text": {"main": "txt" },
        "tg": {"main": "tg" },
        "tgg": {"main": "tgg" },
        "tglb": {"role": "tglb" },
        "tgmark": {"role": "mark" },
        "tgtxt": {"role": "tglb" },
        "tiled": {"imageType": "tiled" },
        "tips": {"role": "placeholder" },
        "tmp": {"textBackend": "tmp" },
        "tmpbt": {"main": "bt", "textBackend": "tmp" },
        "tmpbtn": {"main": "bt", "textBackend": "tmp" },
        "tmpbutton": {"main": "bt", "textBackend": "tmp" },
        "tmpcheckbox": {"main": "tg", "textBackend": "tmp" },
        "tmpdpd": {"main": "dpd", "textBackend": "tmp" },
        "tmpdropdown": {"main": "dpd", "textBackend": "tmp" },
        "tmpinput": {"main": "ipt", "textBackend": "tmp" },
        "tmpinputbox": {"main": "ipt", "textBackend": "tmp" },
        "tmpinputfield": {"main": "ipt", "textBackend": "tmp" },
        "tmpipt": {"main": "ipt", "textBackend": "tmp" },
        "tmplabel": {"main": "txt", "textBackend": "tmp" },
        "tmptext": {"main": "txt", "textBackend": "tmp" },
        "tmptg": {"main": "tg", "textBackend": "tmp" },
        "tmptoggle": {"main": "tg", "textBackend": "tmp" },
        "tmptxt": {"main": "txt", "textBackend": "tmp" },
        "toggle": {"main": "tg" },
        "togglegroup": {"main": "tgg" },
        "togglelabel": {"role": "tglb" },
        "togglemark": {"role": "mark" },
        "toggletext": {"role": "tglb" },
        "touch": {"role": "press" },
        "txt": {"main": "txt" },
        "ugui": {"textBackend": "ugui" },
        "vbar": {"role": "vbar" },
        "vbarbackground": {"role": "vbarbg" },
        "vbarbg": {"role": "vbarbg" },
        "vbarpanel": {"role": "vbarbg" },
        "viewport": {"role": "vpt" },
        "vpt": {"role": "vpt" }
    }
};
// </PSD2UIForm:TAG_CONFIG>

// <PSD2UIForm:TAG_CORE>
// Shared ES3 implementation embedded into each standalone Photoshop script.
function PSD2UIFormTagCore(config) {
    var families = {}, aliases = {}, familyOrder = ["main", "textBackend", "imageType", "role"];
    var own = Object.prototype.hasOwnProperty;
    function contains(object, key) { return object && own.call(object, key); }
    function trim(value) { return String(value || "").replace(/^\s+|\s+$/g, ""); }
    function copy(value) {
        var result = {};
        for (var key in value) if (contains(value, key)) result[key] = value[key];
        return result;
    }
    for (var family in config.families) {
        if (!contains(config.families, family)) continue;
        var destination = family === "export" ? "main" : family;
        if (!families[destination]) families[destination] = [];
        for (var itemIndex = 0; itemIndex < config.families[family].length; itemIndex++) {
            families[destination].push(config.families[family][itemIndex]);
        }
    }
    for (var alias in config.aliasMap) {
        if (!contains(config.aliasMap, alias)) continue;
        var mapping = copy(config.aliasMap[alias]);
        if (mapping.export) { mapping.main = mapping.export; delete mapping.export; }
        // Accept the pre-v3 generated configuration when a script is run before deployment.
        if (mapping.main && mapping.textBackend) {
            mapping.impliedTextBackend = mapping.textBackend;
            delete mapping.textBackend;
        }
        aliases["$" + alias.toLowerCase()] = mapping;
    }
    function resolve(tokens) {
        var winners = {};
        for (var i = 0; i < tokens.length; i++) {
            var mapping = tokens[i].mapping;
            if (mapping.main) {
                winners.main = mapping.main;
                winners.impliedTextBackend = mapping.impliedTextBackend || null;
            }
            for (var key in mapping) {
                if (contains(mapping, key) && key !== "main" && key !== "impliedTextBackend")
                    winners[key] = mapping[key];
            }
        }
        return winners;
    }
    function parseLayerName(name) {
        var rawName = String(name || ""), working = trim(rawName), prefix = "";
        var prefixMatch = /^(refp|ref)\s+/i.exec(working);
        if (prefixMatch) {
            prefix = prefixMatch[1].toLowerCase() + " ";
            working = trim(working.substring(prefixMatch[0].length));
        }
        var tokens = [];
        while (working.length) {
            var dot = working.lastIndexOf(".");
            if (dot < 0 || dot === working.length - 1) break;
            var token = working.substring(dot + 1);
            var key = "$" + token.toLowerCase();
            if (!contains(aliases, key)) break;
            tokens.unshift({ token: token, mapping: aliases[key] });
            working = working.substring(0, dot).replace(/\s+$/g, "");
        }
        return { rawName: rawName, prefix: prefix, baseName: working, orderedTags: tokens, winners: resolve(tokens) };
    }
    function compose(parsed, tokens) {
        var name = parsed.prefix + parsed.baseName;
        for (var i = 0; i < tokens.length; i++) name += "." + tokens[i].token;
        return name;
    }
    function findItem(family, id) {
        var items = families[family] || [];
        for (var i = 0; i < items.length; i++) if (items[i].id === id) return items[i];
        return null;
    }
    function applyFamilySelection(name, family, id) {
        if (family === "export") family = "main";
        var parsed = parseLayerName(name), remaining = [];
        for (var i = 0; i < parsed.orderedTags.length; i++) {
            var token = parsed.orderedTags[i];
            if (!contains(token.mapping, family)) remaining.push(token);
        }
        if (id) {
            var item = findItem(family, id);
            if (!item) throw new Error("未找到标签 " + id);
            remaining.push({ token: item.suffix.substring(1) });
        }
        return compose(parsed, remaining);
    }
    function getAlias(token) {
        var key = "$" + String(token).replace(/^\./, "").toLowerCase();
        return contains(aliases, key) ? copy(aliases[key]) : null;
    }
    function applyAliasSelection(name, token) {
        token = String(token).replace(/^\./, "").toLowerCase();
        var mapping = getAlias(token);
        if (!mapping) throw new Error("未找到标签 " + token);
        var parsed = parseLayerName(name), remaining = [];
        for (var i = 0; i < parsed.orderedTags.length; i++) {
            var current = parsed.orderedTags[i], replace = false;
            for (var family in mapping) {
                if (contains(mapping, family) && family !== "impliedTextBackend" && contains(current.mapping, family)) replace = true;
            }
            if (!replace) remaining.push(current);
        }
        remaining.push({ token: token });
        return compose(parsed, remaining);
    }
    function applyReusePrefix(name, prefix) {
        var parsed = parseLayerName(name);
        parsed.prefix = prefix || "";
        return compose(parsed, parsed.orderedTags);
    }
    function applyReuseTarget(name, prefix, path) {
        var parsed = parseLayerName(name);
        var relative = trim(path).replace(/\\/g, "/");
        if (!relative || /^(?:\/|[a-z]:)/i.test(relative) || /(^|\/)\.\.(\/|$)/.test(relative))
            throw new Error("复用资源必须使用目录内的相对路径。");
        parsed.prefix = prefix || "";
        parsed.baseName = relative;
        return compose(parsed, parsed.orderedTags);
    }
    function removeLastTag(name) {
        var parsed = parseLayerName(name);
        if (!parsed.orderedTags.length) return name;
        parsed.orderedTags.pop();
        return compose(parsed, parsed.orderedTags);
    }
    function removeAllTags(name) {
        var parsed = parseLayerName(name);
        return parsed.prefix + parsed.baseName;
    }
    function getDisplayTags(parsed) {
        var result = [];
        for (var i = 0; i < familyOrder.length; i++) {
            var family = familyOrder[i], id = parsed.winners[family];
            if (family === "textBackend" && !id) id = parsed.winners.impliedTextBackend;
            var item = findItem(family, id);
            if (item) result.push(item.suffix);
        }
        return result;
    }
    function isRasterizeAsImage(name) {
        var parsed = parseLayerName(name);
        if (parsed.prefix === "refp ") return false;
        var winners = parsed.winners, lookup = config.rasterizeAsImage || {};
        if (winners.role) return !!(lookup.role && contains(lookup.role, winners.role));
        return !!((lookup.main && contains(lookup.main, winners.main)) ||
            (lookup.export && contains(lookup.export, winners.main)));
    }
    function getSearchText(family, item) {
        var result = item.label + " " + item.id + " " + item.suffix;
        for (var key in aliases) {
            if (contains(aliases, key) && aliases[key][family] === item.id) result += " " + key.substring(1);
        }
        return result.toLowerCase();
    }
    return {
        parseLayerName: parseLayerName,
        applyFamilySelection: applyFamilySelection,
        applyAliasSelection: applyAliasSelection,
        getAlias: getAlias,
        applyReusePrefix: applyReusePrefix,
        applyReuseTarget: applyReuseTarget,
        removeLastTag: removeLastTag,
        removeAllTags: removeAllTags,
        getDisplayTags: getDisplayTags,
        getFamilyItems: function(family) { return families[family === "export" ? "main" : family] || []; },
        getReuseMarkers: function() { return config.reuseMarkers || []; },
        getSearchText: getSearchText,
        isRasterizeAsImage: isRasterizeAsImage
    };
}
// </PSD2UIForm:TAG_CORE>

// =============================

var layerTagHelpers = PSD2UIFormTagCore(TAG_CONFIG);

// 检查是否有打开的文档
if (app.documents.length === 0) {
    alert("请先打开一个PSD文件！");
} else {
    processAndExport();
}

function parseLayerTagState(layerName) { return layerTagHelpers.parseLayerName(layerName); }
function hasExplicitRasterizeAsImageTag(layerName) { return layerTagHelpers.isRasterizeAsImage(layerName); }

/**
 * 检查图层是否包含需要栅格化/合并的特性
 * 只检测必须栅格化才能保持效果的特性：图层特效、蒙版
 * @param {Layer} layer - 要检查的图层
 * @returns {Boolean} - 是否需要栅格化
 */
function hasLayerEffect(layer, stylesOnly, descriptor) {
    try {
        var desc = descriptor || getLayerDescriptor(layer);

        function getBooleanIfPresent(targetDesc, keyID) {
            try {
                if (targetDesc.hasKey(keyID)) {
                    return targetDesc.getBoolean(keyID);
                }
            } catch (ignored) {}
            return null;
        }

        function getFirstBoolean(targetDesc, keyIDs) {
            for (var idx = 0; idx < keyIDs.length; idx++) {
                var value = getBooleanIfPresent(targetDesc, keyIDs[idx]);
                if (value !== null) {
                    return value;
                }
            }
            return null;
        }

        function isEffectEntryEnabled(effectDesc) {
            var enabled = getFirstBoolean(effectDesc, [
                app.charIDToTypeID('enab'),
                app.stringIDToTypeID('enabled')
            ]);

            if (enabled !== null) {
                return enabled;
            }

            // 某些旧版 PS 的单个特效对象不返回 enabled，
            // 此时交给外层总开关判断，不在这里误判为关闭。
            return true;
        }

        function hasEnabledLayerStyles(layerDesc) {
            var keyLayerEffects = app.charIDToTypeID('Lefx');
            if (!layerDesc.hasKey(keyLayerEffects)) {
                return false;
            }

            var keyLayerFXVisible = app.stringIDToTypeID('layerFXVisible');
            var layerFXVisible = getBooleanIfPresent(layerDesc, keyLayerFXVisible);
            if (layerFXVisible === false) {
                return false;
            }

            var effectsDesc = layerDesc.getObjectValue(keyLayerEffects);

            var effectsRootEnabled = getFirstBoolean(effectsDesc, [
                app.charIDToTypeID('enab'),
                app.stringIDToTypeID('enabled')
            ]);
            if (effectsRootEnabled === false) {
                return false;
            }
            
            // 包括 dropShadowMulti、frameFXMulti 等可重复添加的样式列表。
            for (var i = 0; i < effectsDesc.count; i++) {
                var effectID = effectsDesc.getKey(i);
                if (effectsDesc.hasKey(effectID)) {
                    try {
                        var effectValueType = effectsDesc.getType(effectID);

                        if (effectValueType === DescValueType.OBJECTTYPE) {
                            if (isEffectEntryEnabled(effectsDesc.getObjectValue(effectID))) {
                                return true;
                            }
                        } else if (effectValueType === DescValueType.LISTTYPE) {
                            var effectList = effectsDesc.getList(effectID);
                            for (var listIndex = 0; listIndex < effectList.count; listIndex++) {
                                try {
                                    if (effectList.getType(listIndex) === DescValueType.OBJECTTYPE &&
                                        isEffectEntryEnabled(effectList.getObjectValue(listIndex))) {
                                        return true;
                                    }
                                } catch (ignoredListItem) {}
                            }
                        }
                    } catch (ignoredEffectType) {
                        try {
                            if (isEffectEntryEnabled(effectsDesc.getObjectValue(effectID))) {
                                return true;
                            }
                        } catch (ignoredEffectObject) {}
                    }
                }
            }

            return false;
        }
        
        // ===== 1. 检查图层特效 (Layer Effects/Styles) =====
        if (hasEnabledLayerStyles(desc)) {
            return true;
        }
        if (stylesOnly) {
            return false;
        }
        
        // ===== 2. 检查图层蒙版 (Layer Mask) =====
        // 旧版 PS 中 LayerSet 的 UsrM 兼容性不稳定，优先使用显式的 has/enabled 组合判断。
        var hasUserMask = getBooleanIfPresent(desc, app.stringIDToTypeID('hasUserMask'));
        var userMaskEnabled = getFirstBoolean(desc, [
            app.stringIDToTypeID('userMaskEnabled'),
            app.charIDToTypeID('UsrM')
        ]);
        if (hasUserMask === true && userMaskEnabled !== false) {
            return true;
        }
        if (hasUserMask === null && userMaskEnabled === true) {
            // 兼容更老的描述符：没有 hasUserMask 时才退回使用 UsrM。
            return true;
        }
        
        // ===== 3. 检查矢量蒙版 (Vector Mask) =====
        var hasVectorMask = getBooleanIfPresent(desc, app.stringIDToTypeID('hasVectorMask'));
        var keyVectorMaskEnabled = app.stringIDToTypeID('vectorMaskEnabled');
        var vectorMaskEnabled = getBooleanIfPresent(desc, keyVectorMaskEnabled);
        if (hasVectorMask === true && vectorMaskEnabled !== false) {
            return true;
        }
        if (hasVectorMask === null && vectorMaskEnabled === true) {
            // 兼容缺少 hasVectorMask 字段的旧描述符。
            return true;
        }

        return false;
    } catch(e) { throw new Error("无法读取图层效果 [" + layer.name + "]。" + e.message); }
}

function hasEnabledMask(descriptor, kind) {
    var hasKey = stringIDToTypeID(kind === "user" ? "hasUserMask" : "hasVectorMask");
    var enabledKey = stringIDToTypeID(kind === "user" ? "userMaskEnabled" : "vectorMaskEnabled");
    return descriptor.hasKey(hasKey) && descriptor.getBoolean(hasKey) &&
        (!descriptor.hasKey(enabledKey) || descriptor.getBoolean(enabledKey));
}

function isAdjustmentLayer(layer) {
    if (layer.typename !== "ArtLayer") return false;
    var kind = layer.kind;
    if (kind === LayerKind.NORMAL || kind === LayerKind.TEXT || kind === LayerKind.SMARTOBJECT ||
        kind === LayerKind.SOLIDFILL || kind === LayerKind.GRADIENTFILL || kind === LayerKind.PATTERNFILL) return false;
    var descriptor = getLayerDescriptor(layer), key = stringIDToTypeID("layerKind");
    return descriptor.hasKey(key) && descriptor.getInteger(key) === 2;
}

function hasEmptyPixelBounds(layer) {
    if (layer.typename !== "ArtLayer" || layer.kind !== LayerKind.NORMAL) return false;
    var bounds = layer.bounds;
    return bounds[2].as("px") <= bounds[0].as("px") || bounds[3].as("px") <= bounds[1].as("px");
}

// 调整图层自身没有像素。穿透组中的调整仍可能作用于组外的下方内容。
function hasAdjustmentContentBelow(layer) {
    var parent = layer.parent, siblings = parent.layers, found = false;
    if (layer.grouped) {
        for (var clippedIndex = 0; clippedIndex < siblings.length; clippedIndex++) {
            var base = siblings[clippedIndex];
            if (base.id === layer.id) { found = true; continue; }
            if (found && !base.grouped) return hasPixelContent([base]);
        }
        return false;
    }
    for (var i = 0; i < siblings.length; i++) {
        var sibling = siblings[i];
        if (sibling.id === layer.id) { found = true; continue; }
        if (!found || isAdjustmentLayer(sibling)) continue;
        if (sibling.typename === "LayerSet") {
            if (hasPixelContent(sibling.layers)) return true;
        } else if (!hasEmptyPixelBounds(sibling)) return true;
    }
    return !layer.grouped && parent.typename === "LayerSet" && parent.blendMode === BlendMode.PASSTHROUGH
        && hasAdjustmentContentBelow(parent);
}

function hasPixelContent(layers) {
    for (var i = 0; i < layers.length; i++) {
        var layer = layers[i];
        if (isAdjustmentLayer(layer)) continue;
        if (layer.typename === "LayerSet") {
            if (hasPixelContent(layer.layers)) return true;
        } else if (!hasEmptyPixelBounds(layer)) return true;
    }
    return false;
}

function hasClippedLayersAbove(layer) {
    var siblings = layer.parent.layers;
    for (var i = 1; i < siblings.length; i++) {
        if (siblings[i].id === layer.id) return !!siblings[i - 1].grouped;
    }
    return false;
}

function isClippingMask(layer) {
    if (layer.typename === "ArtLayer") return layer.grouped;
    var descriptor = getLayerDescriptor(layer), key = stringIDToTypeID("group");
    return descriptor.hasKey(key) && descriptor.getBoolean(key);
}

function mergeClippingMaskDown(chain) {
    var doc = app.activeDocument, base = chain[chain.length - 1], name = base.name;
    function mergeUnlocked(index) {
        if (index < chain.length) {
            return withEditableLayer(chain[index], function() { return mergeUnlocked(index + 1); });
        }
        // Photoshop 合并命令需要可承载像素的底层。组与填充/文字先转为图片。
        doc.activeLayer = base;
        if (base.typename === "LayerSet") {
            rasterizeGroup(base);
            base = doc.activeLayer;
        } else if (base.kind !== LayerKind.NORMAL) {
            base.rasterize(RasterizeType.ENTIRELAYER);
            base = doc.activeLayer;
        }
        var sourceIds = [];
        for (var i = 0; i < chain.length - 1; i++) {
            // 栅格化组可能释放上方剪贴标记，合成前恢复这条链的关系。
            if (chain[i].typename === "ArtLayer" && !isClippingMask(chain[i])) chain[i].grouped = true;
            sourceIds.push(chain[i].id);
        }
        // 单选基底时 Mrg2 对应 Photoshop 的“合并剪贴蒙版”。
        var parent = base.parent;
        var selection = new ActionDescriptor(), reference = new ActionReference();
        reference.putIdentifier(charIDToTypeID("Lyr "), base.id);
        selection.putReference(charIDToTypeID("null"), reference);
        selection.putBoolean(charIDToTypeID("MkVs"), false);
        executeAction(charIDToTypeID("slct"), selection, DialogModes.NO);
        var desc = new ActionDescriptor(), target = new ActionReference();
        target.putEnumerated(charIDToTypeID("Lyr "), charIDToTypeID("Ordn"), charIDToTypeID("Trgt"));
        desc.putReference(charIDToTypeID("null"), target);
        executeAction(charIDToTypeID("Mrg2"), desc, DialogModes.NO);
        var siblings = parent.layers;
        for (var remaining = 0; remaining < siblings.length; remaining++) {
            for (var source = 0; source < sourceIds.length; source++) {
                if (siblings[remaining].id === sourceIds[source]) throw new Error("剪贴链未完整合并。");
            }
        }
        doc.activeLayer.name = name;
    }
    return mergeUnlocked(0);
}

// 栅格化图层（包含特效）
function rasterizeLayerWithEffects(layer) {
    app.activeDocument.activeLayer = layer;
    if (layer.kind !== LayerKind.NORMAL) {
        layer.rasterize(RasterizeType.ENTIRELAYER);
        layer = app.activeDocument.activeLayer;
    }
    var effects = getLayerDescriptor(layer);
    if (hasLayerEffect(layer, true, effects)) {
        var desc = new ActionDescriptor(), ref = new ActionReference();
        ref.putIdentifier(charIDToTypeID('Lyr '), layer.id);
        desc.putReference(charIDToTypeID('null'), ref);
        desc.putEnumerated(stringIDToTypeID('what'), stringIDToTypeID('rasterizeItem'), stringIDToTypeID('layerStyle'));
        executeAction(stringIDToTypeID('rasterizeLayer'), desc, DialogModes.NO);
        layer = app.activeDocument.activeLayer;
        effects = getLayerDescriptor(layer);
    }
    // 栅格化样式会保留蒙版，必须继续烘焙矢量蒙版和像素蒙版。
    if (hasEnabledMask(effects, "vector")) {
        layer.rasterize(RasterizeType.LAYERCLIPPINGPATH);
        layer = app.activeDocument.activeLayer;
        effects = getLayerDescriptor(layer);
    }
    if (hasEnabledMask(effects, "user")) {
        var apply = new ActionDescriptor(), mask = new ActionReference();
        mask.putEnumerated(charIDToTypeID("Chnl"), charIDToTypeID("Chnl"), charIDToTypeID("Msk "));
        apply.putReference(charIDToTypeID("null"), mask);
        apply.putBoolean(charIDToTypeID("Aply"), true);
        executeAction(charIDToTypeID("Dlt "), apply, DialogModes.NO);
        layer = app.activeDocument.activeLayer;
        effects = getLayerDescriptor(layer);
    }
    if (hasLayerEffect(layer, false, effects)) throw new Error("栅格化后仍存在未烘焙的样式或蒙版。");
    return true;
}

// 栅格化组（合并组）
function rasterizeGroup(group) {
    var originalName = group.name;
    var merged = group.merge();
    if (!merged) throw new Error("Photoshop 未返回合并后的图片图层。");
    merged.name = originalName;
    return true;
}

// 旧版 PSDReader 会读取隐藏图层的 SoLd/Enmr，因此兼容处理遍历全部图层。
function rasterizeSmartObjectsForLegacy(layers, statusCallback) {
    var count = 0;
    for (var i = layers.length - 1; i >= 0; i--) {
        var layer = layers[i];
        var isGroup = layer.typename === "LayerSet";
        if (!isGroup && (layer.typename !== "ArtLayer" || layer.kind !== LayerKind.SMARTOBJECT)) {
            continue;
        }

        var layerName = layer.name;
        try {
            withEditableLayer(layer, function() {
                if (isGroup) {
                    count += rasterizeSmartObjectsForLegacy(layer.layers, statusCallback);
                } else {
                    if (statusCallback) statusCallback("栅格化智能对象 " + layerName);
                    rasterizeLayerWithEffects(layer);
                    if (app.activeDocument.activeLayer.kind === LayerKind.SMARTOBJECT) {
                        throw new Error("Photoshop 栅格化后仍返回智能对象。");
                    }
                    count++;
                }
            });
        } catch (error) {
            // 交给导出入口清理副本，避免保存仍含旧解析器无法读取的智能对象的文件。
            throw new Error("智能对象兼容处理失败 [" + layerName + "]。\n" + error.message);
        }
    }
    return count;
}

function captureLayerSelection(doc) {
    var ids = [], ref = new ActionReference();
    try {
        ref.putProperty(charIDToTypeID("Prpr"), stringIDToTypeID("targetLayersIDs"));
        ref.putEnumerated(charIDToTypeID("Dcmn"), charIDToTypeID("Ordn"), charIDToTypeID("Trgt"));
        var list = executeActionGet(ref).getList(stringIDToTypeID("targetLayersIDs"));
        for (var i = 0; i < list.count; i++) ids.push(list.getReference(i).getIdentifier());
    } catch (ignored) { try { ids.push(doc.activeLayer.id); } catch (noLayer) {} }
    return ids;
}

function restoreLayerSelection(doc, ids) {
    app.activeDocument = doc;
    var restored = 0;
    for (var i = 0; i < ids.length; i++) {
        try {
            var desc = new ActionDescriptor(), ref = new ActionReference();
            ref.putIdentifier(charIDToTypeID("Lyr "), ids[i]);
            desc.putReference(charIDToTypeID("null"), ref);
            desc.putBoolean(charIDToTypeID("MkVs"), false);
            if (restored) desc.putEnumerated(stringIDToTypeID("selectionModifier"), stringIDToTypeID("selectionModifierType"), stringIDToTypeID("addToSelection"));
            executeAction(charIDToTypeID("slct"), desc, DialogModes.NO);
            restored++;
        } catch (missingSelection) {}
    }
}

function withEditableLayer(layer, operation) {
    var locks = [], current = layer;
    try {
        while (current && current.typename !== "Document") {
            var state = { layer: current, values: {} };
            var keys = current.typename === "LayerSet" ? ["allLocked"] : ["allLocked", "pixelsLocked", "positionLocked", "transparentPixelsLocked"];
            for (var i = 0; i < keys.length; i++) {
                try { state.values[keys[i]] = current[keys[i]]; } catch (unsupportedLock) {}
            }
            locks.push(state);
            current = current.parent;
        }
        for (var j = locks.length - 1; j >= 0; j--) {
            for (var key in locks[j].values) if (locks[j].values.hasOwnProperty(key) && locks[j].values[key]) locks[j].layer[key] = false;
        }
        return operation();
    } finally {
        for (var k = 0; k < locks.length; k++) {
            // allLocked is restored last so individual lock writes remain possible.
            for (var name in locks[k].values) {
                if (locks[k].values.hasOwnProperty(name) && name !== "allLocked" && locks[k].values[name]) {
                    try { locks[k].layer[name] = true; } catch (replacedLayer) {}
                }
            }
            try { if (locks[k].values.allLocked) locks[k].layer.allLocked = true; } catch (removedGroup) {}
        }
    }
}

function readSmartObjectSource(layer) {
    var descriptor = getLayerDescriptor(layer);
    var object = descriptor.getObjectValue(stringIDToTypeID("smartObject"));
    var reference = object.getString(stringIDToTypeID("fileReference"));
    var linked = object.hasKey(stringIDToTypeID("linked")) && object.getBoolean(stringIDToTypeID("linked"));
    var externalPath = "";
    if (linked && object.hasKey(stringIDToTypeID("link"))) {
        try { externalPath = object.getPath(stringIDToTypeID("link")).fsName; } catch (cloudLink) {}
    }
    var contentId = "", hasFilters = descriptor.hasKey(stringIDToTypeID("filterFX"));
    if (descriptor.hasKey(stringIDToTypeID("smartObjectMore"))) {
        var more = descriptor.getObjectValue(stringIDToTypeID("smartObjectMore"));
        hasFilters = hasFilters || more.hasKey(stringIDToTypeID("filterFX")) || more.hasKey(stringIDToTypeID("filterFXList"));
        var idKey = stringIDToTypeID("ID");
        if (more.hasKey(idKey)) {
            try { contentId = more.getString(idKey); } catch (integerId) { contentId = String(more.getInteger(idKey)); }
        }
    }
    return { reference: reference, linked: linked, externalPath: externalPath, contentId: contentId, hasFilters: hasFilters };
}

function processLayers(layers, statusCallback, options) {
    options = options || buildDefaultExportOptions(app.activeDocument, []);
    var stats = createEmptyStats();
    var ownerDocument = app.activeDocument;
    var selectedLayers = captureLayerSelection(ownerDocument);
    var originalDialogs = app.displayDialogs;
    var initialDocuments = {}, completed = {}, active = {};
    for (var d = 0; d < app.documents.length; d++) initialDocuments["$" + app.documents[d].id] = true;

    function processSmartObject(layer, path) {
        var parentDoc = app.activeDocument;
        var source = readSmartObjectSource(layer);
        if (source.hasFilters) stats.smartFiltersRetained++;
        if (source.hasFilters || hasLayerEffect(layer)) {
            stats.errors.push("保留智能对象上的滤镜、样式或蒙版 [" + path + "]。完整烘焙这些效果可选择“智能对象转为图片”。");
        }
        var cycleKey = "$" + (source.externalPath || (parentDoc.id + ":" + (source.contentId || layer.id)));
        if (active[cycleKey]) throw new Error("检测到智能对象循环引用。");
        var parentSelection = captureLayerSelection(parentDoc);
        var parentHistory = parentDoc.activeHistoryState;
        var childDoc = null, ownedChild = false;
        active[cycleKey] = true;
        try {
            app.activeDocument.activeLayer = layer;
            if (source.linked) {
                executeAction(stringIDToTypeID("placedLayerConvertToEmbedded"), undefined, DialogModes.NO);
                layer = parentDoc.activeLayer;
                source = readSmartObjectSource(layer);
                if (source.linked) throw new Error("外链转换为嵌入内容失败。");
            }
            if (!/\.(psd|psb)$/i.test(source.reference)) {
                stats.skipped++;
                stats.errors.push("智能对象按合成图片保留 [" + path + "]，内容格式 " + source.reference);
                return;
            }
            var contentKey = "$" + parentDoc.id + ":" + (source.contentId || layer.id);
            if (completed[contentKey]) return;
            executeAction(stringIDToTypeID("placedLayerEditContents"), undefined, DialogModes.NO);
            childDoc = app.activeDocument;
            if (childDoc.id === parentDoc.id) throw new Error("智能对象内容文档未打开。");
            if (initialDocuments["$" + childDoc.id]) throw new Error("内容文档已在编辑中，已保留当前内容。");
            ownedChild = true;
            visit(childDoc.layers, path);
            childDoc.save();
            childDoc.close(SaveOptions.DONOTSAVECHANGES);
            ownedChild = false;
            completed[contentKey] = true;
            stats.smartObjectsProcessed++;
        } catch (error) {
            if (ownedChild) { try { childDoc.close(SaveOptions.DONOTSAVECHANGES); } catch (closeError) {} }
            app.activeDocument = parentDoc;
            parentDoc.activeHistoryState = parentHistory;
            throw error;
        } finally {
            delete active[cycleKey];
            restoreLayerSelection(parentDoc, parentSelection);
        }
    }

    function visit(collection, parentPath) {
        var retainedClippingIds = {};
        // 先按 Photoshop 面板从上到下合并剪贴链，始终重新读取合并后的集合。
        // 若先处理下层，Photoshop 会释放上方剪贴关系，丢失尚未烘焙的效果。
        for (var clippingIndex = 0; clippingIndex < collection.length;) {
            var clippingLayer = collection[clippingIndex];
            if (!isClippingMask(clippingLayer)) {
                clippingIndex++;
                continue;
            }
            var clippingPath = parentPath ? parentPath + "/" + clippingLayer.name : clippingLayer.name;
            var clippingDoc = app.activeDocument, clippingHistory = clippingDoc.activeHistoryState;
            var chainIndex = clippingIndex;
            var clippingIds = [clippingLayer.id];
            try {
                if (clippingIndex + 1 >= collection.length) throw new Error("剪贴图层缺少下方合成目标。");
                var chain = [clippingLayer], countBefore = collection.length;
                chainIndex = clippingIndex + 1;
                while (chainIndex < collection.length && isClippingMask(collection[chainIndex])) {
                    chain.push(collection[chainIndex++]);
                }
                if (chainIndex >= collection.length) throw new Error("剪贴链缺少下方基底图层。");
                chain.push(collection[chainIndex]);
                clippingIds = [];
                for (var member = 0; member < chain.length; member++) clippingIds.push(chain[member].id);
                var skipChain = false;
                if (options.skipHiddenLayers) {
                    for (var hiddenIndex = 0; hiddenIndex < chain.length; hiddenIndex++) {
                        if (!chain[hiddenIndex].visible) { skipChain = true; break; }
                    }
                }
                if (skipChain) {
                    for (var skippedMember = 0; skippedMember < clippingIds.length; skippedMember++) retainedClippingIds["$" + clippingIds[skippedMember]] = true;
                    stats.errors.push("剪贴链包含隐藏图层，按“跳过隐藏图层”选项保留 [" + clippingPath + "]。导出全部图层时可完成合并。");
                    clippingIndex = chainIndex + 1;
                    continue;
                }
                if (statusCallback) statusCallback("合并剪贴蒙版 " + clippingPath);
                mergeClippingMaskDown(chain);
                if (collection.length >= countBefore) throw new Error("Photoshop 未完成剪贴图层向下合并。");
                stats.clippingMaskMerged += countBefore - collection.length;
                // 留在当前位置，继续处理合并后仍属于剪贴链的图层。
            } catch (clippingError) {
                app.activeDocument = clippingDoc;
                clippingDoc.activeHistoryState = clippingHistory;
                stats.errors.push("剪贴蒙版合并失败 [" + clippingPath + "]。" + clippingError.message);
                for (var failedMember = 0; failedMember < clippingIds.length; failedMember++) retainedClippingIds["$" + clippingIds[failedMember]] = true;
                clippingIndex = chainIndex + 1;
            }
        }
        // 剪贴合并完成后再快照，避免访问已被合并删除的图层引用。
        var currentLayers = [];
        for (var n = 0; n < collection.length; n++) currentLayers.push(collection[n]);
        for (var i = currentLayers.length - 1; i >= 0; i--) {
            var layer = currentLayers[i];
            if (retainedClippingIds["$" + layer.id]) { stats.skipped++; continue; }
            var path = parentPath ? parentPath + "/" + layer.name : layer.name;
            if (statusCallback) statusCallback("处理中 " + path);
            if (options.skipHiddenLayers && !layer.visible) { stats.skipped++; continue; }
            var doc = app.activeDocument, history = doc.activeHistoryState;
            try {
                var isImage = hasExplicitRasterizeAsImageTag(layer.name);
                if (layer.typename === "LayerSet") {
                    if (layer.layers.length === 0) {
                        var groupTags = parseLayerTagState(layer.name);
                        if (!groupTags.prefix && (isImage || groupTags.orderedTags.length === 0)) {
                            withEditableLayer(layer, function() { layer.remove(); });
                            stats.emptyLayersRemoved++;
                            continue;
                        }
                    }
                    var groupEffects = !isImage && hasLayerEffect(layer);
                    var mergeEffects = options.groupFxMode === GROUP_FX_MODE_MERGE && groupEffects;
                    if (isImage || mergeEffects) {
                        try {
                            withEditableLayer(layer, function() { rasterizeGroup(layer); });
                            if (isImage) stats.groupMerged++;
                            else stats.groupWithEffectMerged++;
                        } catch (groupMergeError) {
                            doc.activeHistoryState = history;
                            stats.errors.push("组合并失败 [" + path + "]，已继续处理子图层。" + groupMergeError.message);
                            stats.skipped++;
                            visit(layer.layers, path);
                        }
                    } else {
                        if (groupEffects) stats.errors.push("按“保留组结构”选项保留组级样式或蒙版 [" + path + "]，这些效果尚未烘焙到子图层图片。");
                        visit(layer.layers, path);
                    }
                    continue;
                }
                if (layer.kind === LayerKind.SMARTOBJECT) {
                    if (isImage || options.rasterizeSmartObjects) {
                        withEditableLayer(layer, function() { rasterizeLayerWithEffects(layer); });
                        stats.smartObjectsRasterized++;
                    } else withEditableLayer(layer, function() { processSmartObject(layer, path); });
                    continue;
                }
                if (layer.kind === LayerKind.TEXT) {
                    if (isImage || (options.rasterizeTextFx && hasLayerEffect(layer))) {
                        withEditableLayer(layer, function() { rasterizeLayerWithEffects(layer); });
                        stats.textConverted++;
                    }
                    continue;
                }
                if (isAdjustmentLayer(layer)) {
                    if (hasAdjustmentContentBelow(layer)) {
                        stats.skipped++;
                        stats.errors.push("保留调整图层 [" + path + "]，其对下方内容的效果需要与受影响图层一起烘焙。可将对应组合标记为图片后导出。");
                    } else if (!parseLayerTagState(layer.name).prefix && !hasClippedLayersAbove(layer)) {
                        withEditableLayer(layer, function() { layer.remove(); });
                        stats.emptyLayersRemoved++;
                    }
                    continue;
                }
                if (hasEmptyPixelBounds(layer)) {
                    if (parseLayerTagState(layer.name).prefix || hasClippedLayersAbove(layer)) { stats.skipped++; continue; }
                    withEditableLayer(layer, function() { layer.remove(); });
                    stats.emptyLayersRemoved++;
                    continue;
                }
                if (isImage || hasLayerEffect(layer)) {
                    withEditableLayer(layer, function() { rasterizeLayerWithEffects(layer); });
                    stats.effectRasterized++;
                }
            } catch (error) {
                app.activeDocument = doc;
                doc.activeHistoryState = history;
                stats.errors.push("保留源图层 [" + path + "]。" + error.message);
                stats.skipped++;
            }
        }
    }
    try {
        app.displayDialogs = DialogModes.NO;
        visit(layers, "");
        if (options.rasterizeSmartObjects) {
            stats.smartObjectsRasterized += rasterizeSmartObjectsForLegacy(layers, statusCallback);
        }
    } finally {
        restoreLayerSelection(ownerDocument, selectedLayers);
        app.displayDialogs = originalDialogs;
    }
    return stats;
}

// 获取文件大小（KB）
function getFileSizeKB(file) {
    try {
        if (file.exists) {
            return (file.length / 1024).toFixed(2);
        }
    } catch(e) {}
    return "未知";
}

function buildPhotoshopSaveOptions() {
    var saveOptions = new PhotoshopSaveOptions();
    saveOptions.embedColorProfile = true;
    saveOptions.alphaChannels = true;
    saveOptions.layers = true;
    saveOptions.maximizeCompatibility = true;
    return saveOptions;
}

function replaceFileExtension(file, extensionWithDot) {
    var fsName = file.fsName;
    if (/\.[^\.\\\/]+$/i.test(fsName)) {
        fsName = fsName.replace(/\.[^\.\\\/]+$/i, extensionWithDot);
    } else {
        fsName += extensionWithDot;
    }
    return new File(fsName);
}

function trimString(value) {
    return String(value || "").replace(/^\s+|\s+$/g, "");
}

function normalizeFolderPath(pathValue) {
    var normalized = trimString(pathValue).replace(/\\/g, "/");
    normalized = normalized.replace(/\/+$/g, "");
    return normalized;
}

function loadLastExportFolderPath() {
    try {
        var desc = app.getCustomOptions(app.stringIDToTypeID(EXPORT_SETTINGS_KEY_NAME));
        var key = app.stringIDToTypeID(EXPORT_SETTINGS_FIELD_LAST_DIR);
        if (!desc.hasKey(key)) {
            return "";
        }
        return normalizeFolderPath(desc.getString(key));
    } catch (ignoredLoadExportSettings) {}
    return "";
}

function saveLastExportFolderPath(pathValue) {
    var normalized = normalizeFolderPath(pathValue);
    try {
        if (!normalized) {
            app.eraseCustomOptions(app.stringIDToTypeID(EXPORT_SETTINGS_KEY_NAME));
            return;
        }

        var desc = new ActionDescriptor();
        desc.putString(app.stringIDToTypeID(EXPORT_SETTINGS_FIELD_LAST_DIR), normalized);
        app.putCustomOptions(app.stringIDToTypeID(EXPORT_SETTINGS_KEY_NAME), desc, true);
    } catch (ignoredSaveExportSettings) {}
}

function resolveDefaultExportFolder(doc) {
    var lastExportFolderPath = loadLastExportFolderPath();
    if (lastExportFolderPath) {
        var lastExportFolder = new Folder(lastExportFolderPath);
        if (lastExportFolder.exists) {
            return lastExportFolder;
        }
    }

    try {
        if (doc.path) {
            return doc.path;
        }
    } catch (ignoredDocPath) {}

    return Folder.myDocuments;
}

function getLayerDescriptor(layer) {
    var ref = new ActionReference();
    ref.putIdentifier(app.charIDToTypeID('Lyr '), layer.id);
    return executeActionGet(ref);
}

function getDescriptorNumber(desc, keyID) {
    try {
        var valueType = desc.getType(keyID);
        if (valueType === DescValueType.UNITDOUBLE) {
            return desc.getUnitDoubleValue(keyID);
        }
        if (valueType === DescValueType.DOUBLETYPE) {
            return desc.getDouble(keyID);
        }
        if (valueType === DescValueType.INTEGERTYPE) {
            return desc.getInteger(keyID);
        }
    } catch (ignoredNumberRead) {}
    return null;
}

function getArtboardBounds(layer) {
    try {
        if (layer.typename !== "LayerSet") {
            return null;
        }

        var desc = getLayerDescriptor(layer);
        var artboardKey = app.stringIDToTypeID("artboard");
        if (!desc.hasKey(artboardKey)) {
            return null;
        }

        var artboardDesc = desc.getObjectValue(artboardKey);
        var rectKey = app.stringIDToTypeID("artboardRect");
        if (!artboardDesc.hasKey(rectKey)) {
            return null;
        }

        var rectDesc = artboardDesc.getObjectValue(rectKey);
        var left = getDescriptorNumber(rectDesc, app.stringIDToTypeID("left"));
        var top = getDescriptorNumber(rectDesc, app.stringIDToTypeID("top"));
        var right = getDescriptorNumber(rectDesc, app.stringIDToTypeID("right"));
        var bottom = getDescriptorNumber(rectDesc, app.stringIDToTypeID("bottom"));
        if (left === null || top === null || right === null || bottom === null) {
            return null;
        }

        return {
            left: left,
            top: top,
            right: right,
            bottom: bottom
        };
    } catch (ignoredArtboardRead) {}
    return null;
}

function collectTopLevelArtboards(doc) {
    var artboards = [];
    for (var i = 0; i < doc.layers.length; i++) {
        var layer = doc.layers[i];
        var bounds = getArtboardBounds(layer);
        if (bounds != null) {
            artboards.push({
                layerIndex: i,
                name: layer.name,
                bounds: bounds
            });
        }
    }
    return artboards;
}

function sanitizeFileName(name) {
    var sanitized = String(name || "Untitled").replace(/[\\\/\:\*\?\"\<\>\|]/g, "_");
    sanitized = sanitized.replace(/^\s+|\s+$/g, "");
    return sanitized || "Untitled";
}

function buildDefaultExportOptions(doc, artboards) {
    return {
        outputFolderPath: resolveDefaultExportFolder(doc).fsName,
        exportSuffix: CONFIG.EXPORT_SUFFIX,
        exportMode: "document",
        artboards: artboards || [],
        selectedArtboardIndexes: [],
        groupFxMode: GROUP_FX_MODE_MERGE,
        rasterizeTextFx: false,
        rasterizeSmartObjects: CONFIG.RASTERIZE_SMART_OBJECTS,
        skipHiddenLayers: CONFIG.SKIP_HIDDEN_LAYERS,
        debugMode: CONFIG.DEBUG_MODE
    };
}

function showExportOptionsDialog(doc, artboards) {
    var options = buildDefaultExportOptions(doc, artboards);
    var win = new Window("dialog", "PSD2UIForm 导出配置");
    win.orientation = "column";
    win.alignChildren = "fill";

    var outputPanel = win.add("panel", undefined, "输出");
    outputPanel.orientation = "column";
    outputPanel.alignChildren = "fill";

    var folderGroup = outputPanel.add("group");
    folderGroup.orientation = "row";
    folderGroup.alignChildren = ["fill", "center"];
    folderGroup.add("statictext", undefined, "目录:");
    var folderText = folderGroup.add("edittext", undefined, options.outputFolderPath);
    folderText.characters = 42;
    var browseButton = folderGroup.add("button", undefined, "选择...");
    browseButton.onClick = function() {
        var selectedFolder = Folder.selectDialog("选择 PSD2UIForm 导出目录", new Folder(folderText.text));
        if (selectedFolder != null) {
            folderText.text = selectedFolder.fsName;
        }
    };

    var suffixGroup = outputPanel.add("group");
    suffixGroup.orientation = "row";
    suffixGroup.add("statictext", undefined, "后缀:");
    var suffixText = suffixGroup.add("edittext", undefined, options.exportSuffix);
    suffixText.characters = 18;

    var rangePanel = win.add("panel", undefined, "导出范围");
    rangePanel.orientation = "column";
    rangePanel.alignChildren = "fill";
    var documentRadio = rangePanel.add("radiobutton", undefined, "整个 PSD");
    var artboardRadio = rangePanel.add("radiobutton", undefined, "选择画板，每个画板导出一个 PSD/PSB");
    documentRadio.value = true;
    artboardRadio.enabled = artboards.length > 0;

    var artboardListPanel = rangePanel.add("panel", undefined, "画板");
    artboardListPanel.orientation = "column";
    artboardListPanel.alignChildren = "fill";
    artboardListPanel.visible = false;
    artboardListPanel.maximumSize = [0, 0];
    var artboardList = artboardListPanel.add("listbox", undefined, [], { multiselect: true });
    artboardList.preferredSize = [480, 120];
    var defaultArtboards = [];
    for (var i = 0; i < artboards.length; i++) {
        artboardList.add("item", artboards[i].name);
        defaultArtboards.push(i);
    }
    if (defaultArtboards.length) artboardList.selection = defaultArtboards;
    artboardListPanel.add("statictext", undefined, "按 Ctrl/Cmd 多选，Shift 连选");

    function syncArtboardChecks() {
        var enabled = artboardRadio.value && artboards.length > 0;
        artboardListPanel.visible = enabled;
        artboardListPanel.maximumSize = enabled ? [10000, 10000] : [0, 0];
        win.layout.layout(true);
        win.layout.resize();
    }
    documentRadio.onClick = syncArtboardChecks;
    artboardRadio.onClick = syncArtboardChecks;

    var groupFxPanel = win.add("panel", undefined, "Group FX");
    groupFxPanel.orientation = "column";
    groupFxPanel.alignChildren = "left";
    var mergeGroupFxRadio = groupFxPanel.add("radiobutton", undefined, "合并带 FX 的 Group，完整保留组特效视觉");
    var keepGroupFxRadio = groupFxPanel.add("radiobutton", undefined, "保留组结构，不合并带 FX 的 Group");
    mergeGroupFxRadio.value = options.groupFxMode === GROUP_FX_MODE_MERGE;
    keepGroupFxRadio.value = !mergeGroupFxRadio.value;

    var textPanel = win.add("panel", undefined, "文本");
    textPanel.orientation = "column";
    textPanel.alignChildren = "fill";
    var rasterizeTextFxCheck = textPanel.add("checkbox", undefined, "是否栅格化带有特效的文本？");
    rasterizeTextFxCheck.value = options.rasterizeTextFx;
    var textFxHint = textPanel.add("statictext", undefined,
        "由于Unity文本功能有限，复杂PS文本效果无法100%还原， 启用开关后会把特效文本栅格化作为图片艺术字使用",
        { multiline: true });
    textFxHint.preferredSize = [480, 42];
    rasterizeTextFxCheck.helpTip = textFxHint.text;

    var miscPanel = win.add("panel", undefined, "其他");
    miscPanel.orientation = "column";
    miscPanel.alignChildren = "left";
    var skipHiddenCheck = miscPanel.add("checkbox", undefined, "跳过隐藏图层");
    skipHiddenCheck.value = options.skipHiddenLayers;
    var smartCompatibilityCheck = miscPanel.add("checkbox", undefined, "智能对象转为图片(栅格化智能对象图层)");
    smartCompatibilityCheck.value = options.rasterizeSmartObjects;
    smartCompatibilityCheck.helpTip = "将每个智能对象输出为一张图片，内部元素合并到该图片中。";
    var debugCheck = miscPanel.add("checkbox", undefined, "调试模式：直接处理当前文档，不导出");
    debugCheck.value = options.debugMode;

    var buttons = win.add("group");
    buttons.alignment = "right";
    var okButton = buttons.add("button", undefined, "导出", { name: "ok" });
    buttons.add("button", undefined, "取消", { name: "cancel" });

    okButton.onClick = function() {
        var outputFolder = new Folder(folderText.text);
        if (!debugCheck.value && !outputFolder.exists) {
            alert("导出目录不存在:\n" + folderText.text);
            return;
        }

        var suffix = trimString(suffixText.text);
        if (!suffix) {
            alert("文件名后缀不能为空。");
            return;
        }

        options.outputFolderPath = outputFolder.fsName;
        options.exportSuffix = suffix;
        options.exportMode = artboardRadio.value ? "artboards" : "document";
        options.groupFxMode = mergeGroupFxRadio.value ? GROUP_FX_MODE_MERGE : GROUP_FX_MODE_KEEP_STRUCTURE;
        options.rasterizeTextFx = rasterizeTextFxCheck.value;
        options.rasterizeSmartObjects = smartCompatibilityCheck.value;
        options.skipHiddenLayers = skipHiddenCheck.value;
        options.debugMode = debugCheck.value;
        options.selectedArtboardIndexes = [];

        if (options.debugMode && artboardRadio.value) {
            alert("调试模式会直接修改当前文档，只支持整个 PSD 处理。");
            return;
        }

        if (options.exportMode === "artboards") {
            for (var i = 0; i < artboardList.items.length; i++) {
                if (artboardList.items[i].selected) {
                    options.selectedArtboardIndexes.push(i);
                }
            }
            if (options.selectedArtboardIndexes.length === 0) {
                alert("请至少选择一个画板。");
                return;
            }
        }

        win.close(1);
    };

    return win.show() === 1 ? options : null;
}

function saveAsPSB(doc, saveFile) {
    app.activeDocument = doc;
    var desc1 = new ActionDescriptor();
    var desc2 = new ActionDescriptor();
    desc2.putBoolean(stringIDToTypeID("maximizeCompatibility"), true);
    desc2.putBoolean(charIDToTypeID("Lyrs"), true);
    desc2.putBoolean(charIDToTypeID("AlpC"), true);
    desc1.putObject(charIDToTypeID("As  "), charIDToTypeID("Pht8"), desc2);
    desc1.putPath(charIDToTypeID("In  "), saveFile instanceof File ? saveFile : new File(saveFile));
    desc1.putBoolean(charIDToTypeID("LwCs"), true);
    executeAction(charIDToTypeID("save"), desc1, DialogModes.NO);
}

function buildExportFile(outputFolderPath, baseName, suffix) {
    return new File(outputFolderPath + "/" + sanitizeFileName(baseName + suffix) + ".psd");
}

function buildArtboardExportFiles(options) {
    var files = [], used = {};
    for (var i = 0; i < options.selectedArtboardIndexes.length; i++) {
        var artboard = options.artboards[options.selectedArtboardIndexes[i]];
        var stem = sanitizeFileName(artboard.name + options.exportSuffix), name = stem, number = 2;
        while (used["$" + name.toLowerCase()]) name = stem + "_" + number++;
        used["$" + name.toLowerCase()] = true;
        files.push(new File(options.outputFolderPath + "/" + name + ".psd"));
    }
    return files;
}

function ensureExportDestination(saveFile, sourceFile) {
    if (!sourceFile) return;
    var target = saveFile.fsName.replace(/\\/g, "/"), source = sourceFile.fsName.replace(/\\/g, "/");
    if (typeof $ !== "undefined" && /windows/i.test($.os)) {
        target = target.toLowerCase(); source = source.toLowerCase();
    }
    if (target === source) throw new Error("导出路径与源文档相同，请修改输出目录、文件名后缀或画板名称。" + saveFile.fsName);
}

function commitExportFile(stagedFile, targetFile) {
    var targetPath = targetFile.fsName;
    var finalName = File.decode(targetFile.name);
    var backup = new File(targetPath + ".psd2uiform-backup-" + new Date().getTime());
    if (backup.exists) throw new Error("导出备份文件已存在 " + backup.fsName);
    var hadOriginal = targetFile.exists;
    if (hadOriginal && !targetFile.rename(File.decode(backup.name))) throw new Error("无法备份已有输出文件 " + targetPath);
    try {
        if (!stagedFile.rename(finalName)) throw new Error("无法提交导出文件 " + targetPath);
    } catch (error) {
        if (hadOriginal && !backup.rename(finalName)) throw new Error(error.message + "。原文件保存在 " + backup.fsName);
        throw error;
    }
    if (backup.exists) backup.remove();
    return new File(targetPath);
}

function exportPSDToFile(doc, saveFile, sourceFile) {
    app.activeDocument = doc;
    if (!/\.(psd|psb)$/i.test(saveFile.name)) saveFile = new File(saveFile.fsName + ".psd");
    if (doc.width.as("px") > 30000 || doc.height.as("px") > 30000) saveFile = replaceFileExtension(saveFile, ".psb");
    ensureExportDestination(saveFile, sourceFile);
    var format = /\.psb$/i.test(saveFile.name) ? ".psb" : ".psd";
    var temporaryBase = saveFile.parent.fsName + "/.psd2uiform-" + new Date().getTime() + "-" + Math.floor(Math.random() * 1000000);
    var staged = new File(temporaryBase + format);
    try {
        if (format === ".psb") saveAsPSB(doc, staged);
        else {
            try { doc.saveAs(staged, buildPhotoshopSaveOptions(), false, Extension.LOWERCASE); }
            catch (error) {
                if (!CONFIG.AUTO_FALLBACK_TO_PSB || !/2\s*GB/i.test(String(error.message || ""))) throw error;
                if (staged.exists) staged.remove();
                staged = new File(temporaryBase + ".psb");
                saveFile = replaceFileExtension(saveFile, ".psb");
                ensureExportDestination(saveFile, sourceFile);
                saveAsPSB(doc, staged);
            }
        }
        if (!staged.exists || staged.length <= 0) throw new Error("Photoshop 未生成有效输出文件。");
        var saved = commitExportFile(staged, saveFile);
        // Rename changes File.fsName; cleanup must refer only to the temporary path.
        staged = null;
        saveLastExportFolderPath(saved.parent.fsName || saved.parent.fullName);
        return saved;
    } finally {
        if (staged && staged.exists) staged.remove();
    }
}

function showExportReport(message) {
    var reportWindow = new Window("dialog", "PSD2UIForm 导出结果");
    reportWindow.orientation = "column";
    reportWindow.alignChildren = "fill";
    var details = reportWindow.add("edittext", undefined, message, { multiline: true, readonly: true, scrolling: true });
    details.preferredSize = [560, 360];
    reportWindow.add("button", undefined, "关闭", { name: "cancel" });
    reportWindow.center();
    reportWindow.show();
}

// 格式化统计信息
function formatStats(stats, duration, savedFile, options) {
    options = options || buildDefaultExportOptions(app.activeDocument, []);
    var message = "";
    
    if (options.debugMode) {
        message += "调试模式处理完成。\n\n";
    } else if (savedFile instanceof Array && savedFile.length === 0) {
        message += "导出失败，详情见下方记录。\n\n";
    } else {
        message += stats.errors.length ? "PSD 导出完成，存在需检查的项目。\n\n" : "PSD 优化导出成功。\n\n";
    }
    
    message += "处理统计：\n";
    message += "--------------------\n";
    
    var totalProcessed = stats.textConverted + 
                        stats.effectRasterized + 
                        stats.smartObjectsProcessed +
                        stats.smartObjectsRasterized +
                        stats.groupMerged + stats.groupWithEffectMerged + stats.clippingMaskMerged + stats.emptyLayersRemoved;
    
    if (stats.textConverted > 0) {
        message += "文本图层转为图片: " + stats.textConverted + "\n";
    }
    if (stats.groupWithEffectMerged > 0) message += "按设置合成带特效的组 " + stats.groupWithEffectMerged + " 个\n";
    if (stats.groupMerged > 0) {
        message += "图片类标签组已合并: " + stats.groupMerged + "\n";
    }


    if (stats.effectRasterized > 0) {
        message += "普通图层特效已栅格化: " + stats.effectRasterized + "\n";
    }
    if (stats.smartFiltersRetained > 0) message += "已保留智能滤镜的对象 " + stats.smartFiltersRetained + " 个\n";
    if (stats.smartObjectsProcessed > 0) message += "已递归处理智能对象 " + stats.smartObjectsProcessed + " 个\n";
    if (stats.smartObjectsRasterized > 0) {
        message += "已栅格化智能对象 " + stats.smartObjectsRasterized + " 个\n";
    }
    if (stats.skipped > 0) {
        message += "跳过图层: " + stats.skipped + "\n";
    }
    if (stats.emptyLayersRemoved > 0) {
        message += "删除无像素图层: " + stats.emptyLayersRemoved + "\n";
    }
    if (stats.clippingMaskMerged > 0) {
        message += "剪贴蒙版向下合并: " + stats.clippingMaskMerged + "\n";
    }
    
    message += "--------------------\n";
    message += "总计处理: " + totalProcessed + " 个图层\n\n";
    
    if (stats.errors.length > 0) {
        message += "错误或警告 (" + stats.errors.length + "):\n";
        message += "--------------------\n";
        for (var i = 0; i < stats.errors.length; i++) {
            message += "- " + stats.errors[i] + "\n";
        }

        message += "\n";
    }
    
    if (savedFile != null) {
        var savedFiles = savedFile instanceof Array ? savedFile : [savedFile];
        message += "文件信息：\n";
        message += "--------------------\n";
        if (savedFiles.length === 1) {
            message += "文件大小: " + getFileSizeKB(savedFiles[0]) + " KB\n";
        } else {
            message += "导出文件数: " + savedFiles.length + "\n";
        }
        message += "处理耗时: " + duration + " 秒\n";
        message += "保存路径:\n";
        for (var pathIndex = 0; pathIndex < Math.min(savedFiles.length, 10); pathIndex++) {
            message += "  " + savedFiles[pathIndex].fsName + "\n";
        }
        if (savedFiles.length > 10) {
            message += "  ... 还有 " + (savedFiles.length - 10) + " 个文件\n";
        }
        message += "\n";
        message += "原始文档未被修改，可继续编辑。";
    } else if (options.debugMode) {
        message += "处理耗时: " + duration + " 秒\n\n";
        message += "当前文档已被修改，请检查图层面板。\n";
        message += "--------------------\n";
        message += "检查要点：\n";
        message += "1. 显式图片类文本是否已转为图片。\n";
        message += "2. 图片类标签的组是否已合并。\n";
        message += "3. 带特效的组是否按配置处理。\n";
        message += "4. 剪贴蒙版是否已从上到下合并。\n";
        message += "5. 特效图层是否已正确栅格化。\n";
        message += "6. 栅格化图层是否已无 fx 标记。\n\n";
        message += "如需还原: Ctrl+Z 或关闭文档不保存";
    } else {
        message += "处理耗时: " + duration + " 秒";
    }
    
    return message;
}

function createEmptyStats() {
    return {
        textConverted: 0,
        effectRasterized: 0,
        smartObjectsRasterized: 0,
        smartObjectsProcessed: 0,
        smartFiltersRetained: 0,
        groupMerged: 0,
        groupWithEffectMerged: 0,
        emptyLayersRemoved: 0,
        clippingMaskMerged: 0,
        skipped: 0,
        errors: []
    };
}

function mergeStats(target, source) {
    target.textConverted += source.textConverted;
    target.effectRasterized += source.effectRasterized;
    target.smartObjectsRasterized += source.smartObjectsRasterized;
    target.smartObjectsProcessed += source.smartObjectsProcessed;
    target.smartFiltersRetained += source.smartFiltersRetained;
    target.groupMerged += source.groupMerged;
    target.groupWithEffectMerged += source.groupWithEffectMerged;
    target.emptyLayersRemoved += source.emptyLayersRemoved;
    target.clippingMaskMerged += source.clippingMaskMerged;
    target.skipped += source.skipped;
    for (var i = 0; i < source.errors.length; i++) {
        target.errors.push(source.errors[i]);
    }
}

function removeTopLevelLayersExcept(doc, keepLayerIndex, stats) {
    for (var i = doc.layers.length - 1; i >= 0; i--) {
        if (i === keepLayerIndex) {
            continue;
        }

        try {
            var removable = doc.layers[i];
            withEditableLayer(removable, function() { removable.remove(); });
        } catch (removeError) {
            throw new Error("画板隔离失败，无法移除图层 " + doc.layers[i].name + "。" + removeError.message);
        }
    }
}

function cropDocumentToArtboard(doc, artboard, stats) {
    try {
        doc.crop([
            UnitValue(artboard.bounds.left, "px"),
            UnitValue(artboard.bounds.top, "px"),
            UnitValue(artboard.bounds.right, "px"),
            UnitValue(artboard.bounds.bottom, "px")
        ]);
    } catch (cropError) {
        throw new Error("画板裁剪失败 [" + artboard.name + "]。" + cropError.message);
    }
}

// 主处理流程
function processAndExport() {
    var originalDoc = app.activeDocument;
    var sourceFile = null;
    try { sourceFile = originalDoc.fullName; } catch (unsavedDocument) {}
    var artboards = collectTopLevelArtboards(originalDoc);
    var options = showExportOptionsDialog(originalDoc, artboards);
    if (options == null) {
        return;
    }

    var tempDoc = null;
    var startTime = new Date();
    var previousDisplayDialogs = app.displayDialogs;

    // 创建进度窗口
    var progressWin = new Window("palette", "PSD处理中...", undefined);
    var statusText = progressWin.add("statictext", [0, 0, 450, 20], "正在初始化...");
    statusText.justify = "left";
    progressWin.center();
    
    var lastStatusUpdate = 0;
    function updateStatus(msg) {
        var now = new Date().getTime();
        if (now - lastStatusUpdate < 100) return;
        lastStatusUpdate = now;
        statusText.text = msg;
        progressWin.update();
    }

    try {
        app.displayDialogs = DialogModes.NO;
        progressWin.show();
        
        if (options.debugMode) {
            var confirmDebug = confirm(
                "调试模式已启用。\n\n" +
                "将直接在当前文档上进行处理，不会导出新文件。\n" +
                "处理后的修改将保留在当前文档中！\n\n" +
                "处理规则：\n" +
                "1. 显式图片类文本图层转为图片。\n" +
                "2. 显式图片类标签组会合并图层。\n" +
                "3. 结构型组和智能对象递归处理。\n" +
                "4. 剪贴蒙版会从上到下合并。\n" +
                "5. 带特效的图层会栅格化。\n" +
                (options.rasterizeSmartObjects ? "6. 全部智能对象（含隐藏图层）会栅格化。\n" : "") +
                "是否继续？"
            );
            
            if (!confirmDebug) {
                app.displayDialogs = previousDisplayDialogs;
                progressWin.close();
                return;
            }
            
            var stats = processLayers(originalDoc.layers, updateStatus, options);
            
            progressWin.close();
            var endTime = new Date();
            var duration = ((endTime - startTime) / 1000).toFixed(2);
            app.displayDialogs = previousDisplayDialogs;
            showExportReport(formatStats(stats, duration, null, options));
            
        } else if (options.exportMode === "artboards") {
            var aggregateStats = createEmptyStats();
            var savedFiles = [];
            var artboardFiles = buildArtboardExportFiles(options);

            for (var artboardIndex = 0; artboardIndex < options.selectedArtboardIndexes.length; artboardIndex++) {
                var selectedIndex = options.selectedArtboardIndexes[artboardIndex];
                var artboard = options.artboards[selectedIndex];

                try {
                updateStatus("正在创建画板副本: " + artboard.name);
                tempDoc = originalDoc.duplicate(sanitizeFileName(artboard.name) + " copy", false);
                app.activeDocument = tempDoc;

                updateStatus("正在隔离画板: " + artboard.name);
                removeTopLevelLayersExcept(tempDoc, artboard.layerIndex, aggregateStats);
                cropDocumentToArtboard(tempDoc, artboard, aggregateStats);

                var artboardStats = processLayers(tempDoc.layers, updateStatus, options);
                mergeStats(aggregateStats, artboardStats);

                updateStatus("正在保存画板: " + artboard.name);
                savedFiles.push(exportPSDToFile(tempDoc, artboardFiles[artboardIndex], sourceFile));

                updateStatus("正在清理画板副本...");
                tempDoc.close(SaveOptions.DONOTSAVECHANGES);
                tempDoc = null;
                app.activeDocument = originalDoc;
                } catch (artboardError) {
                    aggregateStats.errors.push("画板导出失败 [" + artboard.name + "]。" + artboardError.message);
                } finally {
                    if (tempDoc != null) { try { tempDoc.close(SaveOptions.DONOTSAVECHANGES); } catch (closeArtboardError) {} }
                    tempDoc = null;
                    app.activeDocument = originalDoc;
                }
            }

            progressWin.close();
            var artboardEndTime = new Date();
            var artboardDuration = ((artboardEndTime - startTime) / 1000).toFixed(2);
            app.displayDialogs = previousDisplayDialogs;
            showExportReport(formatStats(aggregateStats, artboardDuration, savedFiles, options));
        } else {
            updateStatus("正在创建副本...");
            tempDoc = originalDoc.duplicate(originalDoc.name, false);
            app.activeDocument = tempDoc;

            var stats = processLayers(tempDoc.layers, updateStatus, options);
            
            updateStatus("正在保存文件...");
            var originalName = originalDoc.name;
            var baseName = originalName.replace(/\.(psd|psb)$/i, "");
            var saveFile = buildExportFile(options.outputFolderPath, baseName, options.exportSuffix);
            var savedFile = exportPSDToFile(tempDoc, saveFile, sourceFile);

            updateStatus("正在清理...");
            tempDoc.close(SaveOptions.DONOTSAVECHANGES);
            tempDoc = null;
            app.activeDocument = originalDoc;

            progressWin.close();
            var endTime = new Date();
            var duration = ((endTime - startTime) / 1000).toFixed(2);

            app.displayDialogs = previousDisplayDialogs;

            showExportReport(formatStats(stats, duration, savedFile, options));
        }

    } catch(e) {
        if (tempDoc != null) {
            try {
                tempDoc.close(SaveOptions.DONOTSAVECHANGES);
            } catch(closeError) {}
        }
        if (progressWin) progressWin.close();
        
        app.activeDocument = originalDoc;
        app.displayDialogs = previousDisplayDialogs;
        alert("处理过程中发生严重错误:\n\n" + e.message + "\n\n行号: " + e.line);
    }
}
