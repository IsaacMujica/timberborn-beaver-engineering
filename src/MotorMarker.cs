using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.Rendering;
using Timberborn.SelectionSystem;
using Timberborn.WorkSystem;
using Timberborn.Workshops;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>
    /// While a motor is being placed or is selected, colours the two tiles that its belt side looks at:
    /// green with a workshop or mine there, orange without one.
    /// </summary>
    public sealed class MotorMarker : BaseComponent, IAwakableComponent, IUpdatableComponent, IPreviewSelectionListener, ISelectionListener
    {
        private const float Height = .03f;
        private static readonly Color Joined = new Color(.35f, .8f, .3f, .7f);
        private static readonly Color Missing = new Color(.95f, .55f, .15f, .7f);
        private readonly MarkerDrawerFactory _markers;
        private readonly IBlockService _blocks;
        private BlockObject _blockObject;
        private MeshDrawer _joined;
        private MeshDrawer _missing;
        private Vector3Int _size;

        public MotorMarker(MarkerDrawerFactory markers, IBlockService blocks)
        {
            _markers = markers;
            _blocks = blocks;
        }

        public void Awake()
        {
            _blockObject = GetComponent<BlockObject>();
            _size = GetComponent<BlockObjectSpec>().Size;
            _joined = _markers.CreateTileDrawer(Joined);
            _missing = _markers.CreateTileDrawer(Missing);
            DisableComponent();
        }

        public void OnPreviewSelect() => EnableComponent();

        public void OnPreviewUnselect() => DisableComponent();

        public void OnSelect() => EnableComponent();

        public void OnUnselect() => DisableComponent();

        public void Update()
        {
            var joined = false;
            for (var x = 0; x < _size.x && !joined; x++)
            {
                foreach (var workshop in _blocks.GetObjectsWithComponentAt<Manufactory>(Behind(x)))
                {
                    if (workshop.HasComponent<Workplace>()) joined = true;
                }
            }

            // One workshop on either tile is enough, so both tiles take the same colour.
            for (var x = 0; x < _size.x; x++) (joined ? _joined : _missing).DrawAtCoordinates(Behind(x), Height);
        }

        private Vector3Int Behind(int x) => _blockObject.TransformCoordinates(new Vector3Int(x, _size.y, 0));
    }
}
