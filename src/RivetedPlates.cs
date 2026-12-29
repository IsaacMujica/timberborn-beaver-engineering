using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.Buildings;
using Timberborn.Carrying;
using Timberborn.Coordinates;
using Timberborn.EntitySystem;
using Timberborn.GameFactionSystem;
using Timberborn.InventorySystem;
using Timberborn.SingletonSystem;
using Timberborn.Stockpiles;
using Timberborn.TemplateAttachmentSystem;
using Timberborn.Timbermesh;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeaverEngineering
{
    /// <summary>
    /// How Riveted Plates look when they are carried or piled up. The game only knows its own goods here, so the shapes are made by this mod, with the
    /// metal of the town's faction. Only the metal block that would be shown in their place is hidden.
    /// </summary>
    public sealed class PlateLook : IUnloadableSingleton
    {
        internal const string GoodId = "RivetedPlate";
        private readonly IMaterialRepository _materials;
        private readonly FactionService _faction;
        private Material _metal;
        private Mesh _bundle;

        public PlateLook(IMaterialRepository materials, FactionService faction)
        {
            _materials = materials;
            _faction = faction;
        }

        internal Material Metal => _metal ? _metal : _metal = _materials.GetMaterial("BaseMetal." + _faction.Current.Id);

        /// <summary>Three plates on each other, 1 long, 1 wide and 1 high, to be scaled into the place of a carried block.</summary>
        internal Mesh Bundle => _bundle ? _bundle : _bundle = MakeBundle();

        public void Unload()
        {
            if (_bundle) UnityEngine.Object.Destroy(_bundle);
        }

        private static Mesh MakeBundle()
        {
            var shape = new PlateShape();
            for (var k = 0; k < 3; k++) shape.Add(new Vector3((k - 1) * .03f, (k - 1) * .34f, (1 - k) * .02f), new Vector3(.94f, .3f, .94f), .09f);
            return shape.ToMesh(new Mesh { name = "RivetedPlates" });
        }
    }

    /// <summary>Plates with worn edges and rivets, as one mesh. Their picture is the plain part of the game's metal picture.</summary>
    internal sealed class PlateShape
    {
        private static readonly Rect Plain = new Rect(.03f, .53f, .44f, .44f);
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _places = new List<Vector2>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<int> _corners = new List<int>();

        internal void Clear()
        {
            _points.Clear();
            _normals.Clear();
            _places.Clear();
            _colours.Clear();
            _corners.Clear();
        }

        /// <summary>A plate with others on top of it: only its sides can be seen.</summary>
        internal void AddBuried(Vector3 middle, Vector3 size)
        {
            var bottom = Ring(middle, size.x / 2, size.z / 2, -size.y / 2);
            var top = Ring(middle, size.x / 2, size.z / 2, size.y / 2);
            for (var k = 0; k < 4; k++) Quad(bottom[k], bottom[(k + 1) % 4], top[(k + 1) % 4], top[k], k % 2 == 0 ? .8f : .7f);
        }

        /// <summary>One whole plate around a middle, with its rivets. y is up.</summary>
        internal void Add(Vector3 middle, Vector3 size, float rivet)
        {
            var half = size / 2;
            var edge = Mathf.Min(half.x, half.z) * .07f;
            var low = Mathf.Min(edge, half.y);
            var bottom = Ring(middle, half.x, half.z, -half.y);
            var shoulder = Ring(middle, half.x, half.z, half.y - low);
            var top = Ring(middle, half.x - edge, half.z - edge, half.y);
            Quad(top[0], top[1], top[2], top[3], .84f);
            Quad(bottom[3], bottom[2], bottom[1], bottom[0], .6f);
            for (var k = 0; k < 4; k++)
            {
                var next = (k + 1) % 4;
                Quad(bottom[k], bottom[next], shoulder[next], shoulder[k], .72f);
                Quad(shoulder[k], shoulder[next], top[next], top[k], 1f);
            }

            for (var i = -1; i <= 1; i++)
            {
                for (var j = -1; j <= 1; j += 2) Rivet(middle + new Vector3(i * half.x * .78f, half.y, j * half.z * .78f), size, rivet);
            }
        }

        internal Mesh ToMesh(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _places);
            mesh.SetColors(_colours);
            mesh.SetTriangles(_corners, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3[] Ring(Vector3 middle, float x, float z, float y) => new[]
        {
            middle + new Vector3(-x, y, -z), middle + new Vector3(-x, y, z), middle + new Vector3(x, y, z), middle + new Vector3(x, y, -z),
        };

        private void Rivet(Vector3 place, Vector3 size, float share)
        {
            var wide = Mathf.Min(size.x, size.z) * share;
            var foot = Ring(place, wide / 2, wide / 2, -.001f);
            var head = Ring(place, wide / 3, wide / 3, size.y * .28f);
            Quad(head[0], head[1], head[2], head[3], 1f);
            for (var k = 0; k < 4; k++) Quad(foot[k], foot[(k + 1) % 4], head[(k + 1) % 4], head[k], .8f);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float light)
        {
            var first = _points.Count;
            var normal = Vector3.Cross(b - a, c - a).normalized;
            var wide = Mathf.Min(1f, Vector3.Distance(a, b));
            var high = Mathf.Min(1f, Vector3.Distance(b, c));
            var corner = new Vector2(Plain.x + (1 - wide) * Plain.width * .5f, Plain.y + (1 - high) * Plain.height * .5f);
            _points.Add(a);
            _points.Add(b);
            _points.Add(c);
            _points.Add(d);
            _places.Add(corner);
            _places.Add(corner + new Vector2(wide * Plain.width, 0));
            _places.Add(corner + new Vector2(wide * Plain.width, high * Plain.height));
            _places.Add(corner + new Vector2(0, high * Plain.height));
            for (var k = 0; k < 4; k++)
            {
                _normals.Add(normal);
                _colours.Add(new Color(light, light, light, 1f));
            }

            foreach (var k in new[] { 0, 1, 2, 0, 2, 3 }) _corners.Add(first + k);
        }
    }

    /// <summary>A beaver or bot that carries Riveted Plates shows plates, in its hands and on its back.</summary>
    public sealed class CarriedPlates : BaseComponent, IAwakableComponent, IInitializableEntity
    {
        private const string BlockEnding = ".MetalBlock";
        private readonly PlateLook _look;
        private readonly List<(Renderer Block, GameObject Plates)> _places = new List<(Renderer, GameObject)>();
        private GoodCarrier _carrier;
        private bool _shown;
        private bool _searched;

        public CarriedPlates(PlateLook look) => _look = look;

        public void Awake() => _carrier = GetComponent<GoodCarrier>();

        public void InitializeEntity()
        {
            _carrier.CarriedGoodsChanged += (sender, e) => Update();
            Update();
        }

        private void Update()
        {
            var show = _carrier.IsCarrying && _carrier.CarriedGoodId == PlateLook.GoodId;
            if (show == _shown) return;
            _shown = show;
            if (!_searched) Search();
            foreach (var (block, plates) in _places)
            {
                if (!block || !plates) continue;
                block.enabled = !show;
                plates.SetActive(show);
            }
        }

        /// <summary>Only once, and only for those who ever carry plates.</summary>
        private void Search()
        {
            _searched = true;
            var attachments = GetComponent<TemplateAttachments>();
            if (!attachments) return;
            foreach (var name in new[] { "CarriedInHands", "Backpack" })
            {
                foreach (var item in Items(attachments, name))
                {
                    if (!item.name.EndsWith(BlockEnding, StringComparison.Ordinal)) continue;
                    foreach (var block in item.GetComponentsInChildren<Renderer>(true)) _places.Add((block, Make(block)));
                }
            }
        }

        private static Transform[] Items(TemplateAttachments attachments, string name)
        {
            try
            {
                return attachments.GetOrCreateAttachment(name).Transform.GetComponentsInChildren<Transform>(true);
            }
            catch (KeyNotFoundException)
            {
                return Array.Empty<Transform>(); // a carrier from another mod, with other names: it keeps the metal block
            }
        }

        /// <summary>The plates lie where the block lies: flat along its two longer sides.</summary>
        private GameObject Make(Renderer block)
        {
            var bounds = block.localBounds;
            var size = bounds.size;
            var order = new[] { 0, 1, 2 }.OrderBy(axis => size[axis]).ToArray();
            var plates = new GameObject("RivetedPlates") { layer = block.gameObject.layer };
            plates.transform.SetParent(block.transform, false);
            plates.transform.localPosition = bounds.center;
            var up = Vector3.zero;
            var along = Vector3.zero;
            up[order[0]] = 1;
            along[order[2]] = 1;
            plates.transform.localRotation = Quaternion.LookRotation(along, up);
            plates.transform.localScale = new Vector3(size[order[1]] * 1.1f, size[order[0]], size[order[2]]);
            plates.AddComponent<MeshFilter>().sharedMesh = _look.Bundle;
            plates.AddComponent<MeshRenderer>().sharedMaterial = _look.Metal;
            plates.SetActive(false);
            return plates;
        }
    }

    /// <summary>Riveted Plates in a pile: flat stacks, two to a tile, one plate for each that is stored.</summary>
    public sealed class PiledPlates : BaseComponent, IAwakableComponent, IFinishedStateListener, IDeletableEntity
    {
        private const float Thickness = .078f;
        private const float Step = .085f; // the same height for each good as a pile of metal blocks
        private static readonly Vector3 Size = new Vector3(.42f, Thickness, .86f);
        private readonly PlateLook _look;
        private readonly PlateShape _shape = new PlateShape();
        private Stockpile _stockpile;
        private Inventory _inventory;
        private Vector3 _start;
        private Vector3Int[] _tiles;
        private Mesh _mesh;
        private GameObject _pile;
        private int _shown;

        public PiledPlates(PlateLook look) => _look = look;

        public void Awake() => _stockpile = GetComponent<Stockpile>();

        public void OnEnterFinishedState()
        {
            if (_stockpile.WhitelistedGoodType != "Pileable" || !TryFindPlace()) return;
            _inventory = _stockpile.Inventory;
            _inventory.InventoryChanged += OnInventoryChanged;
            Show(_inventory.AmountInStock(PlateLook.GoodId));
        }

        public void OnExitFinishedState()
        {
            if (_inventory) _inventory.InventoryChanged -= OnInventoryChanged;
            _inventory = null;
            Show(0);
        }

        public void DeleteEntity()
        {
            if (_mesh) UnityEngine.Object.Destroy(_mesh);
        }

        private void OnInventoryChanged(object sender, InventoryChangedEventArgs e)
        {
            if (e.GoodId == PlateLook.GoodId) Show(_inventory.AmountInStock(PlateLook.GoodId));
        }

        /// <summary>Where the game starts its own piles. That part of a storage is not public, so it is read by its name; a storage without it shows no pile.</summary>
        private bool TryFindPlace()
        {
            if (_tiles != null) return _tiles.Length > 0;
            _tiles = Array.Empty<Vector3Int>();
            foreach (var part in AllComponents)
            {
                if (part.GetType().Name != "StockpileGoodPileVisualizerSpec") continue;
                if (!(part.GetType().GetProperty("CenterOffset")?.GetValue(part) is Vector3 offset)) continue;
                var block = GetComponent<BlockObject>();
                _start = CoordinateSystem.GridToWorld(offset);
                _tiles = block.Blocks.GetOccupiedCoordinates().Where(tile => tile.z == block.BaseZ).ToArray();
            }

            return _tiles.Length > 0;
        }

        private void Show(int amount)
        {
            if (amount == _shown) return;
            _shown = amount;
            if (!_pile)
            {
                _mesh = new Mesh { name = "RivetedPlates", indexFormat = IndexFormat.UInt32 }; // the largest piles hold thousands
                _pile = new GameObject("RivetedPlates");
                _pile.transform.SetParent(GetComponent<BuildingModel>().FinishedModel.transform, false);
                _pile.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _pile.AddComponent<MeshRenderer>().sharedMaterial = _look.Metal;
            }

            _pile.SetActive(amount > 0);
            _shape.Clear();
            var stacks = _tiles.Length * 2;
            for (var k = 0; k < amount; k++)
            {
                var stack = k % stacks;
                var tile = _tiles[stack / 2];
                var level = k / stacks;
                var shift = (k * 7 % 5 - 2) * .008f; // not quite in line, as things that beavers pile up
                var middle = _start + new Vector3(tile.x + (stack % 2 == 0 ? -.23f : .23f) + shift, level * Step + Thickness / 2, tile.y - shift);
                if (k + stacks >= amount) _shape.Add(middle, Size, .13f);
                else _shape.AddBuried(middle, Size);
            }

            _shape.ToMesh(_mesh);
        }
    }
}
