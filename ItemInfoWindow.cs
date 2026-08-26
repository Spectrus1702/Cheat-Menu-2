using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace CheatMenu.BuildTest
{
    public static class ItemInfoWindow
    {
        public static bool Visible;
        private static Group _targetItem;
        private static string _itemName;
        private static string _itemDesc;
        private static List<Group> _usedInRecipes;
        private static List<Group> _supportedRecipes;
        private static Recipe _ownRecipe;
        private static bool _isConstructible;
        private static bool _isStation;
        private static Vector2 _scrollPos;
        private static Rect _winRect = new Rect(0, 150, 720, 650);
        private static bool _init;
        private static string _tipText;
        private static Vector2 _tipMouse;
        private static GUIStyle _nameStyle;
        private static GUIStyle _descStyle;
        private static Texture2D _popupBgA;
        private static Texture2D _popupBgB;
        private static readonly Rect _popupBgUv = new Rect(0, 0, 1, 1);
        private static Texture2D _itemBgNormal;
        private static Texture2D _itemBgHovered;
        private static readonly Rect _itemBgUv = new Rect(0, 0, 1, 1);
        private static Texture2D _stBgNormal;
        private static Texture2D _stBgHovered;
        private static readonly Rect _stBgUv = new Rect(0, 0, 1, 1);

        private static int _resizeDir;
        private static Vector2 _resizeStartMouse;
        private static Rect _resizeStartRect;

        public static void Show(Group item)
        {
            _targetItem = item;
            _itemName = Readable.GetGroupName(item);
            _itemDesc = Readable.GetGroupDescription(item);

            _isConstructible = item is GroupConstructible;
            _ownRecipe = item.GetRecipe();

            _usedInRecipes = new List<Group>();
            try
            {
                var all = GroupsHandler.GetAllGroups();
                if (all != null)
                {
                    foreach (var g in all)
                    {
                        if (g == null || g == item) continue;
                        try
                        {
                            var r = g.GetRecipe();
                            if (r == null) continue;
                            var ings = r.GetIngredientsGroupInRecipe();
                            if (ings == null) continue;
                            foreach (var ing in ings)
                                if (ing == item) { _usedInRecipes.Add(g); break; }
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError("[ItemInfo] Error scanning used-in for " + g.GetId() + ": " + ex);
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[ItemInfo] Fatal error in used-in scan: " + ex);
            }

            _isStation = false;
            _supportedRecipes = new List<Group>();
            if (_isConstructible)
            {
                string cid = item.GetId();
                foreach (var kv in BlueprintsModule.StationIdMap)
                {
                    if (kv.Value == cid)
                    {
                        _isStation = true;
                        break;
                    }
                }

                if (_isStation)
                {
                    var rev = new Dictionary<string, List<DataConfig.CraftableIn>>();
                    foreach (DataConfig.CraftableIn s in System.Enum.GetValues(typeof(DataConfig.CraftableIn)))
                    {
                        if (s == DataConfig.CraftableIn.Null) continue;
                        string sid = BlueprintsModule.StationIdMap.TryGetValue(s.ToString(), out var m) ? m : s.ToString();
                        if (!rev.TryGetValue(sid, out var list))
                            rev[sid] = list = new List<DataConfig.CraftableIn>();
                        list.Add(s);
                    }

                    if (rev.TryGetValue(cid, out var craftableInValues))
                    {
                        var items = GroupsHandler.GetGroupsItem();
                        if (items != null)
                        {
                            foreach (var gi in items)
                            {
                                if (gi == null || gi == item) continue;
                                foreach (var ci in craftableInValues)
                                {
                                    if (gi.CanBeCraftedIn(ci))
                                    {
                                        _supportedRecipes.Add(gi);
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            _scrollPos = Vector2.zero;
            _tipText = null;
            Visible = true;
            if (!_init)
            {
                _winRect.x = (Screen.width / UIFramework.Scale - _winRect.width) / 2f;
                _winRect.y = (Screen.height / UIFramework.Scale - _winRect.height) / 2f;
                _init = true;
            }
        }

        public static void Draw()
        {
            if (!Visible) return;
            ThemeManager.EnsureStyles();
            _winRect = GUI.Window(987657, _winRect, DrawWindow, "", ThemeManager.GetStyle("popupWindow"));
            WindowStack.ItemInfoRect = _winRect;
        }

        private static void DrawWindow(int id)
        {
            float bw = _winRect.width, bh = _winRect.height;
            GUI.DrawTexture(new Rect(0, 0, bw, 1), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(0, bh - 1, bw, 1), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(0, 0, 1, bh), ThemeManager.GetTexture("border"));
            GUI.DrawTexture(new Rect(bw - 1, 0, 1, bh), ThemeManager.GetTexture("border"));

            GUI.Label(new Rect(0, 8, bw, 20), "ITEM INFO", ThemeManager.GetStyle("popupTitle"));
            GUI.DrawTexture(new Rect(10, 32, bw - 20, 1), ThemeManager.GetTexture("borderLight"));

            var icon = _targetItem?.GetImage();
            if (icon != null)
            {
                float iconSize = 80;
                if (_popupBgA == null) { _popupBgA = TextureDumper.FindTexture("Btn_IconButton02_White2"); _popupBgB = TextureDumper.FindTexture("Btn_IconButton02_White3"); }
                var bgRect = new Rect((bw - iconSize) / 2f, 40, iconSize, iconSize);
                if (_popupBgA != null) GUI.DrawTextureWithTexCoords(bgRect, _popupBgA, _popupBgUv);
                if (_popupBgB != null) GUI.DrawTextureWithTexCoords(bgRect, _popupBgB, _popupBgUv);
                var (dw, dh) = ThemeManager.FitSprite(iconSize, icon);
                ThemeManager.DrawSprite(new Rect((bw - dw) / 2f, 40, dw, dh), icon);
            }

            GUILayout.Space(80);

            if (_nameStyle == null)
            {
                _nameStyle = new GUIStyle(ThemeManager.GetStyle("popupTitle"))
                { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            }
            GUILayout.Label(_itemName, _nameStyle);
            GUILayout.Space(4);

            float descH = 64;
            if (_descStyle == null)
                _descStyle = new GUIStyle(ThemeManager.GetStyle("popupLabel"))
                { alignment = TextAnchor.MiddleCenter };
            var descRect = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("popupLabel"),
                GUILayout.Height(descH));
            if (!string.IsNullOrEmpty(_itemDesc) && _itemDesc != _itemName)
                GUI.Label(descRect, _itemDesc, _descStyle);

            DrawCategoryIcon(descRect, descH);

            DrawUnlockInfo(_targetItem);

            if (_isConstructible && _targetItem is GroupConstructible gc)
            {
                DrawTerraStageRequirements(gc);
                DrawConstructibleInfo(gc);
            }

            if (_targetItem is GroupItem gi)
                DrawItemSpecificInfo(gi);

            GUILayout.Space(2);
            var sepY = GUILayoutUtility.GetRect(bw - 20, 1).y;
            GUI.DrawTexture(new Rect(10, sepY, bw - 20, 1), ThemeManager.GetTexture("borderLight"));
            GUILayout.Space(4);

            if (WindowStack.SuppressItemInfo)
                GUI.enabled = false;

            UIFramework.BeginScrollView(ref _scrollPos);

            DrawCraftRecipeSection();
            DrawUsedInSection();
            if (_isStation)
                DrawSupportedSection();

            UIFramework.DrawTooltip(ref _tipText, ref _tipMouse);
            UIFramework.EndScrollView();

            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (UIFramework.Button("CLOSE", "buttonWide"))
                Visible = false;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUI.enabled = true;
            GUI.DragWindow(new Rect(0, 0, bw, 30));
            HandleResize();
        }

        private static void DrawUnlockInfo(Group g)
        {
            var info = g?.GetUnlockingInfos();
            if (info != null && info.GetWorldUnit() != DataConfig.WorldUnitType.Null)
            {
                var wuh = Managers.GetManager<WorldUnitsHandler>();
                var unit = wuh?.GetUnit(info.GetWorldUnit());
                if (unit != null)
                {
                    string label = SpaceCraft.Localization.GetLocalizedString("UI_UNLOCK_AT") + ": ";
                    string val = unit.GetDisplayStringForValue(info.GetUnlockingValue());
                    GUILayout.Label(label + val, ThemeManager.GetStyle("popupLabel"));
                }
            }
        }

        private static void DrawCategoryIcon(Rect descRect, float descH)
        {
            if (!(_targetItem is GroupItem)) return;
            var vis = Managers.GetManager<VisualsResourcesHandler>();
            var catSprite = vis?.GetGroupItemCategoriesSprite(_targetItem);
            if (catSprite == null) return;
            float catSize = 24;
            var (cw, ch) = ThemeManager.FitSprite(catSize, catSprite);
            ThemeManager.DrawSprite(new Rect(descRect.x + 4, descRect.y + (descH - ch) / 2f, cw, ch), catSprite);
        }

        private static void DrawTerraStageRequirements(GroupConstructible gc)
        {
            var gs = Managers.GetManager<GameSettingsHandler>();
            if (gs != null && gs.GetCurrentGameSettings().GetFreeCraft()) return;
            var stages = gc.GetTerraStageRequirements();
            if (stages == null || stages.Length == 0) return;
            var wuh = Managers.GetManager<WorldUnitsHandler>();
            if (wuh == null || !wuh.AreUnitsInited()) return;
            string text = "";
            foreach (var ts in stages)
            {
                if (wuh.IsWorldValuesAreBetweenStages(ts, null)) continue;
                var unit = wuh.GetUnit(ts.GetWorldUnitType());
                if (unit == null) continue;
                string val = unit.GetDisplayStringForValue(ts.GetStageStartValue());
                if (val != null)
                    text += SpaceCraft.Localization.GetLocalizedString("UI_TerraStageBuildRequirement")
                        + " " + val + "\n";
            }
            if (text != "")
                GUILayout.Label(text.TrimEnd('\n'), ThemeManager.GetStyle("popupLabel"));
        }

        private static void DrawItemSpecificInfo(GroupItem gi)
        {
            // Equipment infos
            if (gi.GetEquipableType() == DataConfig.EquipableType.MultiToolMineSpeed)
            {
                GUILayout.Label(SpaceCraft.Localization.GetLocalizedString("UI_mining_speed")
                    + " : -" + gi.GetGroupValue() + "%", ThemeManager.GetStyle("popupLabel"));
            }
            if (gi.GetEquipableType() == DataConfig.EquipableType.Speed)
            {
                GUILayout.Label(SpaceCraft.Localization.GetLocalizedString("UI_boots_speed")
                    + " : +" + gi.GetGroupValue() + "%", ThemeManager.GetStyle("popupLabel"));
            }
            if (gi.GetEquipableType() == DataConfig.EquipableType.Jetpack)
            {
                GUILayout.Label(SpaceCraft.Localization.GetLocalizedString("UI_jetpack_thrust")
                    + " : +" + gi.GetGroupValue(), ThemeManager.GetStyle("popupLabel"));
            }
            if (gi.GetUsableType() == DataConfig.UsableType.Eatable)
            {
                GUILayout.Label(SpaceCraft.Localization.GetLocalizedString("UI_eatable_value")
                    + " : " + gi.GetGroupValue(), ThemeManager.GetStyle("popupLabel"));
            }

            // Multipliers
            var units = Managers.GetManager<WorldUnitsHandler>()?.GetAllPlanetUnits();
            if (units != null)
            {
                foreach (var u in units)
                {
                    float m = gi.GetGroupUnitMultiplier(u.GetUnitType());
                    if (m == 0f) continue;
                    GUILayout.Label(Readable.GetMultiplerLabel(u.GetUnitType())
                        + " : " + m + " %", ThemeManager.GetStyle("popupLabel"));
                }
            }
            if (gi.GetItemSubCategory() == DataConfig.ItemSubCategory.FuseProduction)
            {
                GUILayout.Label(SpaceCraft.Localization.GetLocalizedString("MULTIPLIER_Production")
                    + " : " + (float)gi.GetGroupValue() / 100f, ThemeManager.GetStyle("popupLabel"));
            }

            // Effect text
            var effect = gi.GetEffectOnPlayer();
            if (effect != null)
            {
                GUILayout.Label(SpaceCraft.Localization.GetLocalizedString(effect.GetLocalizationId()),
                    ThemeManager.GetStyle("popupLabel"));
            }

            // Trade value
            int tv = gi.GetTradeValue();
            if (tv > 0 && TokensHandler.Instance != null && TokensHandler.Instance.GetIsTradingActivated())
            {
                GUILayout.Label(SpaceCraft.Localization.GetLocalizedString("Tokens_trade_value")
                    + " : " + tv + " "
                    + SpaceCraft.Localization.GetLocalizedString("Tokens_terratoken_name"),
                    ThemeManager.GetStyle("popupLabel"));
            }
        }

        private static void DrawConstructibleInfo(GroupConstructible gc)
        {
            var units = Managers.GetManager<WorldUnitsHandler>()?.GetAllPlanetUnits();
            if (units != null)
            {
                var gs = Managers.GetManager<GameSettingsHandler>();
                var nonEnergy = new List<(string name, string val)>();
                (string name, string val) energyLine = (null, null);
                foreach (var u in units)
                {
                    float val = gc.GetGroupUnitGeneration(u.GetUnitType());
                    if (val == 0f) continue;
                    if (gs != null)
                        val *= gs.GetComputedTerraformationMultiplayerFactor(u.GetUnitType());
                    string sign = val >= 0 ? "+" : "";
                    string label = Readable.GetWorldUnitLabel(u.GetUnitType());
                    if (string.IsNullOrEmpty(label)) continue;
                    var entry = (label + ":", sign + val.ToString("F1") + "/s");
                    if (u.GetUnitType() == DataConfig.WorldUnitType.Energy)
                        energyLine = entry;
                    else
                        nonEnergy.Add(entry);
                }
                if (energyLine.name != null) nonEnergy.Add(energyLine);
                if (nonEnergy.Count > 0)
                {
                    float rowH = 18, gap = 2;
                    float blockH = nonEnergy.Count * rowH + (nonEnergy.Count - 1) * gap + 2;
                    var blockR = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("popupLabel"),
                        GUILayout.ExpandWidth(true), GUILayout.Height(blockH));
                    var nameStyle = new GUIStyle(ThemeManager.GetStyle("popupLabel"))
                        { normal = { textColor = ThemeManager.GetColor("txt") } };
                    float y = blockR.y;
                    foreach (var line in nonEnergy)
                    {
                        GUI.Label(new Rect(blockR.x, y, 100, rowH), line.name, nameStyle);
                        GUI.Label(new Rect(blockR.x + 100, y, blockR.width - 100, rowH), line.val,
                            ThemeManager.GetStyle("popupLabel"));
                        y += rowH + gap;
                    }
                }
            }
        }

        private static void DrawCraftRecipeSection()
        {
            if (_ownRecipe == null) return;
            var ings = _ownRecipe.GetIngredientsGroupInRecipe();
            if (ings == null || ings.Count == 0) return;

            GUILayout.Label("CRAFT RECIPE", ThemeManager.GetStyle("popupLabel"));
            GUILayout.Space(2);

            _tipText = null;
            float rowH = 44;
            Rect r = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                GUILayout.Height(rowH), GUILayout.ExpandWidth(true));

            DrawRecipeRow(_targetItem, r, rowH);
            GUILayout.Space(4);
        }

        private static void DrawUsedInSection()
        {
            GUILayout.Label("USED IN RECIPES", ThemeManager.GetStyle("popupLabel"));
            GUILayout.Space(2);

            if (_usedInRecipes.Count == 0)
            {
                GUILayout.Label("No recipes use this item.", ThemeManager.GetStyle("labelDim"));
            }
            else
            {
                _tipText = null;
                float rowH = 44;
                foreach (var g in _usedInRecipes)
                {
                    if (g == null) continue;
                    Rect r = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                        GUILayout.Height(rowH), GUILayout.ExpandWidth(true));
                    DrawRecipeRow(g, r, rowH);
                }
            }
        }

        private static void DrawSupportedSection()
        {
            GUILayout.Label("SUPPORTED RECIPES", ThemeManager.GetStyle("popupLabel"));
            GUILayout.Space(2);

            if (_supportedRecipes.Count == 0)
            {
                GUILayout.Label("No recipes supported.", ThemeManager.GetStyle("labelDim"));
            }
            else
            {
                _tipText = null;
                float rowH = 44;
                foreach (var g in _supportedRecipes)
                {
                    if (g == null) continue;
                    Rect r = GUILayoutUtility.GetRect(UIFramework.SpaceGc, ThemeManager.GetStyle("label"),
                        GUILayout.Height(rowH), GUILayout.ExpandWidth(true));
                    DrawRecipeRow(g, r, rowH);
                }
            }
        }

        private static void DrawRecipeRow(Group g, Rect r, float rowH)
        {
            GUI.DrawTexture(r, ThemeManager.GetTexture("dark"));

            float ia = rowH - 4;
            float iconCX = r.x + 4 + ia / 2f;
            float iconCY = r.y + 2 + ia / 2f;
            var baseIconRect = new Rect(r.x + 4, r.y + 2, ia, ia);
            bool iconHovered = !WindowStack.SuppressItemInfo && baseIconRect.Contains(Event.current.mousePosition / UIFramework.Scale);
            float iconSz = iconHovered ? ia * 1.4f : ia;

            Sprite ic = g.GetImage();
            if (_itemBgNormal == null) { _itemBgNormal = TextureDumper.FindTexture("Btn_Item06_White2"); _itemBgHovered = TextureDumper.FindTexture("Btn_Item03_White3"); }
            var itemBg = iconHovered && _itemBgHovered != null ? _itemBgHovered : _itemBgNormal;
            if (itemBg != null)
                GUI.DrawTextureWithTexCoords(new Rect(iconCX - iconSz / 2f, iconCY - iconSz / 2f, iconSz, iconSz), itemBg, _itemBgUv);

            if (ic != null)
            {
                var (dw, dh) = ThemeManager.FitSprite(iconSz, ic);
                ThemeManager.DrawSprite(new Rect(iconCX - dw / 2f, iconCY - dh / 2f, dw, dh), ic);
            }
            else
                GUI.Label(new Rect(iconCX - iconSz / 2f, iconCY - iconSz / 2f, iconSz, iconSz), "?");

            var recipe = g.GetRecipe();
            float nameW = 220;
            var stIcons = BlueprintsModule.GetStationIcons(g);
            float ss = ia;
            float sx = r.x + r.width - 18;
            if (stIcons.Count == 1) sx -= ss + 3;

            string stTooltipName = null;
            float stTooltipMouseX = 0, stTooltipMouseY = 0;
            foreach (var st in stIcons)
            {
                Sprite sp = st.GetImage();
                string stName = Readable.GetGroupName(st);
                if (sp != null)
                {
                    float px = sx - ss;
                    var stBaseRect = new Rect(px, r.y, ss, rowH);
                    bool stHovered = !WindowStack.SuppressItemInfo && stBaseRect.Contains(Event.current.mousePosition / UIFramework.Scale);
                    float stSz = stHovered ? ss * 1.4f : ss;
                    float stCX = px + ss / 2f;
                    float stCY = r.y + rowH / 2f;

                    if (_stBgNormal == null) { _stBgNormal = TextureDumper.FindTexture("Btn_Item06_White2"); _stBgHovered = TextureDumper.FindTexture("Btn_Item03_White3"); }
                    var stBg = stHovered && _stBgHovered != null ? _stBgHovered : _stBgNormal;
                    if (stBg != null)
                        GUI.DrawTextureWithTexCoords(new Rect(stCX - stSz / 2f, stCY - stSz / 2f, stSz, stSz), stBg, _stBgUv);

                    var (dw, dh) = ThemeManager.FitSprite(stSz, sp);
                    ThemeManager.DrawSprite(new Rect(stCX - dw / 2f, stCY - dh / 2f, dw, dh), sp);
                    if (stHovered)
                    { stTooltipName = stName; stTooltipMouseX = (Event.current.mousePosition / UIFramework.Scale).x; stTooltipMouseY = (Event.current.mousePosition / UIFramework.Scale).y; }
                    sx -= ss + 3;
                }
            }
            float stationW = 0;
            if (stIcons.Count > 0)
                stationW = r.x + r.width - 8 - sx;

            GUI.DrawTexture(new Rect(r.x + ia + 8 + nameW + 2, r.y, 1, rowH),
                ThemeManager.GetTexture("borderLight"));
            if (stationW > 0)
                GUI.DrawTexture(new Rect(r.x + r.width - stationW - 10, r.y, 1, rowH),
                    ThemeManager.GetTexture("borderLight"));

            string name = Readable.GetGroupName(g);
            GUI.Label(new Rect(r.x + ia + 8, r.y, nameW, rowH), name, ThemeManager.GetStyle("label"));

            if (recipe != null)
            {
                float ix = r.x + ia + 8 + nameW + 10;
                float maxIx = r.x + r.width - stationW - 4;
                UIFramework.DrawIngredientIcons(recipe, r, rowH, ix, maxIx,
                    ref _tipText, ref _tipMouse, null, skipSuppressMain: true);
            }

            if (stTooltipName != null && Event.current.type == EventType.Repaint)
                DrawStationTooltipAt(stTooltipName, stTooltipMouseX, stTooltipMouseY);
        }

        private static void DrawStationTooltipAt(string text, float mx, float my)
        {
            var tipStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 11,
                padding = new RectOffset(6, 6, 2, 2),
                normal = { background = ThemeManager.GetTexture("dark"),
                           textColor = ThemeManager.GetColor("txt") }
            };
            var gc = new GUIContent(text);
            var sz = tipStyle.CalcSize(gc);
            float tx = mx - sz.x - 16;
            GUI.Box(new Rect(tx, my - 10, sz.x, sz.y), gc, tipStyle);
        }

        private static void HandleResize()
        {
            float bw = _winRect.width, bh = _winRect.height;
            Vector2 mp = Event.current.mousePosition / UIFramework.Scale;

            if (_resizeDir != 0)
            {
                if (Event.current.type == EventType.MouseDrag || Event.current.type == EventType.Repaint)
                {
                    Vector2 delta = mp - _resizeStartMouse;
                    switch (_resizeDir)
                    {
                        case 1:
                            float nw = _resizeStartRect.width - delta.x;
                            if (nw >= 450) { _winRect.x = _resizeStartRect.x + delta.x; _winRect.width = nw; }
                            break;
                        case 2: _winRect.width = Mathf.Max(450, _resizeStartRect.width + delta.x); break;
                        case 3:
                            float nh = _resizeStartRect.height - delta.y;
                            if (nh >= 420) { _winRect.y = _resizeStartRect.y + delta.y; _winRect.height = nh; }
                            break;
                        case 4: _winRect.height = Mathf.Max(420, _resizeStartRect.height + delta.y); break;
                        case 5:
                            nw = _resizeStartRect.width - delta.x;
                            if (nw >= 450) { _winRect.x = _resizeStartRect.x + delta.x; _winRect.width = nw; }
                            nh = _resizeStartRect.height - delta.y;
                            if (nh >= 420) { _winRect.y = _resizeStartRect.y + delta.y; _winRect.height = nh; }
                            break;
                        case 6:
                            _winRect.width = Mathf.Max(450, _resizeStartRect.width + delta.x);
                            nh = _resizeStartRect.height - delta.y;
                            if (nh >= 420) { _winRect.y = _resizeStartRect.y + delta.y; _winRect.height = nh; }
                            break;
                        case 7:
                            nw = _resizeStartRect.width - delta.x;
                            if (nw >= 450) { _winRect.x = _resizeStartRect.x + delta.x; _winRect.width = nw; }
                            _winRect.height = Mathf.Max(420, _resizeStartRect.height + delta.y);
                            break;
                        case 8:
                            _winRect.width = Mathf.Max(450, _resizeStartRect.width + delta.x);
                            _winRect.height = Mathf.Max(420, _resizeStartRect.height + delta.y);
                            break;
                    }
                    Event.current.Use();
                }
                if (Event.current.rawType == EventType.MouseUp) { _resizeDir = 0; Event.current.Use(); }
                return;
            }

            float margin = 8;
            bool nearL = mp.x < margin, nearR = mp.x > bw - margin;
            bool nearT = mp.y < margin, nearB = mp.y > bh - margin;
            int dir = nearL && nearT ? 5 : nearR && nearT ? 6
                : nearL && nearB ? 7 : nearR && nearB ? 8
                : nearL ? 1 : nearR ? 2 : nearT ? 3 : nearB ? 4 : 0;

            if (dir != 0 && Event.current.type == EventType.MouseDown)
            {
                _resizeDir = dir;
                _resizeStartMouse = mp;
                _resizeStartRect = _winRect;
                Event.current.Use();
            }
        }
    }
}
