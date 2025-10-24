using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;

namespace Malen.EditorTools
{
    public class SortingOrderToolWindow : EditorWindow
    {
        private static bool CanPersist(UnityEngine.Object o)
        {
            if (o == null)
            {
                return false;
            }
            HideFlags hf = o.hideFlags;
            if ((hf & HideFlags.DontSaveInEditor) != 0)
            {
                return false;
            }
            if ((hf & HideFlags.HideAndDontSave) != 0)
            {
                return false;
            }
            return true;
        }

        private static bool CanPersist(GameObject go)
        {
            if (go == null)
            {
                return false;
            }
            return CanPersist((UnityEngine.Object)go);
        }

        private static void SafeUndoAndDirty(UnityEngine.Object obj, string label)
        {
            if (obj == null)
            {
                return;
            }
            bool ok = CanPersist(obj);
            if (ok)
            {
                Undo.RecordObject(obj, label);
                EditorUtility.SetDirty(obj);
            }
        }

        private static bool IsSkippable(Component c)
        {
            if (c == null)
            {
                return true;
            }
            if (!CanPersist(c))
            {
                return true;
            }
            if (!CanPersist(c.gameObject))
            {
                return true;
            }
            return false;
        }

        private struct TargetEntry
        {
            public GameObject go;
            public Renderer renderer;
            public Canvas canvas;
            public SortingGroup sortingGroup;

            public string Name
            {
                get
                {
                    if (go != null)
                    {
                        return go.name;
                    }
                    return "(Missing)";
                }
            }

            public int SortingLayerID
            {
                get
                {
                    if (renderer != null)
                    {
                        return renderer.sortingLayerID;
                    }
                    if (canvas != null)
                    {
                        return canvas.sortingLayerID;
                    }
                    if (sortingGroup != null)
                    {
                        return sortingGroup.sortingLayerID;
                    }
                    return 0;
                }
                set
                {
                    if (renderer != null)
                    {
                        SafeUndoAndDirty(renderer, "Change Sorting Layer");
                        renderer.sortingLayerID = value;
                    }
                    else if (canvas != null)
                    {
                        SafeUndoAndDirty(canvas, "Change Sorting Layer");
                        canvas.sortingLayerID = value;
                    }
                    else if (sortingGroup != null)
                    {
                        SafeUndoAndDirty(sortingGroup, "Change Sorting Layer");
                        sortingGroup.sortingLayerID = value;
                    }
                }
            }

            public int SortingOrder
            {
                get
                {
                    if (renderer != null)
                    {
                        return renderer.sortingOrder;
                    }
                    if (canvas != null)
                    {
                        return canvas.sortingOrder;
                    }
                    if (sortingGroup != null)
                    {
                        return sortingGroup.sortingOrder;
                    }
                    return 0;
                }
                set
                {
                    if (renderer != null)
                    {
                        SafeUndoAndDirty(renderer, "Change Sorting Order");
                        renderer.sortingOrder = value;
                    }
                    else if (canvas != null)
                    {
                        SafeUndoAndDirty(canvas, "Change Sorting Order");
                        canvas.sortingOrder = value;
                    }
                    else if (sortingGroup != null)
                    {
                        SafeUndoAndDirty(sortingGroup, "Change Sorting Order");
                        sortingGroup.sortingOrder = value;
                    }
                }
            }
        }

        [Serializable]
        private class LayerGroup
        {
            public string layerName;
            public int layerID;
            public int layerValue;
            public bool foldout = true;
            public int priority;
            public readonly List<TargetEntry> entries = new List<TargetEntry>();

            [NonSerialized] public ReorderableList reorderableList;
            [NonSerialized] public Dictionary<int, int> lastIndexMap = new Dictionary<int, int>();
        }

        private readonly Dictionary<int, double> _flashUntil = new Dictionary<int, double>();
        private const double FLASH_SEC = 1.0;

        private readonly List<LayerGroup> _layerGroups = new List<LayerGroup>();
        private Vector2 _scroll;
        private ReorderableList _layersReorderList;

        [MenuItem("Tools/Sorting Order Tool")]
        public static void Open()
        {
            SortingOrderToolWindow win = GetWindow<SortingOrderToolWindow>("Sorting Order Tool");
            if (win != null)
            {
                win.RebuildAll();
            }
        }

        private void OnEnable()
        {
            RebuildAll();
        }

        private void OnHierarchyChange()
        {
            RebuildAll();
            Repaint();
        }

        private void RebuildAll()
        {
            BuildLayerGroupsFromScene();
            BuildLayerPriorityList();
            BuildPerLayerReorderables();
        }

        private void BuildLayerGroupsFromScene()
        {
            _layerGroups.Clear();

            SortingLayer[] layers = SortingLayer.layers;
            var layerMap = new Dictionary<int, (string name, int value)>();
            for (int i = 0; i < layers.Length; i++)
            {
                layerMap[layers[i].id] = (layers[i].name, layers[i].value);
            }

            GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            var tmp = new List<TargetEntry>(256);

            for (int ri = 0; ri < roots.Length; ri++)
            {
                GameObject root = roots[ri];
                if (root == null)
                {
                    continue;
                }

                Renderer[] rs = root.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++)
                {
                    Renderer r = rs[i];
                    if (IsSkippable(r))
                    {
                        continue;
                    }
                    tmp.Add(new TargetEntry { go = r.gameObject, renderer = r, canvas = null, sortingGroup = null });
                }

                Canvas[] cs = root.GetComponentsInChildren<Canvas>(true);
                for (int i = 0; i < cs.Length; i++)
                {
                    Canvas c = cs[i];
                    if (IsSkippable(c))
                    {
                        continue;
                    }
                    tmp.Add(new TargetEntry { go = c.gameObject, renderer = null, canvas = c, sortingGroup = null });
                }

                SortingGroup[] sgs = root.GetComponentsInChildren<SortingGroup>(true);
                for (int i = 0; i < sgs.Length; i++)
                {
                    SortingGroup sg = sgs[i];
                    if (IsSkippable(sg))
                    {
                        continue;
                    }
                    tmp.Add(new TargetEntry { go = sg.gameObject, renderer = null, canvas = null, sortingGroup = sg });
                }
            }

            var groupDict = new Dictionary<int, LayerGroup>();
            for (int i = 0; i < tmp.Count; i++)
            {
                TargetEntry te = tmp[i];
                int id = te.SortingLayerID;
                if (!groupDict.TryGetValue(id, out LayerGroup g))
                {
                    string name = SortingLayer.IDToName(id);
                    if (string.IsNullOrEmpty(name))
                    {
                        name = $"(Unknown:{id})";
                    }

                    int val = 0;
                    if (layerMap.TryGetValue(id, out var info))
                    {
                        val = info.value;
                    }

                    g = new LayerGroup
                    {
                        layerName = name,
                        layerID = id,
                        layerValue = val,
                        foldout = true,
                        priority = val
                    };
                    groupDict.Add(id, g);
                    _layerGroups.Add(g);
                }
                groupDict[id].entries.Add(te);
            }

            for (int gi = 0; gi < _layerGroups.Count; gi++)
            {
                LayerGroup g = _layerGroups[gi];
                g.entries.Sort((a, b) =>
                {
                    int ao = a.SortingOrder;
                    int bo = b.SortingOrder;
                    if (ao != bo)
                    {
                        return bo.CompareTo(ao);
                    }
                    return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
                });
            }

            _layerGroups.Sort((a, b) => b.layerValue.CompareTo(a.layerValue));
        }

        private void BuildLayerPriorityList()
        {
            _layersReorderList = new ReorderableList(_layerGroups, typeof(LayerGroup), true, true, false, false);

            _layersReorderList.drawHeaderCallback = (rect) =>
            {
                Rect r1 = new Rect(rect.x, rect.y, rect.width * 0.50f, rect.height);
                Rect r2 = new Rect(rect.x + rect.width * 0.50f, rect.y, rect.width * 0.20f, rect.height);
                Rect r3 = new Rect(rect.x + rect.width * 0.70f, rect.y, rect.width * 0.30f, rect.height);
                EditorGUI.LabelField(r1, "Sorting Layer（大きい順）");
                EditorGUI.LabelField(r2, "Priority");
                EditorGUI.LabelField(r3, "Layer Value(参照)");
            };

            _layersReorderList.drawElementCallback = (rect, index, active, focused) =>
            {
                if (index < 0 || index >= _layerGroups.Count)
                {
                    return;
                }
                LayerGroup g = _layerGroups[index];

                float h = EditorGUIUtility.singleLineHeight;
                Rect rName = new Rect(rect.x, rect.y + 2, rect.width * 0.50f, h);
                Rect rPriority = new Rect(rect.x + rect.width * 0.50f + 6, rect.y + 2, rect.width * 0.20f - 6, h);
                Rect rValue = new Rect(rect.x + rect.width * 0.70f + 6, rect.y + 2, rect.width * 0.30f - 6, h);

                EditorGUI.LabelField(rName, g.layerName);
                int newPriority = EditorGUI.IntField(rPriority, g.priority);
                if (newPriority != g.priority)
                {
                    g.priority = newPriority;
                    NormalizeLayerPriorities();
                    ResortByPriority();
                }

                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUI.IntField(rValue, g.layerValue);
                }
            };

            _layersReorderList.onReorderCallback = (list) =>
            {
                NormalizeLayerPriorities();
                ResortByPriority();
            };

            _layersReorderList.elementHeight = EditorGUIUtility.singleLineHeight + 6f;
        }

        private void BuildPerLayerReorderables()
        {
            for (int gi = 0; gi < _layerGroups.Count; gi++)
            {
                LayerGroup g = _layerGroups[gi];

                g.reorderableList = new ReorderableList(g.entries, typeof(TargetEntry), true, true, false, false);

                g.reorderableList.drawHeaderCallback = (rect) =>
                {
                    g.foldout = EditorGUI.Foldout(rect, g.foldout, $"{g.layerName}  (LayerID:{g.layerID})", true);
                };

                g.reorderableList.drawElementCallback = (rect, index, active, focused) =>
                {
                    if (!g.foldout)
                    {
                        return;
                    }
                    if (index < 0 || index >= g.entries.Count)
                    {
                        return;
                    }

                    if (Event.current.type == EventType.Repaint)
                    {
                        GUIStyle bg = (index % 2 == 0) ? (GUIStyle)"CN EntryBackEven" : (GUIStyle)"CN EntryBackOdd";
                        bg.Draw(rect, GUIContent.none, false, false, (g.reorderableList.index == index), focused);
                    }

                    int idForRow = g.entries[index].go != null ? g.entries[index].go.GetInstanceID() : -1;
                    bool isSelectedInList = (g.reorderableList.index == index);
                    bool isFlashing = false;
                    double now = EditorApplication.timeSinceStartup;
                    if (idForRow != -1 && _flashUntil.TryGetValue(idForRow, out double until))
                    {
                        isFlashing = (now < until);
                        if (!isFlashing)
                        {
                            _flashUntil.Remove(idForRow);
                        }
                    }
                    if (isSelectedInList || isFlashing)
                    {
                        Color c = EditorGUIUtility.isProSkin
                            ? new Color(1f, 0.85f, 0.3f, isSelectedInList ? 0.20f : 0.12f)
                            : new Color(1f, 0.9f, 0.4f, isSelectedInList ? 0.35f : 0.22f);
                        Rect hlRect = new Rect(rect.x, rect.y + 1f, rect.width, rect.height - 2f);
                        EditorGUI.DrawRect(hlRect, c);
                    }

                    float h = EditorGUIUtility.singleLineHeight;
                    float y = rect.y + 2;

                    Rect rObj = new Rect(rect.x + 4, y, rect.width * 0.45f - 4, h);
                    Rect rOrder = new Rect(rect.x + rect.width * 0.45f + 6, y, rect.width * 0.18f - 10, h);
                    Rect rBtnDown = new Rect(rect.x + rect.width * 0.63f + 6, y, rect.width * 0.18f - 6, h);
                    Rect rBtnUp = new Rect(rect.x + rect.width * 0.81f + 6, y, rect.width * 0.18f - 6, h);

                    TargetEntry e = g.entries[index];

                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUI.ObjectField(rObj, GUIContent.none, e.go, typeof(GameObject), true);
                    }

                    int newOrder = EditorGUI.IntField(rOrder, e.SortingOrder);
                    if (newOrder != e.SortingOrder)
                    {
                        e.SortingOrder = newOrder;
                        g.entries[index] = e;
                        ResortGroupAndSelect(g, e);
                        MarkSceneDirty();
                    }

                    bool hasDown = (index + 1 < g.entries.Count);
                    using (new EditorGUI.DisabledScope(!hasDown))
                    {
                        if (GUI.Button(rBtnDown, "↓"))
                        {
                            if (TryCopyOrderFromNeighborDifferent(g, index, +1, out TargetEntry updated))
                            {
                                ResortGroupAndSelect(g, updated);
                                MarkSceneDirty();
                            }
                        }
                    }

                    bool hasUp = (index - 1 >= 0);
                    using (new EditorGUI.DisabledScope(!hasUp))
                    {
                        if (GUI.Button(rBtnUp, "↑"))
                        {
                            if (TryCopyOrderFromNeighborDifferent(g, index, -1, out TargetEntry updated2))
                            {
                                ResortGroupAndSelect(g, updated2);
                                MarkSceneDirty();
                            }
                        }
                    }
                };

                g.reorderableList.elementHeightCallback = (index) =>
                {
                    if (!g.foldout)
                    {
                        return 0f;
                    }
                    return EditorGUIUtility.singleLineHeight + 6f;
                };

#if UNITY_2019_3_OR_NEWER
                g.reorderableList.onReorderCallbackWithDetails = (list, oldIndex, newIndex) =>
                {
                    ApplyDragRenumberingBySpec(g, newIndex);
                };
#endif
                g.reorderableList.onReorderCallback = (list) =>
                {
                    int guessed = GuessMovedIndex(g);
                    ApplyDragRenumberingBySpec(g, guessed);
                };

                UpdateIndexMap(g);
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Sorting Layer の優先度（大きい順）。数値直接指定またはドラッグで変更可能。", EditorStyles.boldLabel);
            _layersReorderList.DoLayoutList();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("各 Sorting Layer 内の Order in Layer（ドラッグ→指定手順で再採番、上下コピーあり）", EditorStyles.boldLabel);

            using (var scroll = new EditorGUILayout.ScrollViewScope(_scroll))
            {
                _scroll = scroll.scrollPosition;

                for (int gi = 0; gi < _layerGroups.Count; gi++)
                {
                    _layerGroups[gi].reorderableList.DoLayoutList();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("再読込"))
                {
                    RebuildAll();
                }
            }

            double now = EditorApplication.timeSinceStartup;
            if (_flashUntil.Count > 0 && _flashUntil.Any(kv => kv.Value > now))
            {
                Repaint();
            }
        }

        private bool TryCopyOrderFromNeighborDifferent(LayerGroup g, int index, int direction, out TargetEntry updated)
        {
            updated = g.entries[index];

            int currentOrder = updated.SortingOrder;
            int step = (direction > 0) ? +1 : -1;

            int j = index + step;
            int foundOrder = currentOrder;
            bool found = false;

            while (j >= 0 && j < g.entries.Count)
            {
                int candidate = g.entries[j].SortingOrder;
                if (candidate != currentOrder)
                {
                    foundOrder = candidate;
                    found = true;
                    break;
                }
                j += step;
            }

            if (!found)
            {
                return false;
            }

            if (updated.SortingLayerID != g.layerID)
            {
                updated.SortingLayerID = g.layerID;
            }
            updated.SortingOrder = foundOrder;

            g.entries[index] = updated;
            return true;
        }

        private void ResortGroupAndSelect(LayerGroup g, TargetEntry target)
        {
            int targetId = target.go != null ? target.go.GetInstanceID() : -1;

            g.entries.Sort((a, b) =>
            {
                int d = b.SortingOrder.CompareTo(a.SortingOrder);
                if (d != 0)
                {
                    return d;
                }
                return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
            });

            int newIndex = 0;
            for (int i = 0; i < g.entries.Count; i++)
            {
                int id = g.entries[i].go != null ? g.entries[i].go.GetInstanceID() : -1;
                if (id == targetId)
                {
                    newIndex = i;
                    break;
                }
            }

            if (g.reorderableList != null)
            {
                g.reorderableList.index = newIndex;
            }

            if (targetId != -1)
            {
                _flashUntil[targetId] = EditorApplication.timeSinceStartup + FLASH_SEC;
            }

            Focus();
            Repaint();
        }

        private void ApplyDragRenumberingBySpec(LayerGroup g, int insertIndex)
        {
            if (g == null)
            {
                return;
            }
            if (insertIndex < 0 || insertIndex >= g.entries.Count)
            {
                return;
            }

            TargetEntry moved = g.entries[insertIndex];

            var othersVisual = new List<TargetEntry>(g.entries.Count - 1);
            for (int i = 0; i < g.entries.Count; i++)
            {
                if (i == insertIndex)
                {
                    continue;
                }
                othersVisual.Add(g.entries[i]);
            }

            var othersAsc = new List<TargetEntry>(othersVisual);
            othersAsc.Sort((a, b) =>
            {
                int d = a.SortingOrder.CompareTo(b.SortingOrder);
                if (d != 0)
                {
                    return d;
                }
                return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
            });

            var compressedMap = new Dictionary<int, int>();
            int number = 0;
            int prevVal = 0;
            bool first = true;
            for (int i = 0; i < othersAsc.Count; i++)
            {
                TargetEntry e = othersAsc[i];
                int v = e.SortingOrder;

                if (first)
                {
                    number = 0;
                    prevVal = v;
                    first = false;
                }
                else
                {
                    if (v != prevVal)
                    {
                        number = number + 1;
                        prevVal = v;
                    }
                }

                int id = e.go != null ? e.go.GetInstanceID() : -1;
                if (id != -1)
                {
                    compressedMap[id] = number;
                }
            }

            int movedNumber = 0;
            if (insertIndex > 0)
            {
                int refIndex = insertIndex;
                if (refIndex >= othersVisual.Count)
                {
                    refIndex = othersVisual.Count - 1;
                }
                if (refIndex >= 0 && refIndex < othersVisual.Count)
                {
                    int refId = othersVisual[refIndex].go != null ? othersVisual[refIndex].go.GetInstanceID() : -1;
                    if (refId != -1)
                    {
                        if (!compressedMap.TryGetValue(refId, out movedNumber))
                        {
                            movedNumber = 0;
                        }
                    }
                    else
                    {
                        movedNumber = 0;
                    }
                }
                else
                {
                    movedNumber = 0;
                }
            }
            else
            {
                movedNumber = 0;
            }

            for (int i = 0; i < othersAsc.Count; i++)
            {
                TargetEntry e = othersAsc[i];
                int id = e.go != null ? e.go.GetInstanceID() : -1;

                if (id != -1 && compressedMap.TryGetValue(id, out int n))
                {
                    if (e.SortingLayerID != g.layerID)
                    {
                        e.SortingLayerID = g.layerID;
                    }
                    if (e.SortingOrder != n)
                    {
                        e.SortingOrder = n;
                    }
                }
                othersAsc[i] = e;
            }

            if (moved.SortingLayerID != g.layerID)
            {
                moved.SortingLayerID = g.layerID;
            }
            if (moved.SortingOrder != movedNumber)
            {
                moved.SortingOrder = movedNumber;
            }
            g.entries[insertIndex] = moved;

            ResortGroupAndSelect(g, moved);
            MarkSceneDirty();
        }

        private void NormalizeLayerPriorities()
        {
            int baseVal = _layerGroups.Count * 1000;
            for (int i = 0; i < _layerGroups.Count; i++)
            {
                int v = baseVal - i * 1000;
                _layerGroups[i].priority = v;
            }
        }

        private void ResortByPriority()
        {
            _layerGroups.Sort((a, b) =>
            {
                int c = b.priority.CompareTo(a.priority);
                if (c != 0)
                {
                    return c;
                }
                return b.layerValue.CompareTo(a.layerValue);
            });
        }

        private void UpdateIndexMap(LayerGroup g)
        {
            g.lastIndexMap.Clear();
            for (int i = 0; i < g.entries.Count; i++)
            {
                int id = g.entries[i].go != null ? g.entries[i].go.GetInstanceID() : -1;
                g.lastIndexMap[id] = i;
            }
        }

        private int GuessMovedIndex(LayerGroup g)
        {
            int bestIdx = g.reorderableList.index;
            int bestDelta = -1;

            for (int i = 0; i < g.entries.Count; i++)
            {
                int id = g.entries[i].go != null ? g.entries[i].go.GetInstanceID() : -1;
                if (g.lastIndexMap.TryGetValue(id, out int prev))
                {
                    int d = Mathf.Abs(prev - i);
                    if (d > bestDelta)
                    {
                        bestDelta = d;
                        bestIdx = i;
                    }
                }
            }
            return bestIdx;
        }

        private static void MarkSceneDirty()
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (sc.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(sc);
            }
        }
    }
}
