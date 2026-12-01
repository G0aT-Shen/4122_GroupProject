using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    /// <summary>One reusable collected-record browser for shortcuts, the bookshelf and the study.</summary>
    public sealed class ArchiveCanvasView : MonoBehaviour
    {
        private sealed class Row
        {
            public string Id;
            public UnityEngine.UI.Button Button;
            public UnityEngine.UI.Image Icon;
            public UnityEngine.UI.LayoutElement Layout;
            public TMP_Text Title, Status;
        }

        private string[] Filters = { "all", "unread", "evidence", "fragment", "profile", "route", BestiaryCatalog.Filter };
        private string[] FilterNames = { "全部", "未读", "线索", "残章", "人物", "航路", "怪物图鉴" };
        private readonly List<NarrativeArchiveView> _entries = new();
        private readonly List<Row> _rows = new();
        private readonly List<UnityEngine.UI.Button> _buttons = new();
        private readonly List<UnityEngine.UI.Button> _filters = new();
        private readonly Dictionary<UnityEngine.UI.Button, string> _commands = new();
        private RectTransform _root, _listContent, _bodyRoot, _actionRoot;
        private readonly List<UnityEngine.UI.Button> _actionButtons = new();
        private bool _modifications;
        private string _summary;
        private int _actionGeneration, _focused;
        private UnityEngine.UI.ScrollRect _listScroll, _readingScroll;
        private UnityEngine.UI.Scrollbar _bestiaryScrollbar;
        private UnityEngine.UI.Image _artwork, _portrait;
        private RectTransform _portraitMat;
        private int _monsterCount;
        private TMP_Text _count, _empty, _title, _category, _body;
        private Action<string> _request;
        private string _filter = "all", _selected;
        public bool IsOpen => _root != null && _root.gameObject.activeSelf;
        public RectTransform Root => _root;
        public IReadOnlyList<UnityEngine.UI.Button> Buttons => _buttons;
        public UnityEngine.UI.Button CloseButton { get; private set; }
        public string SelectedId => _selected;
        public string CurrentFilter => _filter;
        public TMP_Text ReadingBody => _body;
        public string Command(UnityEngine.UI.Button button) => _commands[button];
        public UnityEngine.UI.Button RecordButton(string id)
        {
            foreach (var row in _rows) if (row.Id == id && row.Button.gameObject.activeSelf) return row.Button;
            return null;
        }

        public void Initialize(Action<string> request, bool modifications = false)
        {
            _request = request;
            _modifications = modifications;
            if (modifications)
            {
                Filters = new[] { "all", "arm", "leg", "heart" };
                FilterNames = new[] { "全部义体", "手臂", "腿部", "心脏" };
            }
            _root = CanvasUi.Image("ArchiveBrowser", transform, new Color(.01f, .02f, .03f, .88f)).rectTransform;
            _root.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var panel = CanvasUi.Image("ArchivePanel", _root, CanvasUi.Ink).rectTransform;
            CanvasUi.Place(panel, new Vector2(.055f, .07f), new Vector2(.945f, .94f), Vector2.zero, Vector2.zero);
            var title = CanvasUi.Text("ArchiveTitle", panel, modifications ? "骸的改造室" : "调查档案", 39, CanvasUi.Paper, true);
            CanvasUi.Place(title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(30, -80), new Vector2(-340, -22));
            _count = CanvasUi.Text("ArchiveCount", panel, "", 23, CanvasUi.Muted);
            _count.alignment = TextAlignmentOptions.Right;
            CanvasUi.Place(_count.rectTransform, new Vector2(.5f, 1), Vector2.one, new Vector2(0, -88), new Vector2(-30, -14));
            var tabs = CanvasUi.Rect("ArchiveFilters", panel, new Vector2(0, 1), Vector2.one, new Vector2(30, -145), new Vector2(-30, -92));
            var tabLayout = tabs.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            tabLayout.spacing = 12; tabLayout.childControlWidth = tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = tabLayout.childForceExpandHeight = true;
            for (var i = 0; i < Filters.Length; i++)
            {
                var key = Filters[i];
                var command = "archive_filter:" + key;
                var button = CanvasUi.Button("ArchiveFilter" + key, tabs, FilterNames[i], () => Send(command));
                _filters.Add(button); _commands[button] = command;
            }
            var list = CanvasUi.Rect("ArchiveDirectory", panel, Vector2.zero, new Vector2(.34f, 1), new Vector2(30, 100), new Vector2(-12, -170));
            _listScroll = Scroll(list, "ArchiveListScroll", out _listContent);
            var layout = _listContent.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 8; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            _listContent.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            _empty = CanvasUi.Text("ArchiveEmpty", list, "尚未收录记录。", 25, CanvasUi.Muted);
            _empty.alignment = TextAlignmentOptions.Center;
            var reading = CanvasUi.Image("ArchiveReading", panel, new Color32(23, 34, 41, 255)).rectTransform;
            CanvasUi.Place(reading, new Vector2(.34f, 0), Vector2.one, new Vector2(12, 100), new Vector2(-30, -170));
            _artwork = CanvasUi.Image("ArchiveArtwork", reading, Color.white);
            CanvasUi.Place(_artwork.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -116), new Vector2(116, -24));
            _portraitMat = CanvasUi.Image("BestiaryPortraitMat", reading, new Color32(57, 67, 67, 255)).rectTransform;
            CanvasUi.Place(_portraitMat, Vector2.zero, new Vector2(.34f, 1), new Vector2(26, 24), new Vector2(-8, -146));
            var portraitGround = CanvasUi.Image("BestiaryPortraitGround", _portraitMat, new Color32(40, 52, 54, 255));
            CanvasUi.Place(portraitGround.rectTransform, Vector2.zero, Vector2.one, new Vector2(1, 1), new Vector2(-1, -1));
            _portrait = CanvasUi.Image("BestiaryPortrait", portraitGround.transform, Color.white);
            CanvasUi.Place(_portrait.rectTransform, Vector2.zero, Vector2.one, new Vector2(9, 9), new Vector2(-9, -9));
            _portraitMat.gameObject.SetActive(false);
            _title = CanvasUi.Text("ArchiveRecordTitle", reading, "", 32, CanvasUi.Paper, true);
            CanvasUi.Place(_title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(136, -89), new Vector2(-24, -22));
            _category = CanvasUi.Text("ArchiveRecordCategory", reading, "", 22, CanvasUi.Brass);
            CanvasUi.Place(_category.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(136, -125), new Vector2(-24, -90));
            var bodyRoot = CanvasUi.Rect("ArchiveReadingScroll", reading, Vector2.zero, Vector2.one, new Vector2(26, 24), new Vector2(-26, -146));
            _bodyRoot = bodyRoot;
            _readingScroll = Scroll(bodyRoot, "ArchiveBodyScroll", out var bodyContent);
            if (!modifications)
            {
                var track = CanvasUi.Image("BestiaryReadingScrollbar", reading, new Color32(41, 53, 57, 255));
                CanvasUi.Place(track.rectTransform, Vector2.right, Vector2.one, new Vector2(-17, 24), new Vector2(-9, -146));
                track.raycastTarget = true;
                var slide = CanvasUi.Rect("SlidingArea", track.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var handle = CanvasUi.Image("Handle", slide, CanvasUi.Brass);
                _bestiaryScrollbar = track.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
                _bestiaryScrollbar.handleRect = handle.rectTransform;
                _bestiaryScrollbar.targetGraphic = handle;
                _bestiaryScrollbar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
                _bestiaryScrollbar.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                _readingScroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
                track.gameObject.SetActive(false);
            }
            _body = CanvasUi.Text("ArchiveBody", bodyContent, "", 27, CanvasUi.Paper);
            _body.alignment = TextAlignmentOptions.TopLeft; _body.lineSpacing = 9;
            CanvasUi.Place(_body.rectTransform, new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
            bodyContent.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>().childForceExpandHeight = false;
            bodyContent.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            _actionRoot = CanvasUi.Rect("DetailActions", reading, Vector2.zero, new Vector2(1, 0), new Vector2(24, 18), new Vector2(-24, 82));
            var actionLayout = _actionRoot.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            actionLayout.spacing = 10;
            actionLayout.childControlWidth = actionLayout.childControlHeight = true;
            actionLayout.childForceExpandWidth = actionLayout.childForceExpandHeight = true;
            _actionRoot.gameObject.SetActive(false);
            CloseButton = CanvasUi.Button("CloseArchives", panel, "Esc  /  返回", () => Send("close"));
            CanvasUi.Place((RectTransform)CloseButton.transform, Vector2.zero, new Vector2(.24f, 0), new Vector2(30, 26), new Vector2(0, 78));
            _commands[CloseButton] = "close";
            var hint = CanvasUi.Text("ArchiveNavigation", panel, "↑ ↓ 选择 · Enter / A 确认 · 右摇杆 / 滚轮翻阅", 21, CanvasUi.Muted);
            hint.alignment = TextAlignmentOptions.Right;
            CanvasUi.Place(hint.rectTransform, new Vector2(.25f, 0), new Vector2(1, 0), new Vector2(10, 26), new Vector2(-30, 78));
            Close();
        }

        private void Send(string command) { if (IsOpen) _request?.Invoke(command); }

        public void Show(IReadOnlyList<NarrativeArchiveView> entries, string filter, string selectedId)
        {
            _entries.Clear();
            if (entries != null) _entries.AddRange(entries);
            _monsterCount = 0;
            foreach (var entry in _entries)
                if (entry.Filter == BestiaryCatalog.Filter) _monsterCount++;
            _root.gameObject.SetActive(true);
            _filter = ValidFilter(filter ?? _filter);
            if (selectedId != null) _selected = selectedId;
            if (selectedId != null && !_modifications && Contains(_selected) && !SelectionMatches()) _filter = "all";
            RestoreSelection();
            SetActions();
            RebuildDirectory();
            ShowReading();
        }

        public void Filter(string filter)
        {
            _filter = ValidFilter(filter);
            RestoreSelection();
            SetActions();
            RebuildDirectory();
            ShowReading();
            _listScroll.verticalNormalizedPosition = 1;
        }

        private string ValidFilter(string value) =>
            Array.IndexOf(Filters, value) >= 0 && (value != BestiaryCatalog.Filter || _monsterCount > 0) ? value : "all";

        private void RestoreSelection()
        {
            if (SelectionMatches()) return;
            _selected = _filter == BestiaryCatalog.Filter
                ? _entries.Find(entry => entry.Filter == BestiaryCatalog.Filter).Id : null;
        }

        private bool SelectionMatches() { foreach (var entry in _entries) if (entry.Id == _selected) return Matches(entry); return false; }
        private bool Contains(string id) { foreach (var entry in _entries) if (entry.Id == id) return true; return false; }
        private bool Matches(NarrativeArchiveView entry)
        {
            if (entry.Filter == BestiaryCatalog.Filter || _filter == BestiaryCatalog.Filter)
                return entry.Filter == _filter;
            return _filter == "all" || (_modifications ? entry.Filter == _filter : _filter switch
            {
                "unread" => !entry.IsUtility && !entry.IsRead,
                "route" => entry.Filter == "route",
                "fragment" => entry.Id.StartsWith("fragment_", StringComparison.Ordinal),
                "profile" => entry.Id.StartsWith("profile_", StringComparison.Ordinal),
                "evidence" => entry.Filter != "route" && !entry.Id.StartsWith("fragment_", StringComparison.Ordinal) && !entry.Id.StartsWith("profile_", StringComparison.Ordinal),
                _ => true
            });
        }

        private void RebuildDirectory()
        {
            var visible = 0;
            foreach (var entry in _entries)
            {
                if (!Matches(entry)) continue;
                if (visible == _rows.Count) _rows.Add(CreateRow());
                var row = _rows[visible++];
                row.Id = entry.Id; row.Button.gameObject.SetActive(true);
                row.Title.text = entry.Title;
                ContentIconCatalog.Apply(row.Icon, entry.Icon ?? ContentIconCatalog.Clue(entry.Id));
                var bestiary = entry.Filter == BestiaryCatalog.Filter;
                row.Layout.preferredHeight = bestiary ? 72 : 88;
                row.Title.rectTransform.offsetMin = new Vector2(row.Icon.enabled ? 78 : 18, bestiary ? 25 : 36);
                row.Title.rectTransform.offsetMax = new Vector2(-12, bestiary ? -3 : -8);
                row.Status.rectTransform.offsetMin = new Vector2(row.Icon.enabled ? 78 : 18, bestiary ? 7 : 9);
                row.Status.rectTransform.offsetMax = new Vector2(-12, bestiary ? -38 : -49);
                PaintRow(row, entry);
                _commands[row.Button] = "read:" + entry.Id;
            }
            for (var i = visible; i < _rows.Count; i++) _rows[i].Button.gameObject.SetActive(false);
            _empty.gameObject.SetActive(visible == 0);
            _empty.text = _filter == "unread" ? "没有未读记录。" : "尚未收录此类记录。";
            RefreshButtons();
            RefreshCounts();
        }

        private Row CreateRow()
        {
            var row = new Row();
            row.Button = CanvasUi.Button("ArchiveRecord", _listContent, "", () =>
            { if (row.Button.gameObject.activeInHierarchy) Send("read:" + row.Id); });
            row.Layout = row.Button.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            row.Title = row.Button.GetComponentInChildren<TMP_Text>();
            row.Title.alignment = TextAlignmentOptions.MidlineLeft; row.Title.fontSize = 24;
            row.Title.textWrappingMode = TextWrappingModes.NoWrap; row.Title.overflowMode = TextOverflowModes.Ellipsis;
            CanvasUi.Place(row.Title.rectTransform, Vector2.zero, Vector2.one, new Vector2(78, 36), new Vector2(-12, -8));
            row.Status = CanvasUi.Text("ArchiveRecordStatus", row.Button.transform, "", 19, CanvasUi.Muted);
            CanvasUi.Place(row.Status.rectTransform, Vector2.zero, Vector2.one, new Vector2(78, 9), new Vector2(-12, -49));
            row.Icon = CanvasUi.Image("ArchiveRecordIcon", row.Button.transform, Color.white);
            CanvasUi.Place(row.Icon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(10, -28), new Vector2(66, 28));
            return row;
        }

        private void PaintRow(Row row, NarrativeArchiveView entry)
        {
            row.Status.text = (entry.IsRead || entry.IsUtility ? "" : "未读 · ") + entry.Category;
            row.Status.color = entry.IsRead ? CanvasUi.Muted : CanvasUi.Brass;
            row.Button.GetComponent<UnityEngine.UI.Image>().color = entry.Id == _selected
                ? new Color32(75, 65, 47, 255) : new Color32(27, 38, 44, 255);
        }

        private void RefreshCounts()
        {
            var unread = 0; var collected = 0;
            foreach (var entry in _entries) if (!entry.IsUtility) { collected++; if (!entry.IsRead) unread++; }
            _count.text = _summary ?? (_filter == BestiaryCatalog.Filter ? $"共 {_monsterCount} 种" : $"已收录 {collected} · 未读 {unread}");
            for (var i = 0; i < _filters.Count; i++)
            {
                _filters[i].GetComponentInChildren<TMP_Text>().text = FilterNames[i] + (Filters[i] == "unread" ? $" {unread}" : "");
                _filters[i].GetComponent<UnityEngine.UI.Image>().color = Filters[i] == _filter ? new Color32(75, 65, 47, 255) : new Color32(27, 38, 44, 255);
            }
        }

        public void Select(string id, bool isRead)
        {
            if (!Contains(id)) return;
            foreach (var entry in _entries)
                if (entry.Id == id && !Matches(entry) && RecordButton(id) == null)
                { _filter = "all"; RebuildDirectory(); break; }
            _selected = id;
            for (var i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Id == id) _entries[i] = new NarrativeArchiveView(entry.Id, entry.Title, entry.Category, entry.Text, isRead, entry.Filter, entry.Icon, entry.IsUtility);
            }
            // Keep the unread row in place while reading; refilter only on an explicit category change.
            foreach (var row in _rows)
                foreach (var entry in _entries) if (entry.Id == row.Id) { PaintRow(row, entry); break; }
            RefreshCounts(); ShowReading();
        }

        private void ShowReading()
        {
            _title.text = "选择一份记录"; _category.text = "";
            _body.text = "从左侧目录选择已收录的线索、残章或人物记录。";
            _artwork.enabled = false;
            _portraitMat.gameObject.SetActive(false);
            if (_bestiaryScrollbar != null)
            {
                _readingScroll.verticalScrollbar = null;
                _bestiaryScrollbar.gameObject.SetActive(false);
            }
            _bodyRoot.anchorMin = Vector2.zero;
            _body.lineSpacing = 9;
            ReadableBodyText.SetBaseSize(_body, 27);
            CanvasUi.Place(_title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(26, -89), new Vector2(-24, -22));
            foreach (var entry in _entries)
            {
                if (entry.Id != _selected) continue;
                _title.text = entry.Title; _category.text = entry.Category; _body.text = entry.Text;
                if (entry.Filter == BestiaryCatalog.Filter)
                {
                    ContentIconCatalog.Apply(_portrait, entry.Icon);
                    _portraitMat.gameObject.SetActive(_portrait.enabled);
                    if (_portrait.enabled) _bodyRoot.anchorMin = new Vector2(.34f, 0);
                    _body.lineSpacing = 11;
                    ReadableBodyText.SetBaseSize(_body, 29);
                    _readingScroll.verticalScrollbar = _bestiaryScrollbar;
                }
                else ContentIconCatalog.Apply(_artwork, entry.Icon ?? ContentIconCatalog.Clue(entry.Id));
                CanvasUi.Place(_title.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(_artwork.enabled ? 136 : 26, -89), new Vector2(-24, -22));
                CanvasUi.Place(_category.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(_artwork.enabled ? 136 : 26, -125), new Vector2(-24, -90));
                break;
            }
            _readingScroll.StopMovement();
            _readingScroll.content.anchoredPosition = Vector2.zero;
            _readingScroll.verticalNormalizedPosition = 1;
        }

        public void Close() { if (_root != null) _root.gameObject.SetActive(false); }

        public void SetSummary(string summary) { _summary = summary; RefreshCounts(); }

        public void SetActions(params NarrativeAction[] actions)
        {
            var generation = ++_actionGeneration;
            actions ??= Array.Empty<NarrativeAction>();
            for (var i = 0; i < actions.Length; i++)
            {
                if (i == _actionButtons.Count)
                    _actionButtons.Add(CanvasUi.Button("DetailAction", _actionRoot, "", null));
                var button = _actionButtons[i]; var action = actions[i];
                button.gameObject.SetActive(true); button.interactable = action.Enabled;
                var label = button.GetComponentInChildren<TMP_Text>();
                label.text = action.Label; label.fontSize = 23;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => { if (generation == _actionGeneration && button.interactable) Send(action.Id); });
                _commands[button] = action.Id;
            }
            for (var i = actions.Length; i < _actionButtons.Count; i++) _actionButtons[i].gameObject.SetActive(false);
            _actionRoot.gameObject.SetActive(actions.Length > 0);
            _bodyRoot.offsetMin = new Vector2(26, actions.Length > 0 ? 100 : 24);
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            var previous = _focused < _buttons.Count ? _buttons[_focused] : null;
            _buttons.Clear();
            foreach (var row in _rows) if (row.Button.gameObject.activeSelf) _buttons.Add(row.Button);
            for (var i = 0; i < _filters.Count; i++)
            {
                var available = Filters[i] != BestiaryCatalog.Filter || _monsterCount > 0;
                _filters[i].gameObject.SetActive(available);
                if (available) _buttons.Add(_filters[i]);
            }
            foreach (var button in _actionButtons) if (button.gameObject.activeSelf) _buttons.Add(button);
            if (CloseButton != null) _buttons.Add(CloseButton);
            _focused = previous != null && _buttons.Contains(previous) ? _buttons.IndexOf(previous) : 0;
            var system = UnityEngine.EventSystems.EventSystem.current;
            if (_modifications && system?.currentSelectedGameObject != null && system.currentSelectedGameObject.transform.IsChildOf(_root) && _buttons.Count > 0)
                system.SetSelectedGameObject(_buttons[_focused].gameObject);
        }

        public void MoveFocus(int direction)
        {
            for (var i = 0; i < _buttons.Count; i++)
            {
                _focused = (_focused + direction + _buttons.Count) % _buttons.Count;
                if (!_buttons[_focused].interactable) continue;
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(_buttons[_focused].gameObject);
                ScrollTo((RectTransform)_buttons[_focused].transform); return;
            }
        }

        public void SubmitFocused() { if (_buttons.Count > 0 && _buttons[_focused].interactable) _buttons[_focused].onClick.Invoke(); }

        public void ScrollTo(RectTransform target)
        {
            if (!target.IsChildOf(_listContent)) return;
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_listScroll.viewport, target);
            var viewport = _listScroll.viewport.rect;
            var delta = bounds.min.y < viewport.yMin ? viewport.yMin - bounds.min.y : bounds.max.y > viewport.yMax ? viewport.yMax - bounds.max.y : 0;
            _listContent.anchoredPosition += new Vector2(0, delta);
        }

        public void ScrollReading(float delta)
        {
            var content = _readingScroll.content;
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(content.anchoredPosition.y + delta, 0,
                Mathf.Max(0, content.rect.height - _readingScroll.viewport.rect.height)));
        }

        private static UnityEngine.UI.ScrollRect Scroll(RectTransform root, string name, out RectTransform content)
        {
            var viewport = CanvasUi.Image(name + "Viewport", root, new Color32(23, 34, 41, 255));
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            content = CanvasUi.Rect(name + "Content", viewport.transform, new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(.5f, 1);
            var scroll = root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewport.rectTransform; scroll.content = content; scroll.horizontal = false;
            scroll.scrollSensitivity = 42; scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            return scroll;
        }
    }
}
