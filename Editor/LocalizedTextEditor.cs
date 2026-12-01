using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Armalv.Localization.Editor
{
    [CustomEditor(typeof(LocalizedText))]
    [CanEditMultipleObjects]
    public class LocalizedTextEditor : UnityEditor.Editor
    {
        private SerializedProperty _key;
        private SerializedProperty _plural;
        private SerializedProperty _count;
        private string _pendingKey;

        private void OnEnable()
        {
            _key = serializedObject.FindProperty("key");
            _plural = serializedObject.FindProperty("plural");
            _count = serializedObject.FindProperty("count");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if (_pendingKey != null) { _key.stringValue = _pendingKey; _pendingKey = null; }
            try
            {
                var keys = LocalizationEditorUtil.Keys;

                // Key row: an editable text field (type any key, incl. new ones) + a picker for existing keys.
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUI.showMixedValue = _key.hasMultipleDifferentValues;
                    EditorGUI.BeginChangeCheck();
                    string edited = EditorGUILayout.DelayedTextField("Key", _key.stringValue);
                    if (EditorGUI.EndChangeCheck())
                        _key.stringValue = edited;
                    EditorGUI.showMixedValue = false;

                    if (EditorGUILayout.DropdownButton(new GUIContent("▾", "Pick an existing key"), FocusType.Keyboard, GUILayout.Width(26)))
                        ShowKeyMenu(keys, GUILayoutUtility.GetLastRect());
                }

                DrawKeyStatus(keys);

                EditorGUILayout.PropertyField(_plural);
                if (_plural.boolValue && !_plural.hasMultipleDifferentValues)
                    using (new EditorGUI.IndentLevelScope())
                        EditorGUILayout.PropertyField(_count);

                DrawPreview();
            }
            catch (Exception e)
            {
                EditorGUILayout.HelpBox("Localization inspector error (your edits still save): " + e.Message, MessageType.Warning);
                Debug.LogException(e);
            }
            finally
            {
                EditorGUI.showMixedValue = false;
                // Always commit edits, even if a draw helper above threw.
                serializedObject.ApplyModifiedProperties();
            }
        }

        private void ShowKeyMenu(IReadOnlyList<string> keys, Rect rect)
        {
            var menu = new GenericMenu();
            if (keys.Count == 0)
            {
                menu.AddDisabledItem(new GUIContent("No keys found in CSV sources"));
            }
            else
            {
                string current = _key.stringValue;
                foreach (var k in keys)
                {
                    string key = k; // capture per item
                    menu.AddItem(new GUIContent(key.Replace('.', '/')), key == current, () =>
                    {
                        _pendingKey = key;
                        Repaint();
                    });
                }
            }
            menu.DropDown(rect);
        }

        private void DrawKeyStatus(IReadOnlyList<string> keys)
        {
            if (_key.hasMultipleDifferentValues || string.IsNullOrEmpty(_key.stringValue) || keys.Count == 0)
                return;

            string key = _key.stringValue;
            bool known = false;
            string pluralPrefix = key + "#";
            foreach (var k in keys)
            {
                if (k == key || k.StartsWith(pluralPrefix)) { known = true; break; }
            }

            if (!known)
                EditorGUILayout.HelpBox($"Key \"{key}\" is not in the CSV sources.", MessageType.Warning);
        }

        private void DrawPreview()
        {
            if (_key.hasMultipleDifferentValues || string.IsNullOrEmpty(_key.stringValue)) return;

            var settings = LocalizationEditorUtil.Settings;
            var table = LocalizationEditorUtil.Table;
            if (settings == null) return;

            string def = settings.DefaultLocaleCode;
            string lookupKey = _plural.boolValue ? _key.stringValue + "#other" : _key.stringValue;
            if (!table.TryGet(lookupKey, def, out var value))
                table.TryGet(_key.stringValue, def, out value);

            if (!string.IsNullOrEmpty(value))
                EditorGUILayout.HelpBox($"[{def}] {value}", MessageType.None);
        }
    }
}
