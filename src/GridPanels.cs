using System;
using System.Collections.Generic;
using BuildingKit;
using Timberborn.CoreUI;
using Timberborn.Goods;
using Timberborn.Localization;
using UnityEngine;
using UnityEngine.UIElements;
using static BeaverEngineering.Numbers;

namespace BeaverEngineering
{
    /// <summary>The tower's window: what it holds back, one button for each group's rank, and the stock marks of the motors.</summary>
    public sealed class GridTowerFragment : TextFragment<GridTower>
    {
        private readonly ILoc _loc;
        private readonly GridRules _rules;
        private readonly Dictionary<string, Button> _groups = new Dictionary<string, Button>();
        private readonly MotorCrew _crew;
        private readonly IGoodService _goods;
        private readonly List<string> _choice = new List<string>();
        private readonly HashSet<string> _seen = new HashSet<string>();
        private Button _stop;
        private Button _keep;
        private Button _single;
        private VisualElement _good;
        private Label _name;
        private Label _goodStop;
        private Label _goodKeep;
        private string _chosen;
        private bool _open;

        public GridTowerFragment(ILoc loc, GridRules rules, MotorCrew crew, IGoodService goods)
        {
            _loc = loc;
            _rules = rules;
            _crew = crew;
            _goods = goods;
        }

        protected override bool IsVisible(GridTower tower) => tower.IsFinished;

        protected override void AddContent(VisualElement root)
        {
            foreach (var group in _rules.Groups) _groups[group] = Add(root, () => _rules.Next(group));
            _stop = Add(root, _rules.NextStop);
            _keep = Add(root, _rules.NextKeep);
            _single = Add(root, () => _open = !_open);
            _single.name = "EngGoods";
            _good = new VisualElement();
            root.Add(_good);
            _name = AddRow("EngGood", "<", ">", MoveGood);
            _goodStop = AddRow("EngGoodStop", "-", "+", by => _rules.SetMark(_chosen, _rules.MarkOf(_chosen).MoveStop(by)));
            _goodKeep = AddRow("EngGoodKeep", "-", "+", by => _rules.SetMark(_chosen, _rules.MarkOf(_chosen).MoveKeep(by)));
        }

        protected override string GetText(GridTower tower)
        {
            WriteButtons();
            return !tower.IsActive ? T("Off")
                : !tower.IsFirst ? T("Second")
                : tower.BuildingsCut > 0 ? string.Format(T("Cutting"), N(tower.BuildingsCut), N(tower.PowerCut)) : T("Fine");
        }

        private Button Add(VisualElement root, Action change)
        {
            var button = PanelStyle.Button("", () =>
            {
                change();
                UpdateNow();
            });
            button.style.marginTop = 3f;
            root.Add(button);
            return button;
        }

        /// <summary>A text between two small buttons, one step down and one step up. Their names are for the scripted checks.</summary>
        private Label AddRow(string name, string down, string up, Action<int> change)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginTop = 3f;
            var label = PanelStyle.Text();
            label.style.flexGrow = label.style.flexShrink = 1f;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            row.Add(Step(name + "Down", down, -1, change));
            row.Add(label);
            row.Add(Step(name + "Up", up, 1, change));
            _good.Add(row);
            return label;
        }

        private Button Step(string name, string text, int by, Action<int> change)
        {
            var button = PanelStyle.Button(text, () =>
            {
                if (_chosen == null) return;
                change(by);
                UpdateNow();
            });
            button.name = name;
            button.style.flexShrink = 0f;
            return button;
        }

        private void MoveGood(int by) => _chosen = _choice[(_choice.IndexOf(_chosen) + by + _choice.Count) % _choice.Count];

        /// <summary>The goods that motors make or use now, and those that already have a mark, by name.</summary>
        private void FindGoods()
        {
            _seen.Clear();
            foreach (var motor in _crew.Motors)
            {
                if (!motor.Workshop || !motor.Workshop.HasCurrentRecipe) continue;
                foreach (var product in motor.Workshop.CurrentRecipe.Products) _seen.Add(product.Id);
                foreach (var ingredient in motor.Workshop.CurrentRecipe.Ingredients) _seen.Add(ingredient.Id);
            }

            _seen.UnionWith(_rules.MarkedGoods);
            _seen.RemoveWhere(good => !_goods.HasGood(good));
            _choice.Clear();
            _choice.AddRange(_seen);
            _choice.Sort((a, b) => string.Compare(NameOf(a), NameOf(b), StringComparison.CurrentCulture));
            if (!_choice.Contains(_chosen)) _chosen = _choice.Count > 0 ? _choice[0] : null;
        }

        private string NameOf(string good) => _goods.GetGood(good).PluralDisplayName.Value;

        private void WriteGood()
        {
            _single.text = T(_open ? "Goods.Hide" : "Goods.Show");
            _good.ToggleDisplayStyle(_open);
            if (!_open) return;
            FindGoods();
            var any = _chosen != null;
            _name.text = any ? string.Format(T("Goods.Name"), NameOf(_chosen), N(_choice.IndexOf(_chosen) + 1), N(_choice.Count)) : T("Goods.None");
            _goodStop.parent.ToggleDisplayStyle(any);
            _goodKeep.parent.ToggleDisplayStyle(any);
            if (!any) return;
            var mark = _rules.MarkOf(_chosen);
            _goodStop.text = string.Format(T("Goods.Stop"), mark.StopAmount > 0 ? string.Format(T("Goods.Amount"), N(mark.StopAmount))
                : mark.StopPercent == null ? T("Goods.Usual") : mark.StopPercent == 0 ? T("Goods.Never") : string.Format(T("Goods.Share"), N(mark.StopPercent.Value)));
            _goodKeep.text = string.Format(T("Goods.Keep"), mark.Keep == null ? T("Goods.Usual") : mark.Keep == 0 ? T("Goods.Nothing") : N(mark.Keep.Value));
        }

        private void WriteButtons()
        {
            WriteGood();
            foreach (var pair in _groups) pair.Value.text = string.Format(T("Group"), T("Group." + pair.Key), T("Rank." + _rules.RankOf(pair.Key)));
            _stop.text = _rules.StopAtPercent == 0 ? T("NeverStop") : string.Format(T("StopAt"), N(_rules.StopAtPercent));
            _keep.text = _rules.Keep == 0 ? T("KeepNone") : string.Format(T("Keep"), N(_rules.Keep));
        }

        private string T(string key) => _loc.T("BeaverEngineering.Grid." + key);
    }

    /// <summary>On powered buildings, once the settlement has a grid tower: this building's rank, and whether it is held back now.</summary>
    public sealed class GridMemberFragment : TextFragment<GridMember>
    {
        private readonly ILoc _loc;
        private readonly GridTowers _towers;
        private Button _rank;

        public GridMemberFragment(ILoc loc, GridTowers towers)
        {
            _loc = loc;
            _towers = towers;
        }

        protected override bool IsVisible(GridMember member) => member.UsesPower && _towers.Any;

        protected override void AddContent(VisualElement root)
        {
            _rank = PanelStyle.Button("", () =>
            {
                Subject.NextRank();
                UpdateNow();
            });
            root.Add(_rank);
        }

        protected override string GetText(GridMember member)
        {
            _rank.text = string.Format(T(member.HasOwnRank ? "OwnRank" : "GroupRank"), T("Rank." + member.Rank));
            return member.IsCut ? T("Held") : "";
        }

        private string T(string key) => _loc.T("BeaverEngineering.Grid." + key);
    }
}
