using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrianRhythm
{
    public class OptionsWall : MonoBehaviour
    {
        const int columns = 3;
        const int rowsPerColumn = 5;
        const float gap = 30f;
        const float headerHeight = 60f;

        static readonly Color highlight = new Color(1f, 1f, 1f, 0.06f);
        static readonly Color trackColor = new Color(1f, 1f, 1f, 0.12f);
        static readonly Color accent = new Color(0.86f, 0.9f, 1f);
        static readonly Color dark = new Color(0.08f, 0.09f, 0.11f);

        public GameObject sliderRow, toggleRow, buttonRow;
        public RectTransform rows;
        public TextMeshProUGUI title, pageLabel;
        public Button previous, next;

        public Option Selected { get; private set; }
        public event System.Action Changed;

        class Column
        {
            public string title;
            public List<Option> options;
        }

        class Row
        {
            public Option option;
            public Image background;
            public Slider slider;
            public Toggle toggle;
            public Image knob;
            public Image track;
            public TextMeshProUGUI value, label;
        }

        readonly List<List<Column>> pages = new List<List<Column>>();
        readonly List<Row> shown = new List<Row>();
        readonly List<GameObject> spawned = new List<GameObject>();
        int current;

        void Awake()
        {
            previous.onClick.AddListener(() => Show(current - 1));
            next.onClick.AddListener(() => Show(current + 1));
        }

        public void Build(List<OptionGroup> groups)
        {
            var all = new List<Column>();
            foreach (OptionGroup group in groups)
                for (int i = 0; i < group.options.Count; i += rowsPerColumn)
                    all.Add(new Column { title = group.title, options = group.options.GetRange(i, Mathf.Min(rowsPerColumn, group.options.Count - i)) });

            pages.Clear();
            for (int i = 0; i < all.Count; i += columns)
                pages.Add(all.GetRange(i, Mathf.Min(columns, all.Count - i)));
            Show(0);
        }

        public void Refresh()
        {
            foreach (Row row in shown)
            {
                if (row.slider != null) row.slider.SetValueWithoutNotify(row.option.get());
                if (row.toggle != null) row.toggle.SetIsOnWithoutNotify(row.option.get() > 0.5f);
            }
        }

        void Show(int index)
        {
            if (pages.Count == 0) return;
            current = (index + pages.Count) % pages.Count;

            foreach (GameObject go in spawned) Destroy(go);
            spawned.Clear();
            shown.Clear();

            pageLabel.text = $"{current + 1} / {pages.Count}";
            previous.interactable = next.interactable = pages.Count > 1;

            float width = (rows.rect.width - gap * (columns - 1)) / columns;
            float height = (rows.rect.height - headerHeight - gap * rowsPerColumn) / rowsPerColumn;
            List<Column> page = pages[current];
            for (int c = 0; c < page.Count; c++)
            {
                float x = c * (width + gap);
                var header = (RectTransform)Instantiate(title.gameObject, rows).transform;
                header.anchorMin = header.anchorMax = header.pivot = new Vector2(0f, 1f);
                header.anchoredPosition = new Vector2(x, 0f);
                header.sizeDelta = new Vector2(width, headerHeight);
                TextMeshProUGUI headerText = header.GetComponent<TextMeshProUGUI>();
                headerText.text = page[c].title;
                headerText.fontSize = 40f;
                spawned.Add(header.gameObject);

                for (int r = 0; r < page[c].options.Count; r++)
                {
                    Option option = page[c].options[r];
                    GameObject prefab = option.press != null ? buttonRow : option.toggle ? toggleRow : sliderRow;
                    var rect = (RectTransform)Instantiate(prefab, rows).transform;
                    rect.anchoredPosition = new Vector2(x, -headerHeight - gap - r * (height + gap));
                    rect.sizeDelta = new Vector2(width, height);
                    spawned.Add(rect.gameObject);
                    shown.Add(Bind(rect, option));
                }
            }
            Refresh();
        }

        Row Bind(RectTransform rect, Option option)
        {
            var row = new Row { option = option, background = rect.GetComponent<Image>(), label = rect.Find("Label").GetComponent<TextMeshProUGUI>() };
            row.label.text = option.label;

            if (option.press != null)
            {
                rect.GetComponent<Button>().onClick.AddListener(() =>
                {
                    option.press();
                    Refresh();
                    Changed?.Invoke();
                });
                row.background = null;
            }
            else if (option.toggle)
            {
                row.track = rect.Find("Switch").GetComponent<Image>();
                row.knob = rect.Find("Switch/Knob").GetComponent<Image>();
                row.toggle = row.track.GetComponent<Toggle>();
                row.toggle.onValueChanged.AddListener(on =>
                {
                    option.set(on ? 1f : 0f);
                    Selected = option;
                    Changed?.Invoke();
                });
            }
            else
            {
                row.value = rect.Find("Value").GetComponent<TextMeshProUGUI>();
                row.slider = rect.Find("Slider").GetComponent<Slider>();
                row.slider.minValue = option.min;
                row.slider.maxValue = option.max;
                row.slider.onValueChanged.AddListener(v =>
                {
                    option.set(v);
                    Selected = option;
                    Changed?.Invoke();
                });
            }
            if (row.background == null) row.background = rect.GetComponent<Image>();
            return row;
        }

        void Update()
        {
            foreach (Row row in shown)
            {
                if (row.value != null) row.value.text = row.option.format(row.option.get());
                if (row.option.liveLabel != null) row.label.text = row.option.liveLabel();
                if (row.toggle != null)
                {
                    bool on = row.toggle.isOn;
                    row.track.color = on ? accent : trackColor;
                    row.knob.color = on ? dark : accent;
                    row.knob.rectTransform.anchoredPosition = new Vector2(on ? 22f : -22f, 0f);
                }
                if (row.option.press == null) row.background.color = row.option == Selected ? highlight : Color.clear;
            }
        }
    }
}
