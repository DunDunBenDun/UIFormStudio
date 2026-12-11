using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace UIFormStudio.Editor
{
    public sealed partial class PsdLayerNode
    {
        [Serializable]
        private sealed class ArtView
        {
            public string guid;
            public int[] ids;
            public int order;
            public Rect rect;
            public Sprite sprite;
            public string spriteGuid;
            public Color32 color;
            public bool solid, stretch;

            internal bool Valid => ids != null && ids.Length > 0;

            internal void ResolveSprite()
            {
                if (!Valid || string.IsNullOrEmpty(spriteGuid)) return;
                string path = AssetDatabase.GUIDToAssetPath(spriteGuid);
                sprite = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
        }

        [SerializeField, HideInInspector] private ArtView studioArtPiece, studioArtView;
        [SerializeField, HideInInspector] private bool studioArtSplit, hiddenByStudioArt, previousArtExport;
        [SerializeField, HideInInspector] private GUIType previousArtType;
        [SerializeField, HideInInspector] private bool studioSelectionGroup;
        [SerializeField, HideInInspector] private int selectionMemberOffset = -1;
        internal bool IsSelectionGroup => studioSelectionGroup;
        internal bool HasArtOverride => studioArtView != null && studioArtView.Valid;
        internal bool IsArtPiece => studioArtPiece != null && studioArtPiece.Valid;
        internal bool HasStudioArt => HasArtOverride || IsArtPiece;
        internal bool IsArtSplit => HasArtOverride && studioArtSplit;
        internal bool IsArtMerged => HasArtOverride && !studioArtSplit;
        private ArtView CurrentArt => HasArtOverride ? studioArtView : studioArtPiece;
        internal int[] ArtIds => CurrentArt.ids;
        internal string ArtSourceGuid => HasStudioArt ? CurrentArt.guid : null;
        internal Sprite ArtSprite => HasStudioArt ? CurrentArt.sprite : null;
        internal bool ArtIsSolid => HasStudioArt && CurrentArt.solid;
        internal Color ArtColor => CurrentArt.color;

        internal void RestoreArtSprites()
        {
            studioArtView?.ResolveSprite();
            studioArtPiece?.ResolveSprite();
        }

        private static ArtView FromPart(string guid, StudioArtSources.Part part)
        {
            return new ArtView { guid = guid, ids = part.ids, order = part.order, rect = part.rect, sprite = part.sprite,
                spriteGuid = part.sprite != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(part.sprite)) : null,
                color = part.color, solid = part.solid, stretch = part.stretch };
        }

        internal static PsdLayerNode GroupSelection(PsdLayerNode[] selection, string guid, StudioArtSources.Part part)
        {
            const string label = "合并所选 PSD 节点";
            var members = selection.OrderBy(member => member.transform.GetSiblingIndex()).ToArray();
            var slots = members.Select(member => member.transform.GetSiblingIndex()).ToArray();
            var parent = members[0].transform.parent;
            string name = GameObjectUtility.GetUniqueNameForSibling(parent, members[0].name + "_Merged");
            var go = new GameObject(name, typeof(RectTransform)) { tag = members[0].tag };
            StageUtility.PlaceGameObjectInCurrentStage(go);
            Undo.RegisterCreatedObjectUndo(go, label);
            Undo.SetTransformParent(go.transform, parent, label);
            var rect = (RectTransform)go.transform;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            if (parent is RectTransform parentRect)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = parentRect.pivot;
                rect.sizeDelta = Vector2.zero;
            }
            rect.localPosition = Vector3.zero;
            Undo.SetSiblingIndex(rect, slots[0], label);
            var group = Undo.AddComponent<PsdLayerNode>(go);
            group.ConfigureGeneratedGroupNode(name, part.rect);
            group.studioSelectionGroup = true;
            for (int index = 0; index < members.Length; index++)
            {
                var member = members[index];
                Undo.RecordObject(member, label);
                member.selectionMemberOffset = slots[index] - slots[0];
                Undo.SetTransformParent(member.transform, rect, label);
            }
            group.SetArtOutput(guid, new[] { part });
            return group;
        }

        private bool IsGeneratedPart(PsdLayerNode child) => !(IsSelectionGroup && child.selectionMemberOffset >= 0)
            && (child.IsArtPiece || IsArtSplit && child.IsSelectionGroup && !child.hiddenByStudioArt);

        internal GameObject[] RestoreSelectionGroup()
        {
            const string label = "还原合图前的节点";
            var children = transform.Cast<Transform>().Select(child => child.GetComponent<PsdLayerNode>()).ToArray();
            if (children.Any(child => child == null || child.selectionMemberOffset < 0 && !IsGeneratedPart(child)))
                throw new InvalidOperationException("合图节点里有另外添加的子节点。请先移出这些子节点再还原。");
            var members = children.Where(child => child.selectionMemberOffset >= 0).OrderBy(child => child.selectionMemberOffset).ToArray();
            var parent = transform.parent;
            int start = transform.GetSiblingIndex();
            Undo.SetSiblingIndex(transform, parent.childCount - 1, label);
            foreach (var member in members)
            {
                Undo.RecordObject(member, label);
                Undo.RecordObject(member.gameObject, label);
                Undo.SetTransformParent(member.transform, parent, label);
                Undo.SetSiblingIndex(member.transform, start + member.selectionMemberOffset, label);
                member.selectionMemberOffset = -1;
                member.hiddenByStudioArt = false;
                member.gameObject.SetActive(true);
                EditorUtility.SetDirty(member);
            }
            Undo.DestroyObjectImmediate(gameObject);
            if (members.Length != 0) members[0].RefreshUIHelper(true);
            EditorSceneManager.MarkSceneDirty(parent.gameObject.scene);
            EditorApplication.RepaintHierarchyWindow();
            return members.Select(member => member.gameObject).ToArray();
        }

        internal void SetArtOutput(string guid, StudioArtSources.Part[] parts)
        {
            Undo.RegisterCompleteObjectUndo(this, "设置节点出图");
            if (!HasArtOverride) { previousArtType = UIType; previousArtExport = markToExport; }
            foreach (Transform child in transform.Cast<Transform>().ToArray())
            {
                if (!child.TryGetComponent<PsdLayerNode>(out var layer)) continue;
                if (IsGeneratedPart(layer)) Undo.DestroyObjectImmediate(child.gameObject);
                else if (child.gameObject.activeSelf)
                {
                    Undo.RecordObject(layer, "保留原图层");
                    Undo.RecordObject(child.gameObject, "收起原图层");
                    layer.hiddenByStudioArt = true;
                    child.gameObject.SetActive(false);
                }
            }
            studioArtSplit = parts.Length > 1;
            studioArtView = FromPart(guid, parts[0]);
            if (studioArtSplit)
            {
                float left = parts.Min(part => part.rect.x - part.rect.width / 2), right = parts.Max(part => part.rect.x + part.rect.width / 2);
                float bottom = parts.Min(part => part.rect.y - part.rect.height / 2), top = parts.Max(part => part.rect.y + part.rect.height / 2);
                studioArtView = new ArtView { guid = guid, ids = parts.SelectMany(part => part.ids).ToArray(), order = parts[0].order,
                    rect = CreateLayerRectFromVisualBounds(left, bottom, right, top) };
                foreach (var part in parts)
                {
                    var child = new GameObject(part.name.Replace('/', '_'), typeof(RectTransform));
                    Undo.RegisterCreatedObjectUndo(child, "拆出 PSD 源图层");
                    Undo.SetTransformParent(child.transform, transform, "放置源图层");
                    var layer = Undo.AddComponent<PsdLayerNode>(child);
                    layer.persistentId = PersistentId + ":art:" + guid + ":" + string.Join("-", part.ids);
                    layer.ConfigureGeneratedGroupNode(child.name, part.rect);
                    layer.studioArtPiece = FromPart(guid, part);
                    layer.UIType = GUIType.Image;
                    layer.markToExport = !part.solid;
                    layer.RefreshUIHelper();
                    EditorUtility.SetDirty(layer);
                }
            }
            UIType = studioArtSplit ? GUIType.Panel : previousArtType == GUIType.Background ? GUIType.Background : GUIType.Image;
            RefreshArtState();
        }

        internal void RestoreArtOutput()
        {
            if (!HasArtOverride) return;
            Undo.RegisterCompleteObjectUndo(this, "恢复节点出图");
            foreach (Transform child in transform.Cast<Transform>().ToArray())
            {
                if (!child.TryGetComponent<PsdLayerNode>(out var layer)) continue;
                if (IsGeneratedPart(layer)) Undo.DestroyObjectImmediate(child.gameObject);
                else if (layer.hiddenByStudioArt)
                {
                    Undo.RecordObject(layer, "恢复源图层");
                    Undo.RecordObject(child.gameObject, "恢复源图层显示");
                    layer.hiddenByStudioArt = false;
                    child.gameObject.SetActive(true);
                }
            }
            studioArtView = null;
            studioArtSplit = false;
            UIType = previousArtType;
            markToExport = previousArtExport;
            var converter = GetComponentInParent<Psd2UIFormConverter>();
            InitPsdLayers(converter.PsdInstance);
            if (!HasStudioArt && !IsAiAuthoritative) converter.ApplyGroupDerivedStates();
            RefreshArtState();
        }

        private void RefreshArtState()
        {
            if (HasStudioArt) { markToExport = !IsArtSplit && !ArtIsSolid; SetGroupOpacityRasterization(false); SetGroupGenerationState(IsArtMerged, -1); }
            RefreshUIHelper(true);
            ReleasePreviewTexture();
            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            EditorApplication.RepaintHierarchyWindow();
        }

        internal void BindArtImage(Image image)
        {
            image.overrideSprite = null;
            image.sprite = ArtSprite;
            image.color = ArtIsSolid ? (Color)CurrentArt.color : Color.white;
            image.type = ArtSprite != null && ArtSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            if (IsArtPiece) image.raycastTarget = false;
        }

        internal void StretchArtBase(RectTransform rect)
        {
            if (!IsArtPiece || !CurrentArt.stretch || !(rect.parent is RectTransform parent)) return;
            Vector2 size = rect.rect.size;
            Vector3 position = rect.position;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = size - parent.rect.size;
            rect.position = position;
        }
    }
}
