using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class BaleWeeklyViewCreator
{
    private const string PersianText = "RTLTextMeshPro";
    private const int RowCount = 5;
    private const float Width = 800f;
    private const float RowHeight = 110f;
    private const float Spacing = 12f;
    private const float FontSize = 44f;
    private const float PlaceWidth = 110f;
    private const float ScoreWidth = 190f;

    private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.9f);
    private static readonly Color MyColor = new Color(0.55f, 0.9f, 0.45f, 1f);
    private static readonly Color TextColor = new Color(0.15f, 0.2f, 0.3f, 1f);

    [MenuItem("GameObject/OneUp/Bale Weekly List", false, 10)]
    private static void CreateFromMenu(MenuCommand command)
    {
        BaleWeeklyView view = Create((command.context as GameObject)?.transform);
        Undo.RegisterCreatedObjectUndo(view.gameObject, "Create weekly list");
        Selection.activeObject = view.gameObject;
    }

    public static BaleWeeklyView Create(Transform parent)
    {
        float height = (RowCount + 1) * (RowHeight + Spacing);
        RectTransform root = CreateRect("WeeklyList", parent, Width, height);
        BaleWeeklyView view = root.gameObject.AddComponent<BaleWeeklyView>();

        RectTransform list = CreateRect("List", root, Width, height);
        VerticalLayoutGroup layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = Spacing;
        layout.childForceExpandHeight = false;
        layout.childControlHeight = false;
        layout.childControlWidth = false;

        TextMeshProUGUI time = CreateText("Time", list, Width, TextAlignmentOptions.Center);
        List<BaleWeeklyRowView> rows = new List<BaleWeeklyRowView>();
        for (int i = 0; i < RowCount; i++)
            rows.Add(CreateRow(list, i));

        RectTransform message = CreateRect("Message", root, Width, height);
        TextMeshProUGUI messageText = CreateText("Text", message, Width, TextAlignmentOptions.Center);

        SerializedObject data = new SerializedObject(view);
        data.FindProperty("list").objectReferenceValue = list.gameObject;
        data.FindProperty("message").objectReferenceValue = message.gameObject;
        SetArray(data.FindProperty("rows"), rows);
        data.ApplyModifiedPropertiesWithoutUndo();
        Connect(view, "messageText", messageText);
        Connect(view, "timeText", time);
        return view;
    }

    private static BaleWeeklyRowView CreateRow(Transform parent, int index)
    {
        RectTransform row = CreateRect("Row" + (index + 1), parent, Width, RowHeight);
        BaleWeeklyRowView view = row.gameObject.AddComponent<BaleWeeklyRowView>();
        GameObject others = CreateCard("Card", row, RowColor);
        GameObject me = CreateCard("MyCard", row, MyColor);
        me.SetActive(false);

        float side = Width / 2f;
        TextMeshProUGUI place = CreateText("Place", row, PlaceWidth, TextAlignmentOptions.Center);
        place.rectTransform.anchoredPosition = new Vector2(side - PlaceWidth / 2f, 0f);
        TextMeshProUGUI score = CreateText("Score", row, ScoreWidth, TextAlignmentOptions.Center);
        score.rectTransform.anchoredPosition = new Vector2(-side + ScoreWidth / 2f, 0f);
        TextMeshProUGUI name = CreateText("Name", row, Width - PlaceWidth - ScoreWidth, TextAlignmentOptions.Right);
        name.rectTransform.anchoredPosition = new Vector2((ScoreWidth - PlaceWidth) / 2f, 0f);

        SerializedObject data = new SerializedObject(view);
        SetArray(data.FindProperty("onlyForMe"), new[] { me });
        SetArray(data.FindProperty("onlyForOthers"), new[] { others });
        data.ApplyModifiedPropertiesWithoutUndo();
        Connect(view, "placeText", place);
        Connect(view, "nameText", name);
        Connect(view, "scoreText", score);
        return view;
    }

    private static RectTransform CreateRect(string name, Transform parent, float width, float height)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static GameObject CreateCard(string name, Transform parent, Color color)
    {
        RectTransform card = CreateRect(name, parent, Width, RowHeight);
        Image image = card.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return card.gameObject;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, float width, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(name, parent, width, RowHeight);
        Type type = TypeCache.GetTypesDerivedFrom<TextMeshProUGUI>().FirstOrDefault(x => x.Name == PersianText) ?? typeof(TextMeshProUGUI);
        TextMeshProUGUI text = (TextMeshProUGUI)rect.gameObject.AddComponent(type);
        text.fontSize = FontSize;
        text.color = TextColor;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void Connect(Component owner, string field, TextMeshProUGUI text)
    {
        UnityEvent<string> target = (UnityEvent<string>)GetField(owner.GetType(), field).GetValue(owner);
        UnityAction<string> setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, GetTextProperty(text.GetType()).GetSetMethod());
        UnityEventTools.AddPersistentListener(target, setText);
        EditorUtility.SetDirty(owner);
    }

    private static FieldInfo GetField(Type type, string field)
    {
        return type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
    }

    private static PropertyInfo GetTextProperty(Type type)
    {
        while (true)
        {
            PropertyInfo property = type.GetProperty("text", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            if (property != null)
                return property;

            type = type.BaseType;
        }
    }

    private static void SetArray(SerializedProperty array, IReadOnlyList<UnityEngine.Object> values)
    {
        array.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
